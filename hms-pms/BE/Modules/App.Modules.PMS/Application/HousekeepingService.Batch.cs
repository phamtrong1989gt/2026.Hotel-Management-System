using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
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
/// Phần LÔ của <see cref="HousekeepingService"/> (K65 M3 / M4 — F-05-03 R-05-03-15…23; SM-09, DC-13, TX-16): chia lô CF-10 theo mã phòng tăng dần (lô con k mang mã chống lặp «RequestId#k»),
/// MỖI dòng MỘT giao dịch TX-12 (một dòng lỗi không hoàn lại dòng khác), đọc lại ngày hệ thống mỗi dòng (lệch ⇒ dừng ERR-DAY), ERR-BUSY / ERR-STATE / lỗi bất ngờ (ERR-ROW) là dòng Lỗi không dừng lô;
/// Thử lại chỉ dòng Lỗi trong CHÍNH lô; Tiếp tục chỉ dòng «Chưa xử lý (ERR-DAY)» với ngày mới. <c>CommandRequest</c> chỉ lưu OK (lỗi theo dòng nằm ở <c>BatchOperationItem</c>).
/// <para>Sửa sau review #30: bảng lô DÙNG CHUNG ⇒ chỉ nhận lô có <c>OperationType</c> của Buồng phòng; khi lô đã bắt đầu chạy thì KHÔNG theo token của yêu cầu (đóng hộp / rớt mạng không bỏ dở lô) và lô LUÔN được khép
/// (không kẹt «Đang chạy»); mỗi dòng ghi NHỊP vào lô, lô «Đang chạy» quá 2 × (CF-31 + 5 giây) không nhịp là lô kẹt ⇒ Thử lại / Tiếp tục gỡ được (điều phối chốt Q2); lô đang chạy ở yêu cầu khác ⇒ BATCH_RUNNING.</para>
/// <para>Vòng sửa 2026-12-09 (dev «làm 4 điểm backlog»): mã yêu cầu đã dùng cho NỘI DUNG khác lô đã lưu (đích hoặc tập phòng khác — KHÔNG so ngày và giá trị mong đợi từng phòng, vì «Tiếp tục» đổi ngày của lô và phát lại hợp lệ có thể mang ngày khác) ⇒ REQUEST_ID_CONFLICT trước mọi ghi;
/// lô «kẹt» xét theo NHỊP GẦN NHẤT CỦA CẢ Ý ĐỊNH (lô con chưa bắt đầu chạy mang nhịp cũ của lúc tạo nhưng lô trước nó vừa khép ⇒ tiến trình còn sống); dòng tóm tắt lô ghi dưới đối tượng «Housekeeping» (Id «BatchOperation:{Id lô}») để hiện ở nút «Lịch sử» của màn.</para>
/// GAP (decisions #3 / #4 / #6): trạng thái đích đọc từ <c>OperationType</c>; giá trị mong đợi của dòng đến từ lệnh; lô chạy đồng bộ trong yêu cầu.
/// </summary>
public partial class HousekeepingService
{
    /// <summary>
    /// Hàm làm gì: K65 M3 — đặt trạng thái cho nhiều phòng. Tham số: <paramref name="command"/> — lệnh lô; <paramref name="ct"/> — token huỷ (chỉ dùng TRƯỚC khi lô bắt đầu chạy).
    /// Trả về: bảng kết quả gộp (OK; ERR-DUP khi gửi lại sau khi đã xong; Status true kèm <c>ResultCode = ERR-DAY</c> khi lô dừng do đổi ngày; BATCH_RUNNING khi lô đang chạy ở yêu cầu khác) hoặc lỗi hình dạng.
    /// Tác dụng phụ: tạo lô + dòng, chạy từng dòng, nhật ký, EV-16, EV-26.
    /// </summary>
    /// <remarks>[Rule] Phòng khách sạn khác ⇒ 403 TRƯỚC khi tạo lô (R-05-03-2). Trần 1000 phòng ở máy chủ. Gửi lại cùng RequestId khi chưa xong ⇒ dùng lại lô đã tạo, chỉ chạy dòng chưa có kết quả (R-05-03-20).
    /// Cùng RequestId mà đích hoặc tập phòng KHÁC lô đã lưu (kể cả lô đã xong) ⇒ REQUEST_ID_CONFLICT, không ghi gì, lô cũ nguyên vẹn; so tập phòng không theo thứ tự và gộp mọi lô con CF-10; KHÔNG so ngày / giá trị mong đợi.</remarks>
    /// <param name="command">Lệnh lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchUpdate(HousekeepingBatchCommand command, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            if (CommandRequestGuard.ValidateRequestId<HousekeepingBatchResultDTO>(requestId) is { } badId)
                return badId;
            if (requestId.Length > HousekeepingRules.BatchRequestIdMaxLength || requestId.Contains('#'))
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgBatchRequestIdTooLong, CommandRequestGuard.FieldRequestId);
            if (command.TargetStatus is null)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusRequired, nameof(HousekeepingBatchCommand.TargetStatus));
            if (!HousekeepingRules.IsValidStatus(command.TargetStatus))
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusInvalid, nameof(HousekeepingBatchCommand.TargetStatus));
            if (command.ExpectedDate is null)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgExpectedDateRequired, nameof(HousekeepingBatchCommand.ExpectedDate));
            var rows = (command.Items ?? []).Where(x => x is not null).ToList();
            if (rows.Count == 0)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgItemsRequired, nameof(HousekeepingBatchCommand.Items));
            if (rows.Count > HousekeepingRules.BatchItemsMax)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgItemsTooMany, nameof(HousekeepingBatchCommand.Items));
            if (rows.Any(x => x.RoomId is not > 0 || !HousekeepingRules.IsValidStatus(x.ExpectedHousekeepingStatus)))
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgStatusInvalid, nameof(HousekeepingBatchCommand.Items));

            var roomIds = rows.Select(x => x.RoomId!.Value).ToHashSet();
            if (await UsedForOtherContentAsync(requestId, command.TargetStatus!.Value, roomIds, ct))
                return BatchReject(HousekeepingRules.CodeRequestIdConflict, HousekeepingRules.MsgRequestIdConflict, requestId);   // TRƯỚC phát lại: nội dung khác ⇒ không được nhận bảng cũ như thể đã xong
            var replay = await Guard().ReplayAsync<HousekeepingBatchResultDTO>(requestId, HousekeepingRules.MsgErrState, r => RefillAsync(r, requestId, ct), ct);
            if (replay is not null)
                return Replayed(replay, requestId, requestId);

            // Mong đợi theo phòng (trùng phòng ⇒ giữ lần đầu); phòng khách sạn khác ⇒ 403 ở GetByIdsAsync (không tạo lô).
            var expected = new Dictionary<int, EHousekeepingStatus>();
            foreach (var row in rows)
                expected.TryAdd(row.RoomId!.Value, row.ExpectedHousekeepingStatus!.Value);
            var known = (await _rooms.GetByIdsAsync(expected.Keys.ToList(), ct)).ToDictionary(x => x.Id);
            var ordered = expected.Keys
                .OrderBy(id => known.ContainsKey(id) ? 0 : 1)
                .ThenBy(id => known.TryGetValue(id, out var r) ? r.Code : string.Empty, StringComparer.Ordinal)
                .ThenBy(id => id)
                .ToList();

            var hotel = await CurrentHotelAsync(ct);
            var batchSize = Math.Max(1, hotel?.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation);
            var timeout = HousekeepingRules.LockTimeout(hotel?.GateRunTimeoutSeconds);
            var target = command.TargetStatus!.Value;
            var ensured = await EnsureBatchesAsync(requestId, target, command.ExpectedDate.Value.Date, ordered.Chunk(batchSize).ToList(), ct);
            if (ensured.ErrorCode == HousekeepingRules.CodeRequestIdConflict)
                return BatchReject(HousekeepingRules.CodeRequestIdConflict, HousekeepingRules.MsgRequestIdConflict, requestId);
            if (ensured.Batches is null)
                return await RunningResultAsync(requestId, ct);

            var batches = ensured.Batches;
            var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            if (ensured.Reused && batches.Any(x => x.Status == EBatchStatus.Running) && !IsIntentStale(batches, AppClock.Now, timeout))
                return await RunningResultAsync(requestId, ct);   // gửi lại khi lần trước còn đang chạy ⇒ KHÔNG chạy song song cùng dòng

            await RunAsync(batches, items, target, item => expected.TryGetValue((int)item.TargetId, out var value) ? value : null, hotel);
            return await FinishAsync(requestId, requestId, batches);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingBatchResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: M3 «Thử lại dòng lỗi» (R-05-03-19) — chạy lại CHỈ dòng Lỗi trong chính các lô của ý định, lô sang Đang chạy rồi tính lại trạng thái cuối + EV-26 mới. Lô kẹt «Đang chạy» quá hạn được gỡ trước (dòng chưa chạy ⇒ Lỗi ERR-ROW).
    /// Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: bảng kết quả; BATCH_RUNNING khi còn lô đang chạy thật; BATCH_STATE_INVALID khi không có dòng Lỗi / còn lô dừng ERR-DAY;
    /// ITEMS_INCOMPLETE khi lệnh thiếu giá trị đang hiện của một dòng Lỗi. Tác dụng phụ: như <see cref="BatchUpdate"/>.
    /// </summary>
    /// <param name="command">Lệnh Thử lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchRetry(HousekeepingBatchRetryCommand command, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            var root = CommandRequestGuard.Normalize(command.BatchRequestId);
            if (CommandRequestGuard.ValidateRequestId<HousekeepingBatchResultDTO>(requestId) is { } badId)
                return badId;
            var replay = await Guard().ReplayAsync<HousekeepingBatchResultDTO>(requestId, HousekeepingRules.MsgErrState, r => RefillAsync(r, root, ct), ct);
            if (replay is not null)
                return Replayed(replay, requestId, root);

            var batches = await OwnBatchesAsync(root, ct);
            if (batches.Count == 0)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, ResponseMessages.NotFound);
            var hotel = await CurrentHotelAsync(ct);
            var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            await RecoverStaleAsync(batches, items, HousekeepingRules.LockTimeout(hotel?.GateRunTimeoutSeconds));
            if (batches.Any(x => x.Status == EBatchStatus.Running))
                return BatchReject(HousekeepingRules.CodeBatchRunning, HousekeepingRules.MsgBatchRunning, root);
            var errors = items.Where(x => x.Result == EBatchItemResult.Error).ToList();
            if (batches.Any(x => x.Status is EBatchStatus.AwaitingConfirm or EBatchStatus.StoppedByDayError) || errors.Count == 0 || !TryTarget(batches, out var target))
                return BatchReject(HousekeepingRules.CodeBatchStateInvalid, HousekeepingRules.MsgBatchStateInvalid, root);

            var shown = ShownOf(command.Items);
            if (errors.Any(x => !shown.ContainsKey((x.BatchId, x.ItemNo))))
                return BatchReject(HousekeepingRules.CodeItemsIncomplete, HousekeepingRules.MsgItemsIncomplete, root);   // KHÔNG lấy giá trị đang lưu làm mong đợi (review #30 mục 5)

            var reopened = errors.Select(x => x.BatchId).ToHashSet();
            foreach (var item in errors)
            {
                item.Result = EBatchItemResult.NotProcessed;
                item.ResultCode = null;
                _batchItems.Update(item);
            }
            foreach (var batch in batches.Where(x => reopened.Contains(x.Id)))
                Reopen(batch, batch.ExpectedDate);
            await _batches.SaveChangesAsync(ct);

            await RunAsync(batches, items, target, item => shown.TryGetValue((item.BatchId, item.ItemNo), out var value) ? value : null, hotel);
            return await FinishAsync(requestId, root, batches);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingBatchResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: M4 «Tiếp tục» (R-05-03-21) — lô Dừng do ERR-DAY sang Đang chạy với ngày hệ thống MỚI, chạy CHỈ dòng «Chưa xử lý (ERR-DAY)». Lô kẹt «Đang chạy» quá hạn được gỡ trước.
    /// Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: bảng kết quả; ERR-DAY khi ngày hệ thống lại đổi so với ngày người dùng xác nhận (không đổi gì); BATCH_RUNNING / BATCH_STATE_INVALID / ITEMS_INCOMPLETE như Thử lại.
    /// Tác dụng phụ: như <see cref="BatchUpdate"/>.
    /// </summary>
    /// <param name="command">Lệnh Tiếp tục.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    public async Task<APIResponse<HousekeepingBatchResultDTO>> BatchResume(HousekeepingBatchResumeCommand command, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            var root = CommandRequestGuard.Normalize(command.BatchRequestId);
            if (CommandRequestGuard.ValidateRequestId<HousekeepingBatchResultDTO>(requestId) is { } badId)
                return badId;
            if (command.ExpectedDate is null)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgExpectedDateRequired, nameof(HousekeepingBatchResumeCommand.ExpectedDate));
            var replay = await Guard().ReplayAsync<HousekeepingBatchResultDTO>(requestId, HousekeepingRules.MsgErrState, r => RefillAsync(r, root, ct), ct);
            if (replay is not null)
                return Replayed(replay, requestId, root);

            var batches = await OwnBatchesAsync(root, ct);
            if (batches.Count == 0)
                return APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, ResponseMessages.NotFound);
            var hotel = await CurrentHotelAsync(ct);
            var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
            await RecoverStaleAsync(batches, items, HousekeepingRules.LockTimeout(hotel?.GateRunTimeoutSeconds));
            if (batches.Any(x => x.Status == EBatchStatus.Running))
                return BatchReject(HousekeepingRules.CodeBatchRunning, HousekeepingRules.MsgBatchRunning, root);
            var stopped = batches.Where(x => x.Status == EBatchStatus.StoppedByDayError).ToList();
            if (stopped.Count == 0 || batches.Any(x => x.Status == EBatchStatus.AwaitingConfirm) || !TryTarget(batches, out var target))
                return BatchReject(HousekeepingRules.CodeBatchStateInvalid, HousekeepingRules.MsgBatchStateInvalid, root);

            var today = await SystemDateAsync(ct);
            if (today is null || today.Value != command.ExpectedDate.Value.Date)
                return BatchReject(HousekeepingRules.CodeErrDay, HousekeepingRules.MsgErrDay, root);   // ERR-DAY KHÔNG lưu theo RequestId (R-05-03-18)

            var stoppedIds = stopped.Select(x => x.Id).ToHashSet();
            var waiting = items.Where(x => stoppedIds.Contains(x.BatchId) && x.Result == EBatchItemResult.NotProcessed && x.ResultCode == HousekeepingRules.CodeErrDay).ToList();
            var shown = ShownOf(command.Items);
            if (waiting.Any(x => !shown.ContainsKey((x.BatchId, x.ItemNo))))
                return BatchReject(HousekeepingRules.CodeItemsIncomplete, HousekeepingRules.MsgItemsIncomplete, root);

            foreach (var item in waiting)
            {
                item.ResultCode = null;
                _batchItems.Update(item);
            }
            foreach (var batch in stopped)
                Reopen(batch, today.Value);
            await _batches.SaveChangesAsync(ct);

            await RunAsync(batches, items, target, item => shown.TryGetValue((item.BatchId, item.ItemNo), out var value) ? value : null, hotel);
            return await FinishAsync(requestId, root, batches);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingBatchResultDTO>(ex); }
    }

    /// <summary>Các lô CỦA BUỒNG PHÒNG thuộc một ý định (theo dõi để sửa) — lô cùng mã của module khác bị bỏ qua (bảng dùng chung).</summary>
    private async Task<List<BatchOperation>> OwnBatchesAsync(string root, CancellationToken ct)
        => (await _batches.GetByRootRequestIdAsync(root, tracking: true, ct)).Where(x => HousekeepingRules.IsHousekeepingOperation(x.OperationType)).ToList();

    /// <summary>Giá trị đang hiện của từng dòng do lệnh gửi (bỏ dòng hỏng; trùng khoá ⇒ lần đầu).</summary>
    private static Dictionary<(int BatchId, int ItemNo), EHousekeepingStatus> ShownOf(IEnumerable<HousekeepingBatchRowCommand>? rows)
        => (rows ?? []).Where(x => x is not null && HousekeepingRules.IsValidStatus(x.ExpectedHousekeepingStatus))
            .GroupBy(x => (x.BatchId, x.ItemNo)).ToDictionary(g => g.Key, g => g.First().ExpectedHousekeepingStatus!.Value);

    /// <summary>Nhịp gần nhất của lô: <c>UpdatedDate</c>, trống ⇒ <c>CreatedDate</c>.</summary>
    private static DateTime LastBeat(BatchOperation batch) => batch.UpdatedDate ?? batch.CreatedDate;

    /// <summary>
    /// Hàm làm gì: ý định có lô «Đang chạy» đã KẸT không — nhịp gần nhất của MỌI lô con (lô đã khép ghi nhịp lúc khép) cũ hơn 2 × (CF-31 + 5 giây) (<see cref="HousekeepingRules.IsStaleRunning"/>).
    /// Xét theo CẢ Ý ĐỊNH, không theo từng lô: lô con chưa bắt đầu chạy chỉ có nhịp cũ của lúc tạo, trong khi tiến trình đang chạy lô trước nó vẫn còn sống — gỡ nó là đụng vào lô đang chạy thật.
    /// Tham số: các lô của ý định; giờ hiện tại; thời hạn khoá. Trả về: kẹt hay không (không có lô Đang chạy ⇒ false). Tác dụng phụ: không.
    /// </summary>
    private static bool IsIntentStale(List<BatchOperation> batches, DateTime now, TimeSpan timeout)
        => batches.Any(x => x.Status == EBatchStatus.Running) && HousekeepingRules.IsStaleRunning(EBatchStatus.Running, batches.Max(LastBeat), now, timeout);

    /// <summary>
    /// Hàm làm gì: mã <paramref name="requestId"/> của lệnh lô MỚI đã dùng cho NỘI DUNG khác chưa — lô đã lưu dưới mã này (kể cả lô con «mã#k») có đích khác, hoặc hợp các phòng của mọi lô con khác tập phòng của lệnh (không theo thứ tự),
    /// hoặc mã đã dùng cho lô của module khác (bảng dùng chung). Chỉ so thứ lô lưu được: KHÔNG so ngày (Tiếp tục đổi ngày của lô; phát lại hợp lệ có thể mang ngày khác) và giá trị mong đợi từng phòng (không lưu). Chỉ đọc.
    /// Tham số: mã gốc; đích của lệnh; các Id phòng của lệnh; token huỷ. Trả về: true = xung đột (không ghi gì). Tác dụng phụ: một hoặc hai lần đọc có phạm vi.
    /// </summary>
    private async Task<bool> UsedForOtherContentAsync(string requestId, EHousekeepingStatus target, IReadOnlyCollection<int> roomIds, CancellationToken ct)
    {
        var stored = await _batches.GetByRootRequestIdAsync(requestId, tracking: false, ct);
        if (stored.Any(x => x.RequestId == requestId && !HousekeepingRules.IsHousekeepingOperation(x.OperationType)))
            return true;
        var own = stored.Where(x => HousekeepingRules.IsHousekeepingOperation(x.OperationType)).ToList();
        if (own.Count == 0)
            return false;
        if (own.Any(x => !HousekeepingRules.TryParseTarget(x.OperationType, out var value) || value != target))
            return true;
        var items = await _batchItems.GetByBatchIdsAsync(own.Select(x => x.Id).ToList(), tracking: false, ct);
        return !items.Select(x => (int)x.TargetId).ToHashSet().SetEquals(roomIds);
    }

    /// <summary>
    /// Hàm làm gì: phát lại của một lệnh lô — kết quả đã lưu theo <paramref name="requestId"/> thuộc ý định gốc KHÁC <paramref name="root"/> (mã lệnh đã dùng cho lô khác) ⇒ REQUEST_ID_CONFLICT, không trả bảng của lô khác như thể lệnh này đã xong.
    /// Tham số: phản hồi phát lại; mã của lệnh; mã ý định gốc của lệnh. Trả về: phản hồi phát lại hoặc từ chối. Tác dụng phụ: không.
    /// </summary>
    private static APIResponse<HousekeepingBatchResultDTO> Replayed(APIResponse<HousekeepingBatchResultDTO> replay, string requestId, string root)
        => replay.Data is { RequestId.Length: > 0 } stored && !string.Equals(stored.RequestId, root, StringComparison.Ordinal)
            ? BatchReject(HousekeepingRules.CodeRequestIdConflict, HousekeepingRules.MsgRequestIdConflict, requestId)
            : replay;

    /// <summary>Ghi nhịp «còn sống» vào lô (lưu cùng lần lưu kế tiếp).</summary>
    private void Beat(BatchOperation batch)
    {
        batch.UpdatedDate = AppClock.Now;
        batch.UpdatedUser = _currentUser.UserId;
        _batches.Update(batch);
    }

    /// <summary>Phản hồi «lô đang chạy ở yêu cầu khác» kèm bảng hiện có (Status false, mã BATCH_RUNNING).</summary>
    private async Task<APIResponse<HousekeepingBatchResultDTO>> RunningResultAsync(string root, CancellationToken ct)
    {
        var response = APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, HousekeepingRules.MsgBatchRunning);
        response.Data = await BuildBatchResultAsync(root, HousekeepingRules.CodeBatchRunning, ct);
        return response;
    }

    /// <summary>
    /// Hàm làm gì: gỡ lô KẸT «Đang chạy» (yêu cầu chạy nó đã chết — <see cref="HousekeepingRules.IsStaleRunning"/>): dòng chưa chạy ⇒ Lỗi ERR-ROW (Thử lại được), trừ dòng của phòng không còn / ngoài tập hiển thị (dòng lô Buồng phòng nay được đếm ⇒ phòng có dòng lô không xoá thật được; NOT_FOUND chỉ còn từ dữ liệu cũ đã lỡ xoá / phòng ngoài tập hiển thị / chạy đua tạo lô với xoá) ⇒ Bỏ qua NOT_FOUND như lúc chạy dòng — giao diện không có giá trị đang hiện của phòng đó nên Lỗi sẽ kẹt ITEMS_INCOMPLETE mãi; lô khép theo kết quả các dòng.
    /// Kẹt xét theo CẢ Ý ĐỊNH (<see cref="IsIntentStale"/>), tính MỘT lần trước vòng lặp (khép lô đầu ghi nhịp mới, không được làm các lô sau trông như còn sống); còn lô chạy thật ⇒ không đụng gì. Dòng đã có kết quả không bao giờ bị sửa.
    /// Tham số: các lô + dòng (đang theo dõi); thời hạn khoá. Tác dụng phụ: sửa + lưu dòng / lô, nhật ký tóm tắt, EV-26.
    /// </summary>
    private async Task RecoverStaleAsync(List<BatchOperation> batches, List<BatchOperationItem> items, TimeSpan timeout)
    {
        if (!IsIntentStale(batches, AppClock.Now, timeout))
            return;
        var running = batches.Where(x => x.Status == EBatchStatus.Running).ToList();
        var runningIds = running.Select(x => x.Id).ToHashSet();
        var pending = items.Where(x => runningIds.Contains(x.BatchId) && x.Result == EBatchItemResult.NotProcessed && x.ResultCode is null).ToList();
        var rooms = new Dictionary<int, Room>();
        var zones = new HashSet<int>();
        if (pending.Count > 0)
        {
            var none = CancellationToken.None;
            rooms = (await _rooms.GetByIdsAsync(pending.Select(x => (int)x.TargetId).Distinct().ToList(), none)).ToDictionary(x => x.Id);
            zones = (await HotelZoneIdsAsync(none)).ToHashSet();
        }
        foreach (var batch in running)
        {
            var own = items.Where(x => x.BatchId == batch.Id).ToList();
            foreach (var item in pending.Where(x => x.BatchId == batch.Id))
            {
                var gone = !rooms.TryGetValue((int)item.TargetId, out var room) || (room.Status && !zones.Contains(room.ZoneId));   // như RunRowAsync cho phòng mất / phòng đang dùng ngoài khu vực; phòng NGỪNG DÙNG ngoài khu vực vẫn ERR-ROW rồi «Thử lại» mới thành Bỏ qua (chấp nhận)
                item.Result = gone ? EBatchItemResult.Skipped : EBatchItemResult.Error;
                item.ResultCode = gone ? HousekeepingRules.CodeNotFound : HousekeepingRules.CodeRowFailed;
                _batchItems.Update(item);
            }
            _logger.LogWarning("Lô buồng phòng {BatchId} kẹt ở trạng thái đang chạy — gỡ để thử lại", batch.Id);
            await CloseBatchAsync(batch, own);
        }
    }

    /// <summary>Kết quả tạo / dùng lại lô của một ý định.</summary>
    private readonly record struct EnsuredBatches(List<BatchOperation>? Batches, bool Reused, string? ErrorCode);

    /// <summary>
    /// Hàm làm gì: tạo các lô con CHƯA có của ý định (lô k = phòng thứ (k-1)·CF-10+1 … k·CF-10), dòng ItemNo 1..n theo thứ tự chạy, kết quả «Chưa xử lý»; lô đã có (gửi lại) dùng nguyên.
    /// Tham số: mã gốc; đích; ngày mong đợi; các phần đã chia; token huỷ. Trả về: các lô theo k (đang theo dõi) + đã có từ trước không; mã đã dùng cho lô của MODULE KHÁC ⇒ REQUEST_ID_CONFLICT;
    /// vỡ chỉ mục duy nhất (lần gửi song song đang tạo) ⇒ Batches null. Tác dụng phụ: MỘT giao dịch thêm lô + dòng.
    /// </summary>
    private async Task<EnsuredBatches> EnsureBatchesAsync(string root, EHousekeepingStatus target, DateTime expectedDate, List<int[]> parts, CancellationToken ct)
    {
        var codes = parts.Select((_, i) => HousekeepingRules.SubRequestId(root, i + 1)).ToList();
        var found = await _batches.GetByRequestIdsAsync(codes, tracking: true, ct);
        if (found.Any(x => !HousekeepingRules.IsHousekeepingOperation(x.OperationType)))
            return new EnsuredBatches(null, false, HousekeepingRules.CodeRequestIdConflict);   // bảng DÙNG CHUNG: không dùng lại lô của module khác
        var existing = found.ToDictionary(x => x.RequestId!, StringComparer.Ordinal);
        var reused = existing.Count > 0;
        if (existing.Count == codes.Count)
            return new EnsuredBatches(codes.Select(x => existing[x]).ToList(), reused, null);

        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var now = AppClock.Now;
                for (var k = 0; k < parts.Count; k++)
                {
                    if (existing.ContainsKey(codes[k]))
                        continue;
                    var batch = new BatchOperation
                    {
                        OperationType = HousekeepingRules.OperationTypeFor(target),
                        Status = EBatchStatus.Running,
                        RequestId = codes[k],
                        ExpectedDate = expectedDate,
                        CreatedDate = now,
                        CreatedUser = _currentUser.UserId,
                    };
                    await _batches.AddAsync(batch, ct);
                    await _batches.SaveChangesAsync(ct);   // cần Id lô cho dòng
                    var itemNo = 0;
                    await _batchItems.AddRangeAsync(parts[k].Select(roomId => new BatchOperationItem
                    {
                        BatchId = batch.Id,
                        ItemNo = ++itemNo,
                        TargetId = roomId,
                        Result = EBatchItemResult.NotProcessed,
                    }).ToList(), ct);
                    await _batchItems.SaveChangesAsync(ct);
                    existing[codes[k]] = batch;
                }
            }, cancellationToken: ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogWarning("Lô buồng phòng {RequestId} đang được tạo bởi lần gửi song song", root);
            return new EnsuredBatches(null, true, HousekeepingRules.CodeBatchRunning);
        }
        return new EnsuredBatches(codes.Select(x => existing[x]).ToList(), reused, null);
    }

    /// <summary>
    /// Hàm làm gì: CHẠY các lô Đang chạy theo thứ tự k, mỗi lô các dòng «Chưa xử lý» chưa có mã theo ItemNo, nhóm CF-11 (TX-16). Ngày hệ thống lệch ngày mong đợi ⇒ dòng đó và MỌI dòng chưa chạy
    /// (của lô này và các lô sau) thành «Chưa xử lý (ERR-DAY)» (R-05-03-18). Xong mỗi lô ⇒ trạng thái cuối + dòng nhật ký tóm tắt + EV-26.
    /// <para>Đã bắt đầu chạy thì KHÔNG theo token của yêu cầu (<see cref="CancellationToken.None"/>): rớt mạng / đóng hộp không bỏ dở lô. Lỗi ngoài dòng (đọc ngày, lưu) ⇒ mọi dòng chưa chạy thành Lỗi ERR-ROW;
    /// lô nào còn «Đang chạy» được KHÉP trong <c>finally</c> — không bao giờ kẹt.</para>
    /// Tham số: các lô (đang theo dõi); mọi dòng của chúng (đang theo dõi); đích; hàm lấy giá trị mong đợi của dòng (null ⇒ ERR-STATE); khách sạn (CF-11, CF-31). Tác dụng phụ: ghi CSDL.
    /// </summary>
    private async Task RunAsync(List<BatchOperation> batches, List<BatchOperationItem> items, EHousekeepingStatus target, Func<BatchOperationItem, EHousekeepingStatus?> expectedOf, Hotel? hotel)
    {
        var none = CancellationToken.None;
        var chunk = Math.Max(1, hotel?.BatchChunkSize ?? HotelDefaults.BatchChunkSize);
        var timeout = HousekeepingRules.LockTimeout(hotel?.GateRunTimeoutSeconds);
        var running = batches.Where(x => x.Status == EBatchStatus.Running).OrderBy(x => x.Id).ToList();
        try
        {
            var zones = (await HotelZoneIdsAsync(none)).ToHashSet();
            var dayStopped = false;
            foreach (var batch in running)
            {
                var pending = items.Where(x => x.BatchId == batch.Id && x.Result == EBatchItemResult.NotProcessed && x.ResultCode is null).OrderBy(x => x.ItemNo).ToList();
                foreach (var part in pending.Chunk(chunk))
                {
                    foreach (var item in part)
                    {
                        if (!dayStopped && await SystemDateAsync(none) != batch.ExpectedDate?.Date)
                            dayStopped = true;
                        if (dayStopped)
                        {
                            item.ResultCode = HousekeepingRules.CodeErrDay;   // «Chưa xử lý (ERR-DAY)»
                            _batchItems.Update(item);
                            continue;
                        }
                        await RunRowAsync(batch, item, target, expectedOf(item), zones, timeout);
                    }
                    Beat(batch);
                    await _batches.SaveChangesAsync(none);
                }
                await CloseBatchAsync(batch, items.Where(x => x.BatchId == batch.Id).ToList());
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lô buồng phòng dừng giữa chừng — các dòng chưa chạy ghi Lỗi để thử lại");
            var openIds = running.Where(x => x.Status == EBatchStatus.Running).Select(x => x.Id).ToHashSet();
            foreach (var item in items.Where(x => openIds.Contains(x.BatchId) && x.Result == EBatchItemResult.NotProcessed && x.ResultCode is null))
            {
                item.Result = EBatchItemResult.Error;
                item.ResultCode = HousekeepingRules.CodeRowFailed;
                _batchItems.Update(item);
            }
        }
        finally
        {
            foreach (var batch in running.Where(x => x.Status == EBatchStatus.Running))
            {
                try { await CloseBatchAsync(batch, items.Where(x => x.BatchId == batch.Id).ToList()); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Không khép được lô buồng phòng {BatchId} — lô sẽ được gỡ khi quá hạn", batch.Id);
                }
            }
        }
    }

    /// <summary>
    /// Hàm làm gì: MỘT dòng = MỘT giao dịch TX-12 (R-05-03-17): khoá Room độc quyền → phòng không còn / ngoài tập hiển thị (khu vực loại Hotel — R-05-03-6) ⇒ Bỏ qua NOT_FOUND → thiếu giá trị mong đợi ⇒ Lỗi ERR-STATE
    /// → <see cref="HousekeepingRules.DecideBatchRow"/> → Đã xử lý thì ghi trạng thái + mốc (KHÔNG đổi ghi chú — R-05-03-16), nhật ký, EV-16 mang BatchId; kết quả dòng + nhịp lô ghi CÙNG giao dịch.
    /// Chờ khoá quá hạn ⇒ Lỗi ERR-BUSY; lỗi bất ngờ ⇒ Lỗi ERR-ROW (bỏ thay đổi dở của phòng) — không dừng lô. Tham số: lô; dòng; đích; mong đợi; khu vực Hotel; thời hạn khoá.
    /// </summary>
    private async Task RunRowAsync(BatchOperation batch, BatchOperationItem item, EHousekeepingStatus target, EHousekeepingStatus? expected, HashSet<int> hotelZones, TimeSpan timeout)
    {
        var none = CancellationToken.None;
        Room? room = null;
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var roomId = (int)item.TargetId;
                room = await _rowLock.LockRoomAsync(roomId, timeout, none)
                    ? await _rooms.GetByIdAsync(roomId, asNoTracking: false, cancellationToken: none)
                    : null;
                var (result, code) = room is null || (room.Status && !hotelZones.Contains(room.ZoneId))
                    ? (EBatchItemResult.Skipped, HousekeepingRules.CodeNotFound)
                    : expected is null
                        ? (EBatchItemResult.Error, HousekeepingRules.CodeErrState)
                        : HousekeepingRules.DecideBatchRow(room.Status, room.HousekeepingStatus, target, expected.Value);
                if (result == EBatchItemResult.Processed)
                {
                    await HousekeepingStatusWriter.ApplyStatusAsync(room!, target, AppClock.Now, HousekeepingRules.ActionUpdate, _logService, _events, batch.Id, none);
                    _rooms.Update(room!);
                }
                item.Result = result;
                item.ResultCode = code;
                _batchItems.Update(item);
                Beat(batch);
                await _batches.SaveChangesAsync(none);
            }, cancellationToken: none);
        }
        catch (HousekeepingLockTimeoutException)
        {
            await MarkRowErrorAsync(batch, item, room, HousekeepingRules.CodeErrBusy);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Dòng {ItemNo} của lô buồng phòng {BatchId} lỗi — ghi Lỗi, chạy tiếp", item.ItemNo, batch.Id);
            await MarkRowErrorAsync(batch, item, room, HousekeepingRules.CodeRowFailed);
        }
    }

    /// <summary>Ghi dòng Lỗi sau khi giao dịch của dòng đã rollback: bỏ thay đổi dở của phòng (nạp lại) rồi lưu kết quả dòng + nhịp lô.</summary>
    private async Task MarkRowErrorAsync(BatchOperation batch, BatchOperationItem item, Room? room, string code)
    {
        if (room is not null)
        {
            try { await _rooms.ReloadEntityAsync(room, CancellationToken.None); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Không nạp lại được phòng của dòng lô lỗi"); }
        }
        item.Result = EBatchItemResult.Error;
        item.ResultCode = code;
        _batchItems.Update(item);
        Beat(batch);
        await _batches.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>
    /// Hàm làm gì: đưa lô sang trạng thái cuối theo kết quả các dòng (SM-09), ghi MỘT dòng nhật ký tóm tắt (đối tượng BatchOperation, TRƯỚC khi lưu — R-05-03-35) rồi phát EV-26 (R-05-03-19).
    /// Tham số: lô (đang theo dõi); các dòng của lô. Tác dụng phụ: sửa + lưu lô, một dòng nhật ký, một sự kiện.
    /// </summary>
    private async Task CloseBatchAsync(BatchOperation batch, List<BatchOperationItem> items)
    {
        var none = CancellationToken.None;
        var id = batch.Id;
        var status = HousekeepingRules.FinalStatus(items);
        var processed = items.Count(x => x.Result == EBatchItemResult.Processed);
        var skipped = items.Count(x => x.Result == EBatchItemResult.Skipped);
        var errors = items.Count(x => x.Result == EBatchItemResult.Error);
        var waiting = items.Count(x => x.Result == EBatchItemResult.NotProcessed);
        var now = AppClock.Now;
        batch.Status = status;
        batch.UpdatedDate = now;
        batch.UpdatedUser = _currentUser.UserId;
        await _logService.AddLogAsync("Housekeeping", HousekeepingRules.BatchLogId(id),
            $"{HousekeepingRules.ActionUpdate}: lô {batch.RequestId} ({batch.OperationType}): {status.ToDisplayName()} — Đã xử lý {processed} · Bỏ qua {skipped} · Lỗi {errors} · Chưa xử lý {waiting}");
        _batches.Update(batch);
        await _batches.SaveChangesAsync(none);
        await _events.PublishAsync(new HousekeepingBatchFinishedEvent(batch.HotelId, id, status, processed, skipped, errors, waiting, now), none);
    }

    /// <summary>
    /// Hàm làm gì: kết thúc lệnh lô — mọi lô đã ở trạng thái cuối KHÁC «Dừng do ERR-DAY» ⇒ lưu <c>CommandRequest</c> OK cho <paramref name="requestId"/> (gửi lại ⇒ ERR-DUP); dựng bảng kết quả gộp của ý định <paramref name="root"/>.
    /// Tham số: mã của lệnh; mã ý định gốc; các lô. Trả về: phản hồi Status true (mã OK hoặc ERR-DAY). Tác dụng phụ: có thể thêm một dòng CommandRequest.
    /// </summary>
    private async Task<APIResponse<HousekeepingBatchResultDTO>> FinishAsync(string requestId, string root, List<BatchOperation> batches)
    {
        var none = CancellationToken.None;
        var stopped = batches.Any(x => x.Status == EBatchStatus.StoppedByDayError);
        if (!stopped)
        {
            try
            {
                await Guard().StoreOkAsync(requestId, CommandRequestGuard.Serialize(new HousekeepingBatchResultDTO { RequestId = root }), none);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                _logger.LogInformation("CommandRequest {RequestId} đã được lưu bởi lần gửi song song", requestId);
            }
        }
        var result = await BuildBatchResultAsync(root, stopped ? HousekeepingRules.CodeErrDay : HousekeepingRules.CodeOk, none);
        return APIResponseWith<HousekeepingBatchResultDTO>.StatusOk(result, stopped ? HousekeepingRules.MsgErrDay : null);
    }

    /// <summary>Dựng lại phần KHÔNG lưu của kết quả cũ khi phát lại (ERR-DUP): bảng gộp hiện có của ý định.</summary>
    private async Task RefillAsync(HousekeepingBatchResultDTO result, string root, CancellationToken ct)
    {
        var fresh = await BuildBatchResultAsync(string.IsNullOrEmpty(result.RequestId) ? root : result.RequestId, HousekeepingRules.CodeOk, ct);
        result.RequestId = fresh.RequestId;
        result.SystemDate = fresh.SystemDate;
        result.Batches = fresh.Batches;
        result.Items = fresh.Items;
        result.ProcessedCount = fresh.ProcessedCount;
        result.SkippedCount = fresh.SkippedCount;
        result.ErrorCount = fresh.ErrorCount;
        result.NotProcessedCount = fresh.NotProcessedCount;
    }

    /// <summary>Mở lại lô cho Thử lại / Tiếp tục: Đang chạy, ngày mong đợi (Tiếp tục: ngày mới), nhịp mới.</summary>
    private void Reopen(BatchOperation batch, DateTime? expectedDate)
    {
        batch.Status = EBatchStatus.Running;
        batch.ExpectedDate = expectedDate;
        Beat(batch);
    }

    /// <summary>Trạng thái đích CHUNG của các lô (đọc từ <c>OperationType</c> — decisions #3); lô không phải lô buồng phòng / lệch đích ⇒ false.</summary>
    private static bool TryTarget(List<BatchOperation> batches, out EHousekeepingStatus target)
    {
        target = default;
        var targets = new HashSet<EHousekeepingStatus>();
        foreach (var batch in batches)
        {
            if (!HousekeepingRules.TryParseTarget(batch.OperationType, out var value))
                return false;
            targets.Add(value);
        }
        if (targets.Count != 1)
            return false;
        target = targets.First();
        return true;
    }
}
