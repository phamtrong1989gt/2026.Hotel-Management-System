using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Xuất file khai báo của <see cref="DeclarationService"/> (K45 — F-07-02): lưới lô, Xác nhận xuất (GIỮ CHỖ RequestId từ đầu — A-130 mục 1; cắt lô 500, giao dịch A / C), tải file,
/// xử lý lô treo và file hết hạn (chỉ đánh dấu <c>FileDeletedAt</c> khi chính máy này xoá được file — A-130 mục 2).
/// </summary>
public partial class DeclarationService
{
    /// <summary>Mã nguyên nhân của dòng <c>CommandRequest</c> GIỮ CHỖ (ResultCode «OK» do CHECK của DDL, ResultJson trống) — lệnh Xuất đang chạy.</summary>
    public const string PendingReason = "PENDING";

    /// <inheritdoc />
    /// <remarks>[Rule] Trước khi đọc: lô Đang tạo quá 15 phút ⇒ Lỗi (R-07-02-17); file hết hạn / lô không còn hồ sơ Đã xuất ⇒ xoá file (R-07-02-16 — tác vụ nền <see cref="DeclarationFileSweeper"/> dọn thêm). Mới nhất trước.</remarks>
    public async Task<APIResponse<List<DeclarationExportBatchDTO>>> SearchExportsAsync(DeclarationExportSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var now = AppClock.Now;
            await RecoverStaleBatchesAsync(now, ct);
            await PurgeFilesAsync(now, ct);

            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            var page = await _exports.SearchPagedAsync(pageIndex, pageSize, x => x.Id > 0, q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct);
            var items = (page.Data ?? []).Select(x => ToBatchDto(x, now)).ToList();
            var names = await UserNamesAsync(items.Select(x => x.CreatedUser), ct);
            foreach (var item in items) item.CreatedUserName = names.GetValueOrDefault(item.CreatedUser);
            return APIResponse<List<DeclarationExportBatchDTO>>.CreatePaged(items, page.Total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationExportBatchDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-07-02-1…27 + A-130 mục 1. RequestId → tra (đang chạy ⇒ IN_PROGRESS; xong ⇒ kết quả cũ) → kiểm chọn (≤ 500 dòng hoặc ≤ 5.000 theo bộ lọc) → GIỮ CHỖ RequestId (dòng CommandRequest «PENDING», khoá duy nhất,
    /// giao dịch riêng) → làm mới theo nhóm đơn → kiểm lại → cắt lô 500 → mỗi lô: giao dịch A → đọc giấy tờ NGOÀI giao dịch → kiểm ký tự XML từng hồ sơ → dựng + ghi file → giao dịch C → ghi kết quả vào dòng giữ chỗ.
    /// Không lô nào được tạo (bị từ chối / lỗi sớm) ⇒ nhả chỗ để gửi lại được.
    /// </remarks>
    public async Task<APIResponse<DeclarationExportResultDTO>> ExportAsync(DeclarationExportCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<DeclarationExportResultDTO>(requestId);
            if (shape is not null) return shape;
            var known = await KnownExportAsync(requestId, ct);
            if (known is not null) return known;

            var (ids, inputError, field) = await ExportSelectionAsync(command, ct);
            if (ids is null) return APIResponseWith<DeclarationExportResultDTO>.WithMessage(false, inputError!, field);

            var taken = await ReserveExportAsync(requestId, ct);
            if (taken is not null) return taken;

            var result = new DeclarationExportResultDTO();
            try
            {
                var eligible = await EligibleForExportAsync(ids, result.Excluded, readyOnly: command.SelectAllByFilter == true, ct);
                if (eligible.Count == 0)
                {
                    return await ReleaseExportAsync(requestId, "NOTHING_TO_EXPORT", DeclarationRules.MsgNothingToExport, ct);
                }

                var settings = await SettingsAsync(ct);
                var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
                DateOnly? arrivalFrom = command.ArrivalDateFrom is { } f ? DateOnly.FromDateTime(f) : null;
                DateOnly? arrivalTo = command.ArrivalDateTo is { } t ? DateOnly.FromDateTime(t) : null;
                // Chụp trạng thái + lô của từng hồ sơ lúc xét đủ điều kiện: bước ghi lô so lại sau khi khoá, khác là người khác vừa thao tác.
                var seen = eligible.OrderBy(x => x.ArrivedAt).ThenBy(x => x.Id).Select(x => new SeenRecord(x.Id, x.Status, x.LastExportId));
                foreach (var chunk in seen.Chunk(DeclarationRules.MaxExportBatch))
                {
                    try
                    {
                        var (batch, dropped) = await ExportBatchAsync(hotelId, chunk, arrivalFrom, arrivalTo, settings, ct);
                        result.Excluded.AddRange(dropped);
                        if (batch is not null) result.Batches.Add(batch);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "Tạo lô xuất khai báo lỗi ({RecordCount} hồ sơ) — các lô sau vẫn chạy", chunk.Length);
                        result.Excluded.AddRange(chunk.Select(x => Rejected(x.Id, "BATCH_FAILED", DeclarationRules.MsgFileFailed)));
                    }
                }

                await CompleteExportAsync(requestId, result, ct);
                await AttachExcludedNamesAsync(result, ct);   // SAU khi lưu kết quả theo RequestId ⇒ tên không nằm trong bản lưu
                return APIResponseWith<DeclarationExportResultDTO>.StatusOk(result);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Đã có lô ⇒ chốt kết quả đến đây (gửi lại không tạo lô thứ hai); chưa có lô ⇒ nhả chỗ để làm lại được.
                try
                {
                    if (result.Batches.Count > 0) await CompleteExportAsync(requestId, result, ct);
                    else await ReleaseExportAsync(requestId, "EXPORT_FAILED", DeclarationRules.MsgFileFailed, ct);
                }
                catch (Exception inner) when (inner is not OperationCanceledException)
                {
                    _logger.LogWarning(inner, "Không chốt / nhả được dòng giữ chỗ RequestId {RequestId}", requestId);
                }

                throw;
            }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationExportResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-07-02-22: Thành công / Thành công một phần, chưa xoá, còn hạn. Hết hạn ⇒ xoá file; <c>FileDeletedAt</c> CHỈ khi máy này xoá được (A-130 mục 2). Còn hạn mà file vắng trên máy này ⇒ báo, KHÔNG đánh dấu.
    /// [Side-effect] Mỗi lần tải MỘT dòng nhật ký (R-07-02-25). Lô khách sạn khác ⇒ không thấy.
    /// </remarks>
    public async Task<APIResponse<ExportFileDto>> DownloadExportAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var now = AppClock.Now;
            var batch = await _exports.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
            if (batch is null || batch.Result is EStayDeclarationExportResult.Creating or EStayDeclarationExportResult.Failed || batch.FileName is null)
                return APIResponseWith<ExportFileDto>.WithMessage(false, DeclarationRules.MsgNotFound);

            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            if (!CanDownload(batch, now))
            {
                if (batch.FileDeletedAt is null && _files.Delete(hotelId, batch.FileName))
                {
                    batch.FileDeletedAt = now;
                    await _logService.AddLogAsync("Declaration", batch.Id, $"DeleteDeclarationFile: xoá file hết hạn của lô {batch.Id}");
                    await _exports.SaveChangesAsync(ct);
                }

                return APIResponseWith<ExportFileDto>.WithMessage(false, DeclarationRules.MsgFileExpired);
            }

            var content = await _files.ReadAsync(hotelId, batch.FileName, ct);
            if (content is null) return APIResponseWith<ExportFileDto>.WithMessage(false, DeclarationRules.MsgFileNotOnServer);

            await _logService.AddLogAsync("Declaration", batch.Id, $"DownloadDeclarationFile: tải file của lô {batch.Id} ({batch.RowCount} hồ sơ)");
            await _exports.SaveChangesAsync(ct);
            return APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = batch.FileName, Content = content });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: khoá của dòng GIỮ CHỖ trong <c>CommandRequest</c> cho một RequestId: «P:» + SHA-1 (hex) của mã — khoá sinh xác định (DDL CommandRequest: «khoá sinh xác định»), ≤ 64 ký tự.
    /// Repository có phạm vi chỉ cho THÊM dòng không có cột Id (không sửa / xoá) nên giữ chỗ và kết quả là HAI dòng. Tham số: mã ý định. Trả về: khoá giữ chỗ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <returns>Khoá giữ chỗ.</returns>
    public static string PendingKey(string requestId)
        => "P:" + Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(requestId ?? string.Empty)));

    /// <summary>
    /// Hàm làm gì: tra RequestId của lệnh Xuất: đã có kết quả (OK / ERR-STATE) ⇒ trả kết quả cũ; còn dòng giữ chỗ mới (≤ 15 phút) ⇒ IN_PROGRESS; còn lại ⇒ null (đi tiếp). Tham số: mã; token huỷ.
    /// Trả về: phản hồi hoặc null. Tác dụng phụ: hai lần đọc.
    /// </summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi hoặc null.</returns>
    private async Task<APIResponse<DeclarationExportResultDTO>?> KnownExportAsync(string requestId, CancellationToken ct)
    {
        if (await _requests.GetByRequestIdAsync(requestId, ct) is not null)
            return await _guard.ReplayAsync<DeclarationExportResultDTO>(requestId, DeclarationRules.MsgErrState, rebuild: x => AttachExcludedNamesAsync(x, ct), ct);
        var marker = await _requests.GetByRequestIdAsync(PendingKey(requestId), ct);
        return marker is not null && !IsAbandoned(marker) ? InProgress() : null;
    }

    /// <summary>
    /// Hàm làm gì: GIỮ CHỖ RequestId (A-130 mục 1) bằng dòng CommandRequest khoá <see cref="PendingKey"/> «PENDING» trong giao dịch riêng (khoá chính HotelId + RequestId ⇒ hai lần gửi cùng lúc chỉ một bên thắng).
    /// Dòng giữ chỗ bỏ dở quá 15 phút (lần trước chết giữa chừng) ⇒ đi tiếp. Tham số: mã; token huỷ. Trả về: null khi được chạy, ngược lại phản hồi trả ngay. Tác dụng phụ: thêm một dòng CommandRequest.
    /// </summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Null hoặc phản hồi.</returns>
    private async Task<APIResponse<DeclarationExportResultDTO>?> ReserveExportAsync(string requestId, CancellationToken ct)
    {
        var key = PendingKey(requestId);
        if (await _requests.GetByRequestIdAsync(key, ct) is { } marker)
            return IsAbandoned(marker) ? null : InProgress();
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _requests.AddAsync(new CommandRequest
                {
                    RequestId = key, ResultCode = CommandRequestGuard.CodeOk, ReasonCode = PendingReason, ResultJson = null, IsUsed = false, CreatedDate = AppClock.Now,
                }, ct);
                await _requests.SaveChangesAsync(ct);
            }, cancellationToken: ct);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex))
        {
            _logger.LogInformation("RequestId {RequestId} vừa được lần gửi song song giữ chỗ", requestId);
            return await KnownExportAsync(requestId, ct) ?? InProgress();
        }
    }

    /// <summary>Hàm làm gì: ghi kết quả OK dưới đúng RequestId (DC-08). Tham số: mã; kết quả; token huỷ. Trả về: tác vụ. Tác dụng phụ: thêm một dòng CommandRequest (trùng ⇒ bỏ qua, lần song song đã ghi).</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="result">Kết quả xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private async Task CompleteExportAsync(string requestId, DeclarationExportResultDTO result, CancellationToken ct)
    {
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () => await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct), cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ConcurrentWriteConflict.IsConflict(ex))
        {
            _logger.LogInformation("Kết quả RequestId {RequestId} đã được ghi trước", requestId);
        }
    }

    /// <summary>
    /// Hàm làm gì: kết thúc lệnh KHÔNG tạo lô: lưu ERR-STATE kèm câu dưới RequestId (giao diện nhận ERR-STATE thì sinh mã mới; gửi lại cùng mã trả đúng câu này, không treo «đang xử lý»).
    /// Tham số: mã; mã lý do; câu; token huỷ. Trả về: phản hồi ERR-STATE. Tác dụng phụ: thêm một dòng CommandRequest ERR-STATE.
    /// </summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="reasonCode">Mã lý do.</param>
    /// <param name="message">Câu trả người dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi ERR-STATE.</returns>
    private Task<APIResponse<DeclarationExportResultDTO>> ReleaseExportAsync(string requestId, string reasonCode, string message, CancellationToken ct)
        => _guard.RejectStateAsync<DeclarationExportResultDTO>(requestId, reasonCode, message, ct);

    /// <summary>Hàm làm gì: dòng giữ chỗ bị bỏ dở (quá 15 phút — cùng ngưỡng lô treo R-07-02-17). Tham số: dòng. Trả về: true khi bỏ dở. Tác dụng phụ: không.</summary>
    /// <param name="stored">Dòng CommandRequest.</param>
    /// <returns>Bị bỏ dở.</returns>
    private static bool IsAbandoned(CommandRequest stored) => stored.CreatedDate < AppClock.Now.AddMinutes(-DeclarationRules.StaleCreatingMinutes);

    /// <summary>Hàm làm gì: phản hồi «lần gửi trước cùng mã đang chạy» (ResultCode IN_PROGRESS — giao diện GIỮ mã). Trả về: phản hồi. Tác dụng phụ: không.</summary>
    /// <returns>Phản hồi.</returns>
    private static APIResponse<DeclarationExportResultDTO> InProgress()
    {
        var response = APIResponseWith<DeclarationExportResultDTO>.WithMessage(false, DeclarationRules.MsgExportInProgress);
        response.Data = new DeclarationExportResultDTO { ResultCode = DeclarationRules.CodeInProgress };
        return response;
    }

    /// <summary>
    /// Hàm làm gì: tập hồ sơ được chọn (R-07-02-4, 19): từng dòng 1…500, hoặc theo bộ lọc 1…5.000 (trần [AI-PROPOSED]). Tham số: lệnh; token huỷ. Trả về: Id hoặc (null, thông điệp, ô). Tác dụng phụ: đọc.
    /// </summary>
    /// <param name="command">Lệnh xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id hoặc lỗi.</returns>
    private async Task<(List<int>? Ids, string? Error, string? Field)> ExportSelectionAsync(DeclarationExportCommand command, CancellationToken ct)
    {
        if (command.SelectAllByFilter == true)
        {
            var nationalities = await NationalitiesAsync(ct);
            var (filter, error, field) = BuildFilter(new DeclarationSearchCommand
            {
                ArrivalDateFrom = command.ArrivalDateFrom, ArrivalDateTo = command.ArrivalDateTo, GuestKind = command.GuestKind, Keyword = command.Keyword,
                OnlyCheckinReverted = command.OnlyCheckinReverted, ExportId = command.ExportId,
            }, nationalities, withStatus: false);
            if (filter is null) return (null, error, field);
            var scope = ExportAllFilter(filter);   // decisions #23: máy chủ tự ép CHỈ Sẵn sàng
            List<int> all;
            if (command.OverdueOnly == true)
            {
                var (rows, _) = await _declarations.SearchByDeadlineAsync(OverdueScope(scope), await DeadlineQueryAsync(await ActualNowAsync(ct), ct), 0, 1, DeclarationRules.MaxExportAll + 1, ct);   // R-07-04-16: so hạn theo giờ nghiệp vụ
                all = rows.Select(x => x.Row.Id).ToList();
            }
            else
            {
                all = (await _declarations.ListFilteredAsync(scope, ct)).Select(x => x.Id).ToList();
            }

            return all.Count > DeclarationRules.MaxExportAll ? (null, DeclarationRules.MsgExportAllLimit, nameof(command.SelectAllByFilter)) : (all, null, null);
        }

        var ids = command.Ids.Distinct().ToList();
        if (ids.Count == 0) return (null, DeclarationRules.MsgIdsRequired, nameof(command.Ids));
        return ids.Count > DeclarationRules.MaxExportBatch ? (null, DeclarationRules.MsgExportLimit, nameof(command.Ids)) : (ids, null, null);
    }

    /// <summary>
    /// Hàm làm gì: gắn họ tên cho hồ sơ bị loại để người thao tác nhận ra — CHỈ ở phản hồi, không lưu (decisions #4). Đọc lỗi ⇒ để trống tên, không làm hỏng lệnh.
    /// </summary>
    private async Task AttachExcludedNamesAsync(DeclarationExportResultDTO result, CancellationToken ct)
    {
        var ids = result.Excluded.Select(x => x.Id).Distinct().ToList();
        if (ids.Count == 0) return;
        try
        {
            var rows = (await _declarations.GetAllAsync(x => ids.Contains(x.Id) && x.ErasureRequestedAt == null, ct)).ToDictionary(x => x.Id);
            foreach (var line in result.Excluded)
                if (rows.TryGetValue(line.Id, out var row)) line.FullName = DisplayName(row);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không đọc được tên cho {RecordCount} hồ sơ bị loại khi xuất", ids.Count);
        }
    }

    /// <summary>
    /// Hàm làm gì: hồ sơ đã chọn còn đủ điều kiện xuất sau khi làm mới phòng-đơn (R-07-02-3, 5); hồ sơ bị loại thêm vào <paramref name="excluded"/> kèm mã lý do.
    /// Tham số: mã hồ sơ; danh sách loại; token huỷ. Trả về: hồ sơ đủ điều kiện (không theo dõi). Tác dụng phụ: làm mới phòng-đơn (ghi hồ sơ / lịch sử REFRESH).
    /// </summary>
    /// <param name="ids">Mã hồ sơ đã chọn.</param>
    /// <param name="excluded">Danh sách hồ sơ bị loại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hồ sơ đủ điều kiện.</returns>
    private async Task<List<StayDeclaration>> EligibleForExportAsync(List<int> ids, List<DeclarationRowResultDTO> excluded, bool readyOnly, CancellationToken ct)
    {
        var before = (await _declarations.GetAllAsync(x => ids.Contains(x.Id) && x.ErasureRequestedAt == null, ct)).ToDictionary(x => x.Id);
        var failedRooms = await RefreshRoomsAsync(before.Values.Where(x => !x.IsPersonalDataCleared), ct);
        var after = (await _declarations.GetAllAsync(x => ids.Contains(x.Id) && x.ErasureRequestedAt == null, ct)).ToDictionary(x => x.Id);

        var eligible = new List<StayDeclaration>();
        foreach (var id in ids)
        {
            if (!after.TryGetValue(id, out var row)) { excluded.Add(Rejected(id, "NOT_FOUND", DeclarationRules.MsgNotFound)); continue; }
            if (failedRooms.Contains(row.ReservationRoomId)) { excluded.Add(Rejected(id, "READ_FAILED", "Không làm mới được dữ liệu của hồ sơ, hãy thử lại")); continue; }
            var wasEligibleStatus = before[id].Status is EStayDeclarationStatus.Ready or EStayDeclarationStatus.Exported;
            if (readyOnly && row.Status == EStayDeclarationStatus.Exported)
            {
                excluded.Add(Rejected(id, CommandRequestGuard.CodeErrState, DeclarationRules.MsgExportedMeanwhile));
                continue;
            }

            if (row.Status is not (EStayDeclarationStatus.Ready or EStayDeclarationStatus.Exported))
            {
                excluded.Add(wasEligibleStatus ? Rejected(id, CommandRequestGuard.CodeErrState, DeclarationRules.MsgErrState) : Rejected(id, "NOT_ELIGIBLE", "Hồ sơ không ở trạng thái Sẵn sàng hoặc Đã xuất"));
                continue;
            }

            if (row.IsObsolete || row.IsPersonalDataCleared || row.CheckinRevertedAt is not null)
            {
                excluded.Add(Rejected(id, "NOT_ELIGIBLE", "Hồ sơ hết hiệu lực, đã dọn dữ liệu hoặc Cần huỷ khai báo"));
                continue;
            }

            var missing = StayDeclarationMissingCodes.Split(row.MissingCodes);
            if (missing.Count > 0)
            {
                excluded.Add(Rejected(id, "MISSING", "Còn thiếu: " + string.Join(", ", missing.Select(StayDeclarationMissingCodes.Label))));
                continue;
            }

            eligible.Add(row);
        }

        return eligible;
    }

    /// <summary>
    /// Hàm làm gì: tạo MỘT lô (R-07-02-6…18): giao dịch A → đọc giấy tờ → kiểm ký tự XML TỪNG hồ sơ (A-130 mục 4) → dựng + ghi file (kèm hạn giữ) → giao dịch C. Tham số: khách sạn; mã hồ sơ của lô; bộ lọc ngày (truy vết); cấu hình; token huỷ.
    /// Trả về: DTO lô sau giao dịch C (null khi không còn hồ sơ nào vào lô) + hồ sơ rớt ở giao dịch A. Tác dụng phụ: ghi CSDL, ghi file tạm, nhật ký (một dòng lô + một dòng mỗi hồ sơ đổi trạng thái).
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="seen">Hồ sơ của lô như lúc xét đủ điều kiện.</param>
    /// <param name="arrivalFrom">Bộ lọc từ ngày.</param>
    /// <param name="arrivalTo">Bộ lọc đến ngày.</param>
    /// <param name="settings">Cấu hình.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lô đã tạo và hồ sơ bị loại.</returns>
    private async Task<(DeclarationExportBatchDTO? Batch, List<DeclarationRowResultDTO> Dropped)> ExportBatchAsync(int hotelId, IReadOnlyList<SeenRecord> seen, DateOnly? arrivalFrom, DateOnly? arrivalTo,
        DeclarationSettingValues settings, CancellationToken ct)
    {
        var createdAt = AppClock.Now;
        var (batch, dropped) = await _transaction.ExecuteInTransactionAsync(() => OpenBatchAsync(seen, arrivalFrom, arrivalTo, createdAt, ct), cancellationToken: ct);
        if (batch is null) return (null, dropped);

        // Sau giao dịch A: đọc số + loại giấy tờ (VW-18) MỘT lệnh cho cả lô, trừ hồ sơ miễn theo tuổi — số chỉ ở bộ nhớ và trong file (R-07-02-7, 9).
        var rows = await _declarations.GetAllAsync(x => x.LastExportId == batch.Id && x.Status == EStayDeclarationStatus.Exported, ct);
        var exempt = rows.Where(x => x.NoIdDocument && string.IsNullOrWhiteSpace(x.IdentificationCard)).Select(x => x.Id).ToHashSet();
        var customerIds = rows.Where(x => !exempt.Contains(x.Id) && x.CustomerId != null).Select(x => x.CustomerId!.Value).Distinct().ToList();
        Dictionary<int, Customer>? cards;
        try
        {
            cards = customerIds.Count == 0 ? [] : (await _customers.SearchAsync(predicate: x => customerIds.Contains(x.Id),
                select: x => new Customer { Id = x.Id, HotelId = x.HotelId, IdentificationCard = x.IdentificationCard, IdentificationType = x.IdentificationType, IsAnonymized = x.IsAnonymized },
                cancellationToken: ct)).ToDictionary(x => x.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không đọc được giấy tờ của khách cho lô xuất {BatchId}", batch.Id);
            cards = null;
        }

        var failures = new Dictionary<int, string>();   // hồ sơ → mã chi tiết (KHONG_DOC_DUOC_GIAY_TO · KY_TU_KHONG_HOP_LE)
        var lines = new List<DeclarationExportLine>();
        foreach (var row in rows.OrderBy(x => x.ArrivedAt).ThenBy(x => x.Id))
        {
            DeclarationExportLine line;
            if (exempt.Contains(row.Id))
            {
                line = new DeclarationExportLine(row.FullName ?? string.Empty, row.NationalityCode ?? string.Empty, string.Empty, "Không có giấy tờ", row.ArrivedAt ?? createdAt);
            }
            else if (cards is null || row.CustomerId is not { } cid || !cards.TryGetValue(cid, out var card) || card.IsAnonymized || string.IsNullOrWhiteSpace(card.IdentificationCard))
            {
                failures[row.Id] = StayDeclarationErrorCodes.IdUnreadable;   // R-07-02-8
                continue;
            }
            else
            {
                line = new DeclarationExportLine(row.FullName ?? string.Empty, row.NationalityCode ?? string.Empty, card.IdentificationCard,
                    card.IdentificationType?.ToDisplayName() ?? string.Empty, row.ArrivedAt ?? createdAt);
            }

            if (!DeclarationFileFormatter.IsValidLine(line))
            {
                failures[row.Id] = StayDeclarationErrorCodes.InvalidCharacters;   // A-130 mục 4: loại RIÊNG hồ sơ này, hồ sơ khác vẫn xuất
                continue;
            }

            lines.Add(line);
        }

        string? fileName = null;
        var expiresAt = createdAt.AddHours(settings.ExportFileRetentionHours);   // R-07-02-15
        if (lines.Count > 0)
        {
            try
            {
                fileName = DeclarationFileFormatter.FileName(hotelId, createdAt, batch.Id);
                await _files.SaveAsync(hotelId, fileName, DeclarationFileFormatter.Build(lines), expiresAt, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Dựng / ghi file khai báo lỗi ở lô {BatchId}", batch.Id);
                fileName = null;
            }
        }

        var closed = await _transaction.ExecuteInTransactionAsync(
            () => CloseBatchAsync(batch.Id, failures, fileName, lines.Count, expiresAt, ct), cancellationToken: ct);
        return (ToBatchDto(closed, AppClock.Now), dropped);
    }

    /// <summary>
    /// Hàm làm gì: giao dịch A (R-07-02-6): khoá rồi đọc lại TỪNG hồ sơ (mã tăng dần — decisions #18); hồ sơ đang bị giữ, không còn, hoặc đã đổi trạng thái / đổi lô / hết hiệu lực so với lúc xét
    /// đủ điều kiện ⇒ loại (R-07-02-19: không nộp trùng khi hai người cùng xuất). Còn hồ sơ ⇒ lô Đang tạo + hồ sơ Sẵn sàng → Đã xuất (Đã xuất giữ), <c>ExportedContentVersion</c>, <c>LastExportId</c>,
    /// lịch sử EXPORT, nhật ký. Chạy TRONG giao dịch (có thể chạy lại ⇒ danh sách loại dựng mới mỗi lần).
    /// Tham số: hồ sơ lúc xét; bộ lọc ngày; giờ tạo; token huỷ. Trả về: lô đã lưu (null khi không còn hồ sơ — không tạo lô rỗng) và hồ sơ bị loại. Tác dụng phụ: giữ khoá hàng, ghi CSDL.
    /// </summary>
    /// <param name="seen">Hồ sơ như lúc xét đủ điều kiện.</param>
    /// <param name="arrivalFrom">Bộ lọc từ ngày.</param>
    /// <param name="arrivalTo">Bộ lọc đến ngày.</param>
    /// <param name="createdAt">Giờ tạo lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lô và hồ sơ bị loại.</returns>
    private async Task<(StayDeclarationExport? Batch, List<DeclarationRowResultDTO> Dropped)> OpenBatchAsync(IReadOnlyList<SeenRecord> seen, DateOnly? arrivalFrom, DateOnly? arrivalTo, DateTime createdAt, CancellationToken ct)
    {
        var rows = new List<StayDeclaration>();
        var dropped = new List<DeclarationRowResultDTO>();
        foreach (var was in seen.OrderBy(x => x.Id))
        {
            if (!await _rowLock.LockDeclarationAsync(was.Id, DeclarationRules.RowLockTimeout, ct))
            {
                dropped.Add(Rejected(was.Id, DeclarationRules.CodeBusy, DeclarationRules.MsgBusy));
                continue;
            }

            var row = await _declarations.FirstOrDefaultAsync(x => x.Id == was.Id && x.ErasureRequestedAt == null, asNoTracking: false, cancellationToken: ct);
            if (row is not null) await _declarations.ReloadEntityAsync(row, ct);   // hàng có thể đã được theo dõi từ bước làm mới ⇒ đọc lại giá trị SAU khi giữ khoá
            if (row is null || row.ErasureRequestedAt is not null)
            {
                dropped.Add(Rejected(was.Id, "NOT_FOUND", DeclarationRules.MsgNotFound));
                continue;
            }

            if (row.Status != was.Status || row.LastExportId != was.LastExportId || row.IsObsolete || row.IsPersonalDataCleared || row.CheckinRevertedAt is not null)
            {
                dropped.Add(Rejected(was.Id, CommandRequestGuard.CodeErrState, row.Status == EStayDeclarationStatus.Exported ? DeclarationRules.MsgExportedMeanwhile : DeclarationRules.MsgErrState));
                continue;
            }

            rows.Add(row);
        }

        if (rows.Count == 0) return (null, dropped);

        var batch = new StayDeclarationExport
        {
            ArrivalDateFrom = arrivalFrom, ArrivalDateTo = arrivalTo, FormatCode = DeclarationFileFormatter.DefaultFormatCode, Result = EStayDeclarationExportResult.Creating,
            CreatedDate = createdAt, CreatedUser = _currentUser.UserId,
        };
        await _exports.AddAsync(batch, ct);
        await _exports.SaveChangesAsync(ct);

        foreach (var row in rows)
        {
            var from = row.Status;
            row.Status = EStayDeclarationStatus.Exported;
            row.ExportedContentVersion = row.ContentVersion;
            row.LastExportId = batch.Id;
            row.UpdatedDate = createdAt;
            row.UpdatedUser = _currentUser.UserId;
            await AddHistoryAsync(row, from, EStayDeclarationStatus.Exported, StayDeclarationTriggers.Export, batch.Id, null, createdAt, ct);
            if (from != EStayDeclarationStatus.Exported)
                await _logService.AddLogAsync("Declaration", row.Id, "ExportDeclaration: " + StatusChange(from, EStayDeclarationStatus.Exported));
        }

        await _logService.AddLogAsync("Declaration", batch.Id, $"ExportDeclaration: tạo lô xuất {batch.Id} gồm {rows.Count} hồ sơ");   // chỉ đếm hồ sơ thật sự vào lô
        await _declarations.SaveChangesAsync(ct);
        return (batch, dropped);
    }

    /// <summary>
    /// Hàm làm gì: giao dịch C (R-07-02-8, 17, 18; A-130 mục 4): hồ sơ không đọc được giấy tờ ⇒ Lỗi KHONG_DOC_DUOC_GIAY_TO; hồ sơ có ký tự không hợp lệ XML ⇒ Lỗi (ErrorCode LOI_TAO_FILE theo CHECK của DDL,
    /// lịch sử Detail KY_TU_KHONG_HOP_LE); lỗi file ⇒ mọi hồ sơ còn Đã xuất của lô ⇒ Lỗi LOI_TAO_FILE; ghi kết quả lô + hạn giữ. Chạy TRONG giao dịch.
    /// Tham số: mã lô; hồ sơ lỗi riêng → mã chi tiết; tên file (null = lỗi / không có file); số dòng vào file; hạn giữ file; token huỷ. Trả về: lô sau khi đóng. Tác dụng phụ: ghi CSDL + nhật ký.
    /// </summary>
    /// <param name="batchId">Mã lô.</param>
    /// <param name="failures">Hồ sơ lỗi riêng và mã chi tiết.</param>
    /// <param name="fileName">Tên file đã ghi (null khi lỗi).</param>
    /// <param name="lineCount">Số dòng đã đưa vào file.</param>
    /// <param name="expiresAt">Hạn giữ file.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lô đã đóng.</returns>
    private async Task<StayDeclarationExport> CloseBatchAsync(int batchId, Dictionary<int, string> failures, string? fileName, int lineCount, DateTime expiresAt, CancellationToken ct)
    {
        var now = AppClock.Now;
        var batch = await _exports.FirstOrDefaultAsync(x => x.Id == batchId, asNoTracking: false, cancellationToken: ct) ?? throw new InvalidOperationException("Lô xuất không còn");
        var rows = await _declarations.SearchAsync(asNoTracking: false, predicate: x => x.LastExportId == batchId && x.Status == EStayDeclarationStatus.Exported, cancellationToken: ct);
        var fileOk = fileName is not null;
        var failed = 0;
        foreach (var row in rows)
        {
            var detail = failures.TryGetValue(row.Id, out var code) ? code : !fileOk ? StayDeclarationErrorCodes.FileFailed : null;
            if (detail is null) continue;
            row.Status = EStayDeclarationStatus.Error;
            row.ErrorCode = detail == StayDeclarationErrorCodes.IdUnreadable ? StayDeclarationErrorCodes.IdUnreadable : StayDeclarationErrorCodes.FileFailed;
            row.ErrorMessage = detail switch
            {
                StayDeclarationErrorCodes.IdUnreadable => DeclarationRules.MsgIdUnreadable,
                StayDeclarationErrorCodes.InvalidCharacters => DeclarationRules.MsgInvalidCharacters,
                _ => DeclarationRules.MsgFileFailed,
            };
            row.UpdatedDate = now;
            row.UpdatedUser = _currentUser.UserId;
            await AddHistoryAsync(row, EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error, StayDeclarationTriggers.Export, batchId, detail, now, ct);
            await _logService.AddLogAsync("Declaration", row.Id, "ExportDeclaration: " + StatusChange(EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error) + "; Thông điệp lỗi: đã đổi");
            failed++;
        }

        batch.RowCount = fileOk ? lineCount : 0;
        batch.FailedCount = failed;
        batch.Result = !fileOk || lineCount == 0 ? EStayDeclarationExportResult.Failed : failed > 0 ? EStayDeclarationExportResult.PartiallySucceeded : EStayDeclarationExportResult.Succeeded;
        batch.FileName = fileOk && lineCount > 0 ? fileName : null;
        batch.FileExpiresAt = batch.FileName is null ? null : expiresAt;
        batch.ErrorMessage = batch.Result == EStayDeclarationExportResult.Failed ? DeclarationRules.MsgFileFailed : null;
        await _logService.AddLogAsync("Declaration", batch.Id, $"ExportDeclaration: lô {batch.Id} — {batch.Result.ToDisplayName()}, {batch.RowCount} hồ sơ vào file, {batch.FailedCount} hồ sơ lỗi");
        await _exports.SaveChangesAsync(ct);
        return batch;
    }

    /// <summary>
    /// Hàm làm gì: lô Đang tạo quá 15 phút ⇒ Lỗi; hồ sơ Đã xuất của lô ⇒ Lỗi LOI_TAO_FILE (R-07-02-17). Tham số: giờ; token huỷ. Trả về: tác vụ. Tác dụng phụ: ghi CSDL + nhật ký khi có lô treo.
    /// </summary>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private async Task RecoverStaleBatchesAsync(DateTime now, CancellationToken ct)
    {
        var cutoff = now.AddMinutes(-DeclarationRules.StaleCreatingMinutes);
        if (!await _exports.AnyAsync(x => x.Result == EStayDeclarationExportResult.Creating && x.CreatedDate < cutoff, ct)) return;
        await _transaction.ExecuteInTransactionAsync(async () =>
        {
            var stale = await _exports.SearchAsync(asNoTracking: false, predicate: x => x.Result == EStayDeclarationExportResult.Creating && x.CreatedDate < cutoff, cancellationToken: ct);
            foreach (var batch in stale)
            {
                batch.Result = EStayDeclarationExportResult.Failed;
                batch.ErrorMessage = DeclarationRules.MsgStaleBatch;
                var batchId = batch.Id;
                var rows = await _declarations.SearchAsync(asNoTracking: false, predicate: x => x.LastExportId == batchId && x.Status == EStayDeclarationStatus.Exported, cancellationToken: ct);
                foreach (var row in rows)
                {
                    row.Status = EStayDeclarationStatus.Error;
                    row.ErrorCode = StayDeclarationErrorCodes.FileFailed;
                    row.ErrorMessage = DeclarationRules.MsgFileFailed;
                    row.UpdatedDate = now;
                    row.UpdatedUser = _currentUser.UserId;
                    await AddHistoryAsync(row, EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error, StayDeclarationTriggers.Export, batchId, StayDeclarationErrorCodes.FileFailed, now, ct);
                }

                await _logService.AddLogAsync("Declaration", batch.Id, $"ExportDeclaration: lô {batch.Id} treo quá {DeclarationRules.StaleCreatingMinutes} phút ⇒ Lỗi, {rows.Count} hồ sơ chuyển Lỗi");
            }

            await _exports.SaveChangesAsync(ct);
        }, cancellationToken: ct);
    }

    /// <summary>
    /// Hàm làm gì: xoá file tạm của lô hết hạn hoặc không còn hồ sơ Đã xuất (R-07-02-16); <c>FileDeletedAt</c> CHỈ khi máy này xoá được file (A-130 mục 2 — file vắng ở máy khác không bị đánh dấu).
    /// Lô còn hồ sơ Đã xuất tra bằng MỘT truy vấn tập. Tham số: giờ; token huỷ. Trả về: tác vụ. Tác dụng phụ: xoá tệp, ghi CSDL + nhật ký.
    /// </summary>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private async Task PurgeFilesAsync(DateTime now, CancellationToken ct)
    {
        var live = await _exports.SearchAsync(asNoTracking: false, predicate: x => x.FileName != null && x.FileDeletedAt == null, cancellationToken: ct);
        if (live.Count == 0) return;
        var liveIds = live.Select(x => x.Id).ToList();
        var stillExported = (await _declarations.SearchAsync<int>(
                predicate: x => x.LastExportId != null && liveIds.Contains(x.LastExportId.Value) && x.Status == EStayDeclarationStatus.Exported,
                select: x => x.LastExportId!.Value, cancellationToken: ct))
            .ToHashSet();
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var purged = 0;
        foreach (var batch in live)
        {
            var expired = batch.FileExpiresAt is not { } expires || now >= expires;
            if (!expired && stillExported.Contains(batch.Id)) continue;
            if (!_files.Delete(hotelId, batch.FileName!)) continue;
            batch.FileDeletedAt = now;
            await _logService.AddLogAsync("Declaration", batch.Id, $"DeleteDeclarationFile: xoá file tạm của lô {batch.Id} ({(expired ? "hết hạn" : "không còn hồ sơ Đã xuất")})");
            purged++;
        }

        if (purged > 0) await _exports.SaveChangesAsync(ct);
    }

    /// <summary>Hàm làm gì: dòng kết quả bị loại. Tham số: mã hồ sơ; mã lý do; câu. Trả về: dòng. Tác dụng phụ: không.</summary>
    /// <param name="id">Mã hồ sơ.</param>
    /// <param name="reasonCode">Mã lý do.</param>
    /// <param name="message">Câu lý do.</param>
    /// <returns>Dòng kết quả.</returns>
    private static DeclarationRowResultDTO Rejected(int id, string reasonCode, string message) => new() { Id = id, Ok = false, ReasonCode = reasonCode, Message = message };

    /// <summary>Hồ sơ như lúc xét đủ điều kiện xuất: mã, trạng thái, lô xuất gần nhất.</summary>
    private sealed record SeenRecord(int Id, EStayDeclarationStatus Status, int? LastExportId);
}
