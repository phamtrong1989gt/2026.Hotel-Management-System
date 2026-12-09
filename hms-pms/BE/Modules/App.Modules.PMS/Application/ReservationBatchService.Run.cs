using System.Data;
using System.Globalization;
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
/// XÁC NHẬN VÀ CHẠY / THỬ LẠI / TIẾP TỤC (M06-F11-RUN · RETRY · RESUME; R-06-11-24…34). <c>BatchOperation</c> tạo lúc XÁC NHẬN (A-137 mục 3) — không có dòng Chờ xác nhận;
/// dòng Chặn vào lô với kết quả Lỗi kèm đúng mã Chặn, dòng đã ở trạng thái đích vào lô Bỏ qua. Chạy tuần tự theo ItemNo (= mã phòng-đơn tăng dần; Thêm nhiều phòng: thứ tự dòng), lô con CF-11.
/// </summary>
public partial class ReservationBatchService
{
    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchResultDTO>> Run(ReservationBatchRunCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            if (requestId.Length == 0 || requestId.Length > 60 || requestId.Contains('#'))
                return Refuse<ReservationBatchResultDTO>("REQUEST_ID_INVALID", "Mã yêu cầu không hợp lệ", nameof(command.RequestId));
            if (command.OperationType is not { } type || type == EReservationBatchOperation.ImportGuests)
                return Refuse<ReservationBatchResultDTO>("REQUIRED", "Chưa chọn loại thao tác", nameof(command.OperationType));
            var reservation = await FindReservationAsync(command.ReservationId, ct);
            if (reservation is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound, nameof(command.ReservationId));

            // [Guard] Gửi lại cùng RequestId (ngắt giữa chừng): trả bảng kết quả, CHỈ chạy dòng chưa có kết quả (R-06-11-25) — không chạy lại dòng Lỗi đã có kết quả.
            var existing = (await _batches.GetByRequestIdsAsync([requestId], tracking: true, ct)).FirstOrDefault();
            if (existing is not null)
                return await ContinueExistingAsync(existing, type, reservation, permissions, ct);

            var (preview, error, field) = await BuildPreviewAsync(command, permissions, ct);
            if (preview is null)
                return Refuse<ReservationBatchResultDTO>("VALIDATION", error!, field);
            if (preview.Rows.All(x => x.Level is EReservationBatchRowLevel.Block or EReservationBatchRowLevel.Skip))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeAllBlocked, ReservationBatchRules.MsgAllBlocked);
            if (preview.Warnings.Count > 0 && !command.AcknowledgedWarnings)
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeConfirmRequired, ReservationBatchRules.MsgConfirmRequired + ": " + string.Join("; ", preview.Warnings));
            if (preview.ReasonRequired && ReservationBatchRules.NormalizeReason(command.Reason) is null)
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeReasonRequired, ReservationBatchRules.MsgReasonRequired, nameof(command.Reason));

            var parameters = new ReservationBatchParams
            {
                ActualCheckOutTime = command.ActualCheckOutTime,
                ActualCheckInTime = command.ActualCheckInTime,
                ActualCheckOutChangeReason = ReservationBatchRules.NormalizeReason(command.ActualCheckOutChangeReason),
                Reason = ReservationBatchRules.NormalizeReason(command.Reason),
                NewCheckOutDate = command.NewCheckOutDate?.Date,
                // CÙNG từ điển với Xem trước (trùng phòng-đơn đã bị từ chối ở BuildPreviewAsync — review R3 major 2, A-146)
                Fees = ReservationBatchRules.FeeMap(command.Fees).Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value),
                Assignments = ReservationBatchRules.AssignmentMap(command.Assignments),
                AcknowledgedRooms = preview.Rows.Where(x => x.Level == EReservationBatchRowLevel.Warning && x.ReservationRoomId is not null).Select(x => x.ReservationRoomId!.Value).ToList(),
                AddRoomLines = type == EReservationBatchOperation.AddRooms
                    ? command.AddRoomLines.SelectMany(line => Enumerable.Range(0, line.Quantity ?? 0).Select(_ => new ReservationBatchAddRoomLine
                    {
                        RoomTypeId = line.RoomTypeId, Quantity = 1, CheckInTime = line.CheckInTime, CheckOutTime = line.CheckOutTime,
                        Adults = line.Adults, Childrens = line.Childrens, Babies = line.Babies, IsBreakfast = line.IsBreakfast ?? false,
                    })).ToList()
                    : [],
            };
            var seeds = preview.Rows.Select(row => new BatchOperationItem
            {
                ItemNo = row.ItemNo,
                TargetId = row.ReservationRoomId ?? 0,
                Result = row.Level switch
                {
                    EReservationBatchRowLevel.Block => EBatchItemResult.Error,
                    EReservationBatchRowLevel.Skip => EBatchItemResult.Skipped,
                    _ => EBatchItemResult.NotProcessed,
                },
                ResultCode = row.Level is EReservationBatchRowLevel.Block or EReservationBatchRowLevel.Skip ? ReservationBatchRules.Code(row.Code) : null,
            }).ToList();
            var messages = preview.Rows.Where(x => x.Level == EReservationBatchRowLevel.Block && x.Message is not null).ToDictionary(x => (0, x.ItemNo), x => x.Message!);

            var batch = await CreateBatchAsync(requestId, type, reservation, preview.SystemDate!.Value, parameters, preview.Warnings, seeds, ct);
            if (batch is null)
            {
                var raced = (await _batches.GetByRequestIdsAsync([requestId], tracking: true, ct)).FirstOrDefault();
                return raced is null
                    ? Refuse<ReservationBatchResultDTO>(ReservationRules.CodeErrBusy, ReservationRules.MsgBusy)
                    : await ContinueExistingAsync(raced, type, reservation, permissions, ct);
            }
            var rowMessages = messages.ToDictionary(x => (batch.Id, x.Key.Item2), x => x.Value);
            var items = await _items.GetByBatchIdsAsync([batch.Id], tracking: true, ct);
            var elsewhere = await RunPendingAsync(batch, items, type, parameters, permissions, reservation.BookingReference, rowMessages, null, CancellationToken.None);   // tải lại / đóng trang KHÔNG dừng lô giữa chừng (R-06-11-40)
            return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync([batch], items, rowMessages, elsewhere, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchResultDTO>(ex); }
    }

    /// <summary>
    /// Gửi lại cùng RequestId: lô phải cùng loại + cùng đơn; người gửi phải có quyền của lệnh đơn lẻ gốc (R-06-11-6 — gửi lại không qua Xem trước nên kiểm ở đây, review R3 minor 1, A-146);
    /// chạy tiếp dòng chưa có kết quả của lô Đang chạy.
    /// </summary>
    private async Task<APIResponse<ReservationBatchResultDTO>> ContinueExistingAsync(BatchOperation batch, EReservationBatchOperation type, Reservation reservation, ReservationBatchPermissions permissions, CancellationToken ct)
    {
        if (batch.OperationType != ReservationBatchRules.TypeCode(type) || batch.ReservationId != reservation.Id)
            return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgRequestReused);
        var rowPermission = ReservationBatchPermissions.RowPermission(type);
        if (!permissions.Has(rowPermission))
            return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeForbidden, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgForbidden, rowPermission));
        var items = await _items.GetByBatchIdsAsync([batch.Id], tracking: true, ct);
        var messages = new Dictionary<(int, int), string>();
        var elsewhere = batch.Status == EBatchStatus.Running
            && await RunPendingAsync(batch, items, type, ReadParams(batch), permissions, reservation.BookingReference, messages, null, CancellationToken.None);
        var result = await BuildResultAsync([batch], items, messages, elsewhere, ct);
        result.IsDuplicate = true;
        result.ResultCode = CommandRequestGuard.CodeDuplicate;
        return APIResponseWith<ReservationBatchResultDTO>.StatusOk(result);
    }

    /// <summary>
    /// Tạo MỘT lô (Đang chạy, RequestId, ExpectedDate, mã đơn, ParamsJson, cảnh báo đã xác nhận) + các dòng + MỘT dòng nhật ký «tạo lô» trong MỘT giao dịch.
    /// Trả về: lô, hoặc <c>null</c> khi lần gửi song song cùng RequestId vừa tạo (vỡ khoá duy nhất).
    /// </summary>
    private async Task<BatchOperation?> CreateBatchAsync(string requestId, EReservationBatchOperation type, Reservation reservation, DateTime systemDate,
        ReservationBatchParams parameters, List<string> warnings, List<BatchOperationItem> seeds, CancellationToken ct)
        => (await CreateBatchesAsync([(requestId, seeds)], type, reservation, systemDate, parameters, warnings, ct))?[0];

    /// <summary>
    /// Tạo MỌI lô con của MỘT ý định (lô nhập chia CF-10 dòng — R-06-13-21) + dòng + MỘT dòng nhật ký «tạo lô» trong MỘT giao dịch: lỗi giữa chừng KHÔNG để lại lô con thiếu
    /// (gửi lại sẽ không bỏ sót dòng — review #28 đợt 4 major 3). Trả về: các lô theo thứ tự, hoặc <c>null</c> khi lần gửi song song vừa tạo (vỡ khoá duy nhất).
    /// </summary>
    private async Task<List<BatchOperation>?> CreateBatchesAsync(IReadOnlyList<(string RequestId, List<BatchOperationItem> Seeds)> parts, EReservationBatchOperation type, Reservation reservation,
        DateTime systemDate, ReservationBatchParams parameters, List<string> warnings, CancellationToken ct)
    {
        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var created = new List<BatchOperation>();
                foreach (var (requestId, seeds) in parts)
                {
                    var batch = new BatchOperation
                    {
                        OperationType = ReservationBatchRules.TypeCode(type),
                        Status = EBatchStatus.Running,
                        RequestId = requestId,
                        ExpectedDate = systemDate.Date,
                        ReservationId = reservation.Id,
                        ParamsJson = WriteParams(parameters),
                        AcknowledgedWarnings = warnings.Count == 0 ? null : string.Join('\n', warnings),
                        CreatedDate = AppClock.Now,
                        CreatedUser = _currentUser.UserId,
                    };
                    await _batches.AddAsync(batch, ct);
                    await _batches.SaveChangesAsync(ct);   // cần Id lô cho dòng + nhật ký
                    foreach (var seed in seeds)
                        seed.BatchId = batch.Id;
                    await _items.AddRangeAsync(seeds, ct);
                    await _items.SaveChangesAsync(ct);
                    created.Add(batch);
                }
                var ids = string.Join(", ", created.Select(x => "#" + x.Id.ToString(CultureInfo.InvariantCulture)));
                await _logService.AddLogAsync("Reservation", reservation.Id, ReservationBatchRules.LogLine("tạo lô " + ids, created[0].OperationType, reservation.BookingReference,
                    parts.SelectMany(x => x.Seeds).ToList(), parameters.Reason));   // MỘT dòng cho cả lần xác nhận (lô nhập gộp mọi lô con)
                return created;
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogWarning("Lô đặt phòng {RequestId} đang được tạo bởi lần gửi song song", parts[0].RequestId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchResultDTO>> Retry(ReservationBatchRetryCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            if (CommandRequestGuard.ValidateRequestId<ReservationBatchResultDTO>(requestId) is { } shape)
                return shape;
            var batch = await FindBatchAsync(command.BatchId, ct);
            if (batch is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound, nameof(command.BatchId));
            var type = ReservationBatchRules.ParseType(batch.OperationType)!.Value;
            var rowPermission = ReservationBatchPermissions.RowPermission(type);
            if (!permissions.Has(rowPermission))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeForbidden, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgForbidden, rowPermission));
            var batches = await SiblingsAsync(batch, ct);
            var items = await _items.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);

            // [Guard] Gửi lại cùng RequestId của lần Thử lại đã xong ⇒ trả bảng hiện tại, KHÔNG chạy lại (ERR-DUP).
            if (await _guard.ReplayAsync<ReservationBatchResultDTO>(requestId, ReservationRules.MsgStateChanged, null, ct) is { Status: true })
            {
                var replay = await BuildResultAsync(batches, items, null, false, ct);
                replay.IsDuplicate = true;
                replay.ResultCode = CommandRequestGuard.CodeDuplicate;
                return APIResponseWith<ReservationBatchResultDTO>.StatusOk(replay);
            }
            // [Guard] lô (anh em) Dừng do ERR-DAY ⇒ phải Tiếp tục trước: Thử lại mà đóng lô thì dòng «Chưa xử lý (ERR-DAY)» kẹt vĩnh viễn (review R3 major 1, A-146).
            if (batches.Any(x => x.Status == EBatchStatus.StoppedByDayError))
                return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgRetryStopped);
            // Lô đang chạy (lần Thử lại trước chưa xong — kể cả gửi lại CÙNG RequestId) ⇒ trả bảng hiện tại + RunningElsewhere, không ERR-STATE (review R3 minor 2).
            if (batches.Any(x => x.Status == EBatchStatus.Running))
                return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync(batches, items, null, true, ct));
            var failed = items.Where(x => x.Result == EBatchItemResult.Error).ToList();
            if (failed.Count == 0)
                return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgNotRetryable);

            var reservation = await FindReservationAsync(batch.ReservationId!.Value, ct);
            if (reservation is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            if (systemDate is null)
                return Refuse<ReservationBatchResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);

            var messages = new Dictionary<(int, int), string>();
            var parameters = ReadParams(batch);
            var reblocked = new Dictionary<(int, int), (string Code, string? Message)>();
            if (type != EReservationBatchOperation.ImportGuests)
            {
                // [Rule] R-06-11-31 / -32: chạy lại bước xem trước cho các dòng Lỗi; cảnh báo mới ⇒ một khối xác nhận; dòng còn Chặn giữ Lỗi với mã mới, không chạy.
                var (preview, error, _) = await BuildPreviewAsync(RetryPreviewCommand(type, batch, failed, parameters), permissions, ct);
                if (preview is null)
                    return Refuse<ReservationBatchResultDTO>("VALIDATION", error!);
                if (preview.Warnings.Count > 0 && !command.AcknowledgedWarnings)
                    return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeConfirmRequired, ReservationBatchRules.MsgConfirmRequired + ": " + string.Join("; ", preview.Warnings));
                foreach (var row in preview.Rows.Where(x => x.Level == EReservationBatchRowLevel.Block && x.ReservationRoomId is not null))
                {
                    var item = failed.FirstOrDefault(x => x.TargetId == row.ReservationRoomId);
                    if (item is not null)
                        reblocked[(item.BatchId, item.ItemNo)] = (row.Code ?? "BLOCKED", row.Message);
                }
                parameters.AcknowledgedRooms = parameters.AcknowledgedRooms.Union(preview.Rows.Where(x => x.Level == EReservationBatchRowLevel.Warning && x.ReservationRoomId is not null)
                    .Select(x => x.ReservationRoomId!.Value)).ToList();
            }

            var claimed = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                foreach (var b in batches.Where(b => failed.Any(i => i.BatchId == b.Id)).OrderBy(x => x.Id))
                    if (!await _claim.TryClaimBatchAsync(b.Id, ct))
                        return false;
                foreach (var b in batches)
                    await _batches.ReloadEntityAsync(b, ct);
                if (batches.Any(x => x.Status is EBatchStatus.Running or EBatchStatus.StoppedByDayError))
                    return false;   // đọc lại dưới khoá: lần chạy khác vừa mở lại / lô vừa dừng do ngày ⇒ không đụng
                foreach (var item in failed)
                    await _items.ReloadEntityAsync(item, ct);
                failed = failed.Where(x => x.Result == EBatchItemResult.Error).ToList();
                foreach (var item in failed)
                {
                    if (reblocked.TryGetValue((item.BatchId, item.ItemNo), out var block))
                    {
                        item.ResultCode = ReservationBatchRules.Code(block.Code);
                        if (block.Message is not null)
                            messages[(item.BatchId, item.ItemNo)] = block.Message;
                    }
                    else
                    {
                        item.Result = EBatchItemResult.NotProcessed;
                        item.ResultCode = null;
                    }
                    _items.Update(item);
                }
                foreach (var b in batches.Where(b => failed.Any(i => i.BatchId == b.Id)))
                {
                    b.Status = EBatchStatus.Running;
                    b.ExpectedDate = systemDate.Value.Date;   // Thử lại là lệnh mới mang ExpectedDate mới (R-06-13-25) [AI-PROPOSED áp chung]
                    b.ParamsJson = WriteParams(parameters);
                    b.UpdatedDate = AppClock.Now;
                    b.UpdatedUser = _currentUser.UserId;
                    _batches.Update(b);
                    await _logService.AddLogAsync("Reservation", reservation.Id, ReservationBatchRules.LogLine("thử lại lô #" + b.Id.ToString(CultureInfo.InvariantCulture), b.OperationType,
                        reservation.BookingReference, items.Where(i => i.BatchId == b.Id).ToList(), parameters.Reason));
                }
                await _batches.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.ReadCommitted, ct);
            if (!claimed)
                return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync(batches, items, messages, true, ct));

            var import = type == EReservationBatchOperation.ImportGuests ? await LoadImportAsync(batch.HotelId, parameters.FileKey, reservation, ct) : null;
            var elsewhere = false;
            foreach (var b in batches.Where(x => x.Status == EBatchStatus.Running))
                elsewhere |= await RunPendingAsync(b, items.Where(x => x.BatchId == b.Id).ToList(), type, ReadParams(b), permissions, reservation.BookingReference, messages, import, CancellationToken.None);
            await AfterImportAsync(type, batches, items, parameters.FileKey, ct);
            await StoreOkAsync(requestId, ct);
            return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync(batches, items, messages, elsewhere, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchResultDTO>(ex); }
    }

    /// <summary>Lệnh xem trước dựng lại từ tham số đã lưu cho các dòng Lỗi (Thử lại không bắt nhập lại — A-137 mục 3).</summary>
    private static ReservationBatchPreviewCommand RetryPreviewCommand(EReservationBatchOperation type, BatchOperation batch, List<BatchOperationItem> failed, ReservationBatchParams p)
    {
        var ids = failed.Where(x => x.TargetId > 0).Select(x => (int)x.TargetId).ToList();
        var command = new ReservationBatchPreviewCommand
        {
            ReservationId = batch.ReservationId ?? 0, OperationType = type, ReservationRoomIds = ids,
            NewCheckOutDate = p.NewCheckOutDate, ActualCheckOutTime = p.ActualCheckOutTime, ActualCheckInTime = p.ActualCheckInTime, ActualCheckOutChangeReason = p.ActualCheckOutChangeReason, Reason = p.Reason,
            Fees = p.Fees.Where(x => ids.Contains(x.Key)).Select(x => new ReservationBatchFeeLine { ReservationRoomId = x.Key, Amount = x.Value }).ToList(),   // phí ngoài tập chọn bị từ chối (A-146)
            Assignments = p.Assignments.Where(x => ids.Contains(x.Key)).Select(x => new ReservationBatchAssignLine { ReservationRoomId = x.Key, RoomId = x.Value }).ToList(),
        };
        if (type == EReservationBatchOperation.AddRooms)
        {
            // Dòng Thêm nhiều phòng chưa có phòng-đơn: xem trước lại từng dòng lỗi theo tham số đã trải.
            command.AddRoomLines = failed.Select(x => x.ItemNo - 1).Where(i => i >= 0 && i < p.AddRoomLines.Count).Select(i => p.AddRoomLines[i]).ToList();
            if (command.AddRoomLines.Count == 0)
                command.AddRoomLines = [.. p.AddRoomLines.Take(1)];
        }
        return command;
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchResultDTO>> Resume(ReservationBatchResumeCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            if (CommandRequestGuard.ValidateRequestId<ReservationBatchResultDTO>(requestId) is { } shape)
                return shape;
            var batch = await FindBatchAsync(command.BatchId, ct);
            if (batch is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound, nameof(command.BatchId));
            var type = ReservationBatchRules.ParseType(batch.OperationType)!.Value;
            var rowPermission = ReservationBatchPermissions.RowPermission(type);
            if (!permissions.Has(rowPermission))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeForbidden, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgForbidden, rowPermission));
            var batches = await SiblingsAsync(batch, ct);
            var items = await _items.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            if (await _guard.ReplayAsync<ReservationBatchResultDTO>(requestId, ReservationRules.MsgStateChanged, null, ct) is { Status: true })
            {
                var replay = await BuildResultAsync(batches, items, null, false, ct);
                replay.IsDuplicate = true;
                replay.ResultCode = CommandRequestGuard.CodeDuplicate;
                return APIResponseWith<ReservationBatchResultDTO>.StatusOk(replay);
            }
            // Tiếp tục: lô Dừng do ERR-DAY, HOẶC lô kẹt Đang chạy (phiên chạy bị bỏ dở) — chỉ chạy được khi «nhận» lô thành công (review #28 đợt 4 major 4, chốt (2)).
            if (!batches.Any(x => x.Status is EBatchStatus.StoppedByDayError or EBatchStatus.Running))
                return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgNotResumable);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            if (systemDate is null)
                return Refuse<ReservationBatchResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
            if (!ReservationRules.TryParseDate(command.ConfirmedDate, out var confirmed) || confirmed.Date != systemDate.Value.Date)
                return Refuse<ReservationBatchResultDTO>(ReservationRules.CodeErrDay, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgDayChanged,
                    ReservationRules.TryParseDate(command.ConfirmedDate, out var shown) ? ReservationRules.ShowDate(shown) : "?", ReservationRules.ShowDate(systemDate.Value)), nameof(command.ConfirmedDate));
            var reservation = await FindReservationAsync(batch.ReservationId!.Value, ct);
            if (reservation is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound);

            var claimed = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var stopped = batches.Where(x => x.Status is EBatchStatus.StoppedByDayError or EBatchStatus.Running).OrderBy(x => x.Id).ToList();
                foreach (var b in stopped)
                    if (!await _claim.TryClaimBatchAsync(b.Id, ct))
                        return false;
                foreach (var b in stopped)
                {
                    await _batches.ReloadEntityAsync(b, ct);
                    if (b.Status is not (EBatchStatus.StoppedByDayError or EBatchStatus.Running))
                        continue;
                    foreach (var item in items.Where(x => x.BatchId == b.Id))
                    {
                        await _items.ReloadEntityAsync(item, ct);
                        if (item.Result == EBatchItemResult.NotProcessed && item.ResultCode == ReservationRules.CodeErrDay)
                        {
                            item.ResultCode = null;   // chỉ các dòng chưa có kết quả chạy lại (R-06-11-29)
                            _items.Update(item);
                        }
                    }
                    b.Status = EBatchStatus.Running;
                    b.ExpectedDate = systemDate.Value.Date;
                    b.UpdatedDate = AppClock.Now;
                    b.UpdatedUser = _currentUser.UserId;
                    _batches.Update(b);
                    await _logService.AddLogAsync("Reservation", reservation.Id, ReservationBatchRules.LogLine("tiếp tục lô #" + b.Id.ToString(CultureInfo.InvariantCulture) + " sang ngày " + ReservationRules.ShowDate(systemDate.Value),
                        b.OperationType, reservation.BookingReference, items.Where(i => i.BatchId == b.Id).ToList(), null));
                }
                await _batches.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.ReadCommitted, ct);
            var messages = new Dictionary<(int, int), string>();
            if (!claimed)
                return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync(batches, items, messages, true, ct));

            var parameters = ReadParams(batch);
            var import = type == EReservationBatchOperation.ImportGuests ? await LoadImportAsync(batch.HotelId, parameters.FileKey, reservation, ct) : null;
            var elsewhere = false;
            foreach (var b in batches.Where(x => x.Status == EBatchStatus.Running).OrderBy(x => x.Id))
                elsewhere |= await RunPendingAsync(b, items.Where(x => x.BatchId == b.Id).ToList(), type, ReadParams(b), permissions, reservation.BookingReference, messages, import, CancellationToken.None);
            await AfterImportAsync(type, batches, items, parameters.FileKey, ct);
            await StoreOkAsync(requestId, ct);
            return APIResponseWith<ReservationBatchResultDTO>.StatusOk(await BuildResultAsync(batches, items, messages, elsewhere, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchResultDTO>(ex); }
    }

    /// <summary>Lưu Thành công theo RequestId của Thử lại / Tiếp tục (giao dịch riêng; vỡ khoá duy nhất = lần gửi song song đã lưu).</summary>
    private async Task StoreOkAsync(string requestId, CancellationToken ct)
    {
        try
        {
            await _transaction.ExecuteInTransactionAsync(() => _guard.StoreOkAsync(requestId, "{}", ct), IsolationLevel.ReadCommitted, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogInformation("RequestId {RequestId} của lần chạy lô đã được lưu bởi lần gửi song song", requestId);
        }
    }

    /// <summary>
    /// Chạy các dòng còn chờ của MỘT lô Đang chạy theo ItemNo, nhóm CF-11 (TX-16); xong ⇒ đóng lô MỘT lần. Một dòng lỗi KHÔNG dừng lô; chỉ ERR-DAY dừng lô (R-06-11-29 / 30).
    /// Trả về: <c>true</c> khi lô đang bị một lần chạy KHÁC giữ (A-129 mục 6 — lần này dừng, không ghi thêm).
    /// </summary>
    private async Task<bool> RunPendingAsync(BatchOperation batch, List<BatchOperationItem> items, EReservationBatchOperation type, ReservationBatchParams parameters,
        ReservationBatchPermissions permissions, string bookingReference, Dictionary<(int, int), string> messages, ImportContext? import, CancellationToken ct)
    {
        if (batch.Status != EBatchStatus.Running)
            return false;
        var chunk = Math.Max(1, (await CurrentHotelAsync(ct))?.BatchChunkSize ?? 50);
        var pending = items.Where(ReservationBatchRules.IsPending).OrderBy(x => x.ItemNo).ToList();
        var dayStopped = false;
        foreach (var part in pending.Chunk(chunk))
        {
            foreach (var item in part)
            {
                ct.ThrowIfCancellationRequested();
                var outcome = await RunRowAsync(batch, item, type, parameters, permissions, messages, import, ct);
                if (outcome == RowOutcome.Elsewhere)
                    return true;
                if (outcome == RowOutcome.DayStop)
                {
                    dayStopped = true;
                    break;
                }
            }
            if (dayStopped)
                break;
        }
        return !await CloseBatchAsync(batch, items, dayStopped, bookingReference, ct);
    }

    /// <summary>
    /// MỘT dòng = MỘT giao dịch (TX-16): bước trước giao dịch (ghi phí huỷ CMD-02 commit riêng — R-06-11-16; CMD-04 của dòng nhập — R-06-13-15), rồi giao dịch:
    /// nhận lô → đọc lại dòng → gọi lệnh đơn lẻ → ghi kết quả dòng. Từ chối ⇒ lùi cả giao dịch rồi ghi Lỗi / Bỏ qua ở giao dịch riêng.
    /// </summary>
    private async Task<RowOutcome> RunRowAsync(BatchOperation batch, BatchOperationItem item, EReservationBatchOperation type, ReservationBatchParams parameters,
        ReservationBatchPermissions permissions, Dictionary<(int, int), string> messages, ImportContext? import, CancellationToken ct)
    {
        RowPrep prep;
        try
        {
            prep = await PrepareRowAsync(batch, item, type, parameters, permissions, import, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lô đặt phòng {BatchId} dòng {ItemNo}: lỗi ở bước chuẩn bị", batch.Id, item.ItemNo);
            prep = new RowPrep(new RowCall(false, ReservationBatchRules.CodeRowError, ReservationBatchRules.MsgRowError));
        }
        if (prep.Elsewhere)
            return RowOutcome.Elsewhere;
        if (prep.Refused is { } early)
            return await RecordAsync(batch, item, early, messages, ct);

        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _claim.TryClaimBatchAsync(batch.Id, ct))
                    return RowOutcome.Elsewhere;
                await _items.ReloadEntityAsync(item, ct);   // lần chạy khác có thể đã xử lý dòng này
                if (!ReservationBatchRules.IsPending(item))
                    return RowOutcome.Done;

                var call = await ExecuteRowAsync(batch, item, type, parameters, permissions, prep, ct);
                if (!call.Ok)
                    throw new RowRefusedException(call);
                item.Result = EBatchItemResult.Processed;
                item.ResultCode = null;
                if (call.TargetId is { } target)
                    item.TargetId = target;
                if (call.CustomerId is { } customer)
                    item.CustomerId = customer;
                _items.Update(item);
                await _items.SaveChangesAsync(ct);   // kết quả dòng CÙNG giao dịch của lệnh đơn lẻ (R-06-11-26)
                return RowOutcome.Done;
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (RowRefusedException refused)
        {
            return await RecordAsync(batch, item, refused.Call, messages, ct);
        }
        catch (ReservationLockTimeoutException)
        {
            // chờ khoá S TimeSystem quá hạn khi lô tự so ngày (AssignRoom / AddGuest) ⇒ ERR-BUSY, Thử lại được, không dừng lô (R-06-11-30)
            return await RecordAsync(batch, item, new RowCall(false, ReservationRules.CodeErrBusy, ReservationRules.MsgBusy), messages, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lô đặt phòng {BatchId} dòng {ItemNo} lỗi khi ghi", batch.Id, item.ItemNo);
            return await RecordAsync(batch, item, new RowCall(false, ReservationBatchRules.CodeRowError, ReservationBatchRules.MsgRowError), messages, ct);
        }
    }

    /// <summary>Kết quả bước trước giao dịch của một dòng.</summary>
    private sealed record RowPrep(RowCall? Refused = null, bool Elsewhere = false, int? CustomerId = null, ReservationGuestImportLine? Line = null);
}
