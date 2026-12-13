using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Lệnh nhiều hồ sơ của F-07-03 trên <see cref="DeclarationService"/>: Xác nhận (K46), Báo lỗi (K47), Thử lại (K48), Khai báo lại (K49). Khuôn chung: RequestId → tra RequestId → kiểm ô → làm mới phòng-đơn (trừ Báo lỗi)
/// → MỘT giao dịch: đọc lại hồ sơ CÓ THEO DÕI, so-sánh-rồi-ghi từng hồ sơ (R-07-03-17), lịch sử + nhật ký + <c>CommandRequest</c>. Hồ sơ bị loại không chặn hồ sơ khác (R-07-03-18).
/// </summary>
public partial class DeclarationService
{
    private const string ActConfirm = "ConfirmDeclared";
    private const string ActReportError = "ReportDeclarationError";
    private const string ActRetry = "RetryDeclaration";
    private const string ActRedeclare = "RedeclareStay";

    /// <inheritdoc />
    /// <remarks>[Rule] K46 (R-07-03-1, 7…10): chỉ Đã xuất + đủ dữ liệu + <c>ExportedContentVersion</c> = <c>ContentVersion</c> sau khi làm mới; dữ liệu đổi sau lần xuất ⇒ CONTENT_CHANGED.</remarks>
    public Task<APIResponse<DeclarationProcessResultDTO>> ConfirmAsync(DeclarationProcessCommand command, CancellationToken ct = default)
        => ProcessAsync(command, ActConfirm, textRequired: false, refresh: true, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K47 (R-07-03-2, 12): chỉ Đã xuất; lý do bắt buộc ⇒ <c>CONG_TU_CHOI</c> + thông điệp.</remarks>
    public Task<APIResponse<DeclarationProcessResultDTO>> ReportErrorAsync(DeclarationProcessCommand command, CancellationToken ct = default)
        => ProcessAsync(command, ActReportError, textRequired: true, refresh: false, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K48 (R-07-03-3, 13): sau khi làm mới, chỉ Lỗi + đủ dữ liệu ⇒ Sẵn sàng; mã lỗi cũ giữ ở <c>Detail</c> của lịch sử.</remarks>
    public Task<APIResponse<DeclarationProcessResultDTO>> RetryAsync(DeclarationProcessCommand command, CancellationToken ct = default)
        => ProcessAsync(command, ActRetry, textRequired: false, refresh: true, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K49 (R-07-03-4, 14…16): chỉ Đã khai báo còn hiệu lực, chưa dọn, không yêu cầu xoá, không Cần huỷ khai báo; Sẵn sàng + mốc hạn mới; lý do CHỈ vào nhật ký.</remarks>
    public Task<APIResponse<DeclarationProcessResultDTO>> RedeclareAsync(DeclarationProcessCommand command, CancellationToken ct = default)
        => ProcessAsync(command, ActRedeclare, textRequired: true, refresh: true, ct);

    /// <summary>
    /// Hàm làm gì: khuôn chung của bốn lệnh F-07-03. Tham số: lệnh; tên hành động (= mã nhật ký theo key); ô văn bản bắt buộc; có làm mới trước; token huỷ.
    /// Trả về: kết quả từng dòng (lỗi kiểm ô ⇒ <c>status</c> false, không lưu theo RequestId). Tác dụng phụ: làm mới phòng-đơn; ghi hồ sơ / lịch sử / nhật ký / <c>CommandRequest</c>.
    /// </summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="action">Tên hành động.</param>
    /// <param name="textRequired">Ô văn bản bắt buộc.</param>
    /// <param name="refresh">Làm mới phòng-đơn trước khi ghi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    private async Task<APIResponse<DeclarationProcessResultDTO>> ProcessAsync(DeclarationProcessCommand command, string action, bool textRequired, bool refresh, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<DeclarationProcessResultDTO>(requestId);
            if (shape is not null) return shape;
            var replay = await _guard.ReplayAsync<DeclarationProcessResultDTO>(requestId, DeclarationRules.MsgErrState, rebuild: null, ct);
            if (replay is not null) return replay;

            var ids = command.Ids.Distinct().ToList();
            if (ids.Count == 0)
                return APIResponseWith<DeclarationProcessResultDTO>.WithMessage(false, DeclarationRules.MsgIdsRequired, nameof(command.Ids));
            if (ids.Count > DeclarationRules.MaxProcessIds)
                return APIResponseWith<DeclarationProcessResultDTO>.WithMessage(false, DeclarationRules.MsgIdsTooMany, nameof(command.Ids));
            var text = action == ActRetry ? null : command.Text?.Trim();
            if (string.IsNullOrEmpty(text)) text = null;
            if (textRequired && text is null)
                return APIResponseWith<DeclarationProcessResultDTO>.WithMessage(false, DeclarationRules.MsgReasonRequired, nameof(command.Text));
            if (text is { Length: > DeclarationRules.TextMaxLength })
                return APIResponseWith<DeclarationProcessResultDTO>.WithMessage(false, DeclarationRules.MsgTextTooLong, nameof(command.Text));
            if (DeclarationRules.ContainsIdNumber(text) && command.NotIdNumberConfirmed != true)
                return APIResponseWith<DeclarationProcessResultDTO>.WithMessage(false, DeclarationRules.MsgIdNumberInText, nameof(command.Text));

            var before = (await _declarations.GetAllAsync(x => ids.Contains(x.Id) && x.ErasureRequestedAt == null, ct)).ToDictionary(x => x.Id);
            var failedRooms = refresh
                ? await RefreshRoomsAsync(before.Values.Where(x => !x.IsPersonalDataCleared && !x.IsObsolete), ct)
                : [];

            // A-130 / R-07-03-17, 18: MỖI hồ sơ một giao dịch riêng, khoá hàng ĐỘC QUYỀN (Id tăng dần, có thời hạn ⇒ ERR-BUSY) TRƯỚC khi đọc lại và so-sánh-rồi-ghi;
            // một hồ sơ hỏng chỉ làm hỏng dòng đó, không lùi các hồ sơ khác.
            var lines = new Dictionary<int, DeclarationRowResultDTO>();
            foreach (var id in ids.OrderBy(x => x))
            {
                if (!before.TryGetValue(id, out var old)) lines[id] = Rejected(id, "NOT_FOUND", DeclarationRules.MsgNotFound);
                else if (failedRooms.Contains(old.ReservationRoomId)) lines[id] = Rejected(id, "READ_FAILED", "Không làm mới được dữ liệu của hồ sơ, hãy thử lại");
                else lines[id] = await ProcessOneAsync(id, old.Status, action, text, ct);
            }

            var result = new DeclarationProcessResultDTO { Rows = ids.Select(id => lines[id]).ToList() };
            result.ProcessedCount = result.Rows.Count(x => x.Ok);
            await _transaction.ExecuteInTransactionAsync(async () => await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct), cancellationToken: ct);
            return APIResponseWith<DeclarationProcessResultDTO>.StatusOk(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex))
        {
            _logger.LogInformation("Xung đột khi xử lý hồ sơ khai báo — tra lại RequestId {RequestId}", requestId);
            return await _guard.ReplayAsync<DeclarationProcessResultDTO>(requestId, DeclarationRules.MsgErrState, rebuild: null, ct)
                ?? CommandRequestGuard.ErrState<DeclarationProcessResultDTO>(DeclarationRules.MsgErrState);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationProcessResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: MỘT hồ sơ trong giao dịch riêng: khoá hàng (bận ⇒ ERR-BUSY) → đọc lại CÓ THEO DÕI → so-sánh-rồi-ghi (<see cref="ApplyAsync"/>) → lưu. Lỗi bất ngờ chỉ làm hỏng dòng này.
    /// Tham số: mã hồ sơ; trạng thái lúc chọn; hành động; văn bản; token huỷ. Trả về: dòng kết quả. Tác dụng phụ: ghi hồ sơ / lịch sử / nhật ký khi đạt.
    /// </summary>
    /// <param name="id">Mã hồ sơ.</param>
    /// <param name="selectedStatus">Trạng thái lúc người dùng chọn.</param>
    /// <param name="action">Hành động.</param>
    /// <param name="text">Ghi chú / lý do.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng kết quả.</returns>
    private async Task<DeclarationRowResultDTO> ProcessOneAsync(int id, EStayDeclarationStatus selectedStatus, string action, string? text, CancellationToken ct)
    {
        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _rowLock.LockDeclarationAsync(id, DeclarationRules.RowLockTimeout, ct))
                    return Rejected(id, DeclarationRules.CodeBusy, DeclarationRules.MsgBusy);
                var row = await _declarations.FirstOrDefaultAsync(x => x.Id == id && x.ErasureRequestedAt == null, asNoTracking: false, cancellationToken: ct);
                if (row is null) return Rejected(id, "NOT_FOUND", DeclarationRules.MsgNotFound);
                await _declarations.ReloadEntityAsync(row, ct);   // hàng có thể đã được theo dõi từ bước làm mới ⇒ đọc lại giá trị SAU khi giữ khoá
                if (row.ErasureRequestedAt is not null) return Rejected(id, "NOT_FOUND", DeclarationRules.MsgNotFound);
                var line = await ApplyAsync(row, selectedStatus, action, text, AppClock.Now, ct);
                if (line.Ok) await _declarations.SaveChangesAsync(ct);
                return line;
            }, cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Xử lý hồ sơ khai báo {StayDeclarationId} lỗi — chỉ dòng này bị loại", id);
            return ConcurrentWriteConflict.IsConflict(ex)
                ? Rejected(id, DeclarationRules.CodeBusy, DeclarationRules.MsgBusy)
                : Rejected(id, "FAILED", "Không xử lý được hồ sơ, hãy thử lại");
        }
    }

    /// <summary>
    /// Hàm làm gì: so-sánh-rồi-ghi MỘT hồ sơ (đang theo dõi, TRONG giao dịch) theo hành động; ghi lịch sử + nhật ký khi đạt. Tham số: hồ sơ; trạng thái lúc chọn (trước làm mới); hành động; văn bản; giờ; token huỷ.
    /// Trả về: dòng kết quả. Tác dụng phụ: sửa hồ sơ, thêm lịch sử / nhật ký (chưa lưu).
    /// </summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="selectedStatus">Trạng thái lúc người dùng chọn.</param>
    /// <param name="action">Hành động.</param>
    /// <param name="text">Ghi chú / lý do.</param>
    /// <param name="now">Giờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng kết quả.</returns>
    private async Task<DeclarationRowResultDTO> ApplyAsync(StayDeclaration row, EStayDeclarationStatus selectedStatus, string action, string? text, DateTime now, CancellationToken ct)
    {
        var from = row.Status;
        EStayDeclarationStatus to;
        string trigger;
        string? detail = null;
        var extra = string.Empty;
        switch (action)
        {
            case ActConfirm:
                if (from != EStayDeclarationStatus.Exported)
                {
                    if (selectedStatus != EStayDeclarationStatus.Exported)   // sai trạng thái ngay từ lúc gửi ⇒ nói đúng lý do
                        return Rejected(row.Id, CommandRequestGuard.CodeErrState, DeclarationRules.MsgNotInStatus("xác nhận", EStayDeclarationStatus.Exported, from));
                    return from is EStayDeclarationStatus.Ready or EStayDeclarationStatus.Incomplete
                        ? Rejected(row.Id, "CONTENT_CHANGED", DeclarationRules.MsgContentChanged)          // R-07-03-7: làm mới đã đưa về Sẵn sàng / Chưa đủ
                        : Rejected(row.Id, CommandRequestGuard.CodeErrState, DeclarationRules.MsgErrState); // R-07-03-10
                }

                if (!DeclarationRules.CanConfirm(row))
                    return Rejected(row.Id, "CONTENT_CHANGED", DeclarationRules.MsgContentChanged);
                to = EStayDeclarationStatus.Declared;
                trigger = StayDeclarationTriggers.Confirm;
                row.DeclaredAt = now;
                row.DeclaredBy = _currentUser.UserId;
                row.DeclaredContentVersion = row.ContentVersion;
                if (!string.Equals(row.Note, text, StringComparison.Ordinal)) extra = "; Ghi chú: đã đổi";   // R-07-03-23
                row.Note = text;
                break;

            case ActReportError:
                if (!DeclarationRules.CanReportError(row))
                    return Rejected(row.Id, CommandRequestGuard.CodeErrState, selectedStatus == EStayDeclarationStatus.Exported
                        ? DeclarationRules.MsgErrState
                        : DeclarationRules.MsgNotInStatus("báo lỗi", EStayDeclarationStatus.Exported, from));
                to = EStayDeclarationStatus.Error;
                trigger = StayDeclarationTriggers.ReportError;
                detail = StayDeclarationErrorCodes.PortalRejected;
                row.ErrorCode = StayDeclarationErrorCodes.PortalRejected;
                row.ErrorMessage = text;
                extra = "; Thông điệp lỗi: đã đổi";
                break;

            case ActRetry:
                var missing = StayDeclarationMissingCodes.Split(row.MissingCodes);
                if (!DeclarationRules.CanRetry(row))
                    return Rejected(row.Id, "RETRY_NOT_ALLOWED", missing.Count > 0
                        ? DeclarationRules.MsgRetryNotAllowed + ": " + string.Join(", ", missing.Select(StayDeclarationMissingCodes.Label))
                        : DeclarationRules.MsgRetryNotAllowed);
                to = EStayDeclarationStatus.Ready;
                trigger = StayDeclarationTriggers.Retry;
                detail = row.ErrorCode;                                                                         // R-07-03-13
                row.ErrorCode = null;
                row.ErrorMessage = null;
                break;

            default: // ActRedeclare
                if (DeclarationRules.IsRedeclareBlocked(row))
                    return Rejected(row.Id, "REDECLARE_NOT_ALLOWED", DeclarationRules.MsgRedeclareNotAllowed);
                if (from != EStayDeclarationStatus.Declared)
                    return Rejected(row.Id, CommandRequestGuard.CodeErrState, selectedStatus == EStayDeclarationStatus.Declared
                        ? DeclarationRules.MsgRedeclareChanged
                        : DeclarationRules.MsgNotInStatus("khai báo lại", EStayDeclarationStatus.Declared, from));
                to = EStayDeclarationStatus.Ready;
                trigger = StayDeclarationTriggers.Redeclare;
                row.DeadlineBasisAt = now;                                                                      // R-07-03-15; DeclaredAt / By / ContentVersion giữ làm bằng chứng
                extra = "; Lý do: " + ChangeLogText.Quote(text, DeclarationRules.TextMaxLength);                // R-07-03-16 (ngoại lệ có chủ đích của SRS)
                break;
        }

        row.Status = to;
        row.UpdatedDate = now;
        row.UpdatedUser = _currentUser.UserId;
        await AddHistoryAsync(row, from, to, trigger, null, detail, now, ct);
        await _logService.AddLogAsync("Declaration", row.Id, $"{action}: {StatusChange(from, to)}{extra}");
        return new DeclarationRowResultDTO { Id = row.Id, Ok = true };
    }
}
