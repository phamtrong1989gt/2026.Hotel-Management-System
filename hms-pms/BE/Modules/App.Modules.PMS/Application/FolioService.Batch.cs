using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Khung LÔ partial-commit của ĐỢT 3 (DC-13, SM-09, TX-16; F-08-06 R-08-06-17…26 và M7 R-08-02-32…34): chia tập dòng thành lô con CF-10 dòng theo thứ tự đã sắp (lô con k mang mã «gốc#k»), MỖI dòng chạy MỘT lệnh ghi Folio
/// trong giao dịch TX-05 RIÊNG qua <see cref="ExecuteAsync{TResult}"/> với khoá con «mã-lượt#k.n» (DC-08) — dòng lỗi không hoàn lại dòng khác; ERR-DAY DỪNG lô (dòng chưa chạy «Chưa xử lý (ERR-DAY)»); ERR-BUSY là dòng Lỗi, không dừng lô.
/// Gửi lại cùng mã gốc ⇒ chỉ chạy dòng chưa có kết quả; lô đã xong ⇒ bảng cũ (ERR-DUP). Thử lại / Tiếp tục ⇒ mã MỚI (mã lượt) + mã gốc: chạy lại dòng Lỗi và dòng Chưa xử lý của CHÍNH lô (R-08-02-34).
/// KHÔNG chia tiếp lô con CF-11 (`Hotel.BatchChunkSize`): mỗi dòng đã là MỘT giao dịch riêng nên nhóm CF-11 không đổi tính nguyên tử hay khoá (decisions #48).
/// Đã bắt đầu chạy thì KHÔNG theo token của yêu cầu (đóng hộp / rớt mạng không bỏ dở lô — R-08-02-33); lô luôn được khép trạng thái cuối.
/// </summary>
public partial class FolioService
{
    /// <summary>Một dòng của lô đã kiểm hình dạng: đích (phòng-đơn), vị trí trong bảng nhập và hàm chạy MỘT lệnh ghi với khoá con cho trước.</summary>
    private sealed record FolioBatchPlan(int TargetId, int InputIndex, int? ReservationId, int? FolioReservationRoomId, int? Page, decimal? Total, Func<string, Task<APIResponse<FolioPostResultDTO>>> Run);

    /// <summary>Kết quả hiện ở lượt chạy này của một dòng (thông điệp / mã giao dịch / số tiền mới — không lưu ở bảng lô). <paramref name="Replayed"/> = khoá con đã ghi từ trước, lượt này chỉ nhận lại kết quả cũ.</summary>
    private sealed record FolioBatchOutcome(string? Message, int? TransactionId, decimal? Total, bool Replayed);

    /// <summary>Khoản ĐÃ GHI của một dòng, đọc từ chính giao dịch trong sổ.</summary>
    private sealed record FolioRecordedRow(int TransactionId, int? FolioReservationRoomId, int Page, decimal Total);

    /// <summary>Khoá con (DC-08) của một dòng ở một lượt chạy: «mã lượt#k.n».</summary>
    private static string ChildKey(string runId, int batchNo, int itemNo) => $"{runId}#{batchNo}.{itemNo}";

    /// <summary>Phản hồi từ chối CẢ lô: mã + câu báo + ô lỗi (nếu có). Không tạo lô, không chạy dòng nào.</summary>
    private static APIResponse<FolioBatchResultDTO> BatchReject(string code, string message, string? field = null)
    {
        var response = APIResponseWith<FolioBatchResultDTO>.WithMessage(false, message, field);
        response.Data = new FolioBatchResultDTO { ResultCode = code };
        return response;
    }

    /// <summary>Hình dạng mã chống lặp của lô: bắt buộc, ≤ 48 ký tự, không «#» (khoá con «gốc#k.n» ≤ 64).</summary>
    private static APIResponse<FolioBatchResultDTO>? ValidateBatchRequestId(string requestId, string? retryOf)
    {
        if (CommandRequestGuard.ValidateRequestId<FolioBatchResultDTO>(requestId) is { } bad)
            return bad;
        if (requestId.Length > FolioRules.BatchRequestIdMaxLength || requestId.Contains('#'))
            return BatchReject(FolioRules.CodeErrInput, $"Mã yêu cầu của lô tối đa {FolioRules.BatchRequestIdMaxLength} ký tự và không chứa «#»", CommandRequestGuard.FieldRequestId);
        if (retryOf is not null && (retryOf.Length > FolioRules.BatchRequestIdMaxLength || retryOf.Contains('#')))
            return BatchReject(FolioRules.CodeErrInput, "Mã lô cần thử lại không hợp lệ", "RetryOfRequestId");
        return null;
    }

    /// <summary>CF-10 của khách sạn đang mở (số dòng tối đa một lô).</summary>
    private async Task<int> BatchSizeAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return Math.Max(1, hotel?.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation);
    }

    /// <summary>
    /// Hàm làm gì: tạo / dùng lại lô của mã gốc rồi chạy các dòng cần chạy. Tham số: loại thao tác; mã gán của loại tiền phòng (null = lô dịch vụ); mã lượt (lệnh); mã gốc khi Thử lại / Tiếp tục; ngày hệ thống mong đợi; các dòng đã sắp (thứ tự chạy); token (chỉ dùng TRƯỚC khi chạy).
    /// Trả về: bảng kết quả. Tác dụng phụ: INSERT / UPDATE <c>BatchOperation</c>, <c>BatchOperationItem</c>; mỗi dòng một giao dịch ghi Folio.
    /// </summary>
    private async Task<APIResponse<FolioBatchResultDTO>> RunBatchAsync(string operationType, string? bindingCode, string requestId, string? retryOf, DateTime expectedDate, IReadOnlyList<FolioBatchPlan> plans, CancellationToken ct)
    {
        if (_batches is null || _batchItems is null)
            return BatchReject(FolioRules.CodeNotConfigured, FolioRules.MsgBatchNotWired);

        var root = retryOf ?? requestId;
        var size = await BatchSizeAsync(ct);
        var chunks = plans.Chunk(size).ToList();
        var timeout = await LockTimeoutAsync(ct);
        var existing = (await _batches.GetByRootRequestIdAsync(root, tracking: true, ct)).Where(x => x.OperationType == operationType).OrderBy(x => x.Id).ToList();
        List<BatchOperation> batches;
        List<BatchOperationItem> items;
        var retry = retryOf is not null;
        if (existing.Count == 0)
        {
            if (retry)
                return BatchReject(FolioRules.CodeBatchStateInvalid, "Không tìm thấy lô cần thử lại hoặc tiếp tục");
            try
            {
                batches = await CreateBatchesAsync(operationType, bindingCode, root, expectedDate, chunks, ct);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                _logger.LogWarning("Lô Folio {RequestId} đang được tạo bởi lần gửi song song", root);
                return BatchReject(FolioRules.CodeBatchRunning, "Lô này đang chạy ở một lần gửi khác, hãy chờ rồi tải lại kết quả");
            }

            items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
        }
        else
        {
            batches = existing;
            var batchIds = batches.Select(x => x.Id).ToList();
            // Cùng mã mà KHÁC loại tiền phòng: loại đang gửi chưa hề ghi, không được trả «đã ghi» của loại cũ (decisions #105).
            if (FolioBatchParams.Read(batches[0].ParamsJson).BindingCode is { } created && !string.Equals(created, bindingCode, StringComparison.OrdinalIgnoreCase))
                return BatchReject(FolioRules.CodeItemsMismatch, FolioRules.MsgBatchOtherBinding(created));
            items = await _batchItems.GetByBatchIdsAsync(batchIds, tracking: false, ct);
            if (!SameTargets(batches, items, chunks))
                return BatchReject(FolioRules.CodeItemsMismatch, "Danh sách dòng khác lô đã tạo — hãy gửi đúng các dòng của lô (hoặc mở lô mới)");
            var idle = batches.All(x => x.Status != EBatchStatus.Running);
            if (idle && !retry && items.All(x => x.Result != EBatchItemResult.NotProcessed || x.ResultCode == FolioRules.CodeErrDay))
                return await ReplayBatchAsync(root, requestId, batches, items, chunks, ct);
            // Thử lại / Tiếp tục mà không còn dòng Lỗi / Chưa xử lý: thường là bấm lại sau khi MẤT phản hồi của lần thử lại đã xong ⇒ trả bảng kết quả (ERR-DUP), không báo lỗi (review minor 5).
            if (idle && retry && !items.Any(x => x.Result == EBatchItemResult.Error || x.Result == EBatchItemResult.NotProcessed))
                return await ReplayBatchAsync(root, requestId, batches, items, chunks, ct);
            // NHẬN lô NGUYÊN TỬ (review major 2): khoá X dòng lô + đọc lại trạng thái dưới khoá («không Đang chạy hoặc Đang chạy đã quá hạn»); thua ⇒ một lần gửi khác vừa nhận ⇒ BATCH_RUNNING, không chạy dòng nào
            // (hai lệnh Thử lại song song không ghi tiền hai lần; đọc trạng thái rồi mới ghi như cũ thì cả hai cùng thấy «đã khép»).
            if (!await ClaimBatchesAsync(root, requestId, batches, timeout, ct))
                return BatchReject(FolioRules.CodeBatchRunning, "Lô này đang chạy ở một lần gửi khác, hãy chờ rồi tải lại kết quả");
            // Đọc lại dòng SAU khi nhận lô: lần gửi khác có thể vừa ghi xong giữa lúc đọc ở trên và lúc nhận, chạy theo bản cũ thì ghi lại dòng đã ghi (khoá con của lần Thử lại là mã mới nên không chặn được).
            items = await _batchItems.GetByBatchIdsAsync(batchIds, tracking: true, CancellationToken.None);
            await AdoptWrittenRowsAsync(root, requestId, batches, items);
        }

        var outcomes = await RunPlannedAsync(batches, items, chunks, requestId, retry, expectedDate);
        var dayStopped = batches.Any(x => x.Status == EBatchStatus.StoppedByDayError);
        var recorded = await LoadRecordedRowsAsync(root, requestId, batches, items, outcomes, CancellationToken.None);
        var result = BuildBatchResult(root, batches, items, chunks, outcomes, recorded, dayStopped ? FolioRules.CodeErrDay : CommandRequestGuard.CodeOk, duplicate: false);
        var response = APIResponseWith<FolioBatchResultDTO>.StatusOk(result);
        if (dayStopped)
            response.Message = outcomes.Values.FirstOrDefault(x => x.Message is not null && x.Message.StartsWith("Ngày hệ thống", StringComparison.Ordinal))?.Message ?? FolioRules.MsgStateFallback;
        return response;
    }

    /// <summary>
    /// Tạo mọi lô con («mã gốc#k», Đang chạy) kèm dòng «Chưa xử lý» trong MỘT giao dịch, trước khi chạy dòng nào. Trả về các lô theo thứ tự nhóm.
    /// Trùng mã lô (hai lần gửi song song) ⇒ <c>DbUpdateException</c>, nơi gọi đổi thành <c>BATCH_RUNNING</c>.
    /// </summary>
    private async Task<List<BatchOperation>> CreateBatchesAsync(string operationType, string? bindingCode, string root, DateTime expectedDate, List<FolioBatchPlan[]> chunks, CancellationToken ct)
    {
        var created = new List<BatchOperation>();
        var parameters = new FolioBatchParams { BindingCode = bindingCode }.WithRuns(root).Write();
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        await _transaction.ExecuteInTransactionAsync(async () =>
        {
            for (var k = 0; k < chunks.Count; k++)
            {
                var batch = new BatchOperation
                {
                    HotelId = hotelId, OperationType = operationType, Status = EBatchStatus.Running, RequestId = $"{root}#{k + 1}", ExpectedDate = expectedDate.Date,
                    CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId, ParamsJson = parameters,
                };
                await _batches!.AddAsync(batch, ct);
                await _batches.SaveChangesAsync(ct);   // cần Id lô cho dòng
                await _batchItems!.AddRangeAsync(chunks[k].Select((plan, i) => new BatchOperationItem
                {
                    BatchId = batch.Id, ItemNo = i + 1, TargetId = plan.TargetId, Result = EBatchItemResult.NotProcessed,
                }).ToList(), ct);
                await _batchItems.SaveChangesAsync(ct);
                created.Add(batch);
            }
        }, cancellationToken: ct);
        return created;
    }

    /// <summary>Lệnh gửi lại / thử lại PHẢI mang đúng các dòng của lô (cùng thứ tự, cùng đích) — không lấy giá trị đang lưu cho dòng không có trong lệnh.</summary>
    private static bool SameTargets(List<BatchOperation> batches, List<BatchOperationItem> items, List<FolioBatchPlan[]> chunks)
    {
        if (batches.Count != chunks.Count)
            return false;
        for (var k = 0; k < batches.Count; k++)
        {
            var own = items.Where(x => x.BatchId == batches[k].Id).OrderBy(x => x.ItemNo).Select(x => x.TargetId).ToList();
            if (!own.SequenceEqual(chunks[k].Select(x => (long)x.TargetId)))
                return false;
        }

        return true;
    }

    /// <summary>Lần nhận lô thua cuộc đua — chỉ để hoàn lại giao dịch nhận lô.</summary>
    private sealed class BatchClaimLostException : Exception;

    /// <summary>
    /// NHẬN mọi lô con trong giao dịch NGẮN: khoá ĐỘC QUYỀN các dòng lô → đọc LẠI trạng thái dưới khoá → có lô «Đang chạy» còn nhịp ⇒ thua (hoàn lại, false); không thì đặt «Đang chạy» + nhịp, ghi thêm mã lượt
    /// <paramref name="runId"/> vào tham số của lô (TRƯỚC khi chạy dòng nào, trên bản đọc dưới khoá để không đè mã lượt của lần gửi khác) rồi commit.
    /// Lõi cấm UpdateWhereAsync trên repository có phạm vi khách sạn nên dùng khoá hàng (review major 2 cho phép một trong hai cách).
    /// </summary>
    private async Task<bool> ClaimBatchesAsync(string root, string runId, List<BatchOperation> batches, TimeSpan timeout, CancellationToken ct)
    {
        var ids = batches.Select(x => x.Id).ToList();
        var now = AppClock.Now;
        var cutoff = now - TimeSpan.FromTicks(timeout.Ticks * 2);
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _rowLock.LockBatchesAsync(ids, timeout, ct);
                var fresh = (await _batches!.GetByRootRequestIdAsync(root, tracking: false, ct)).Where(x => ids.Contains(x.Id)).ToList();
                if (fresh.Count != ids.Count || fresh.Any(x => x.Status == EBatchStatus.Running && (x.UpdatedDate ?? x.CreatedDate) >= cutoff))
                    throw new BatchClaimLostException();
                foreach (var batch in batches)
                {
                    batch.Status = EBatchStatus.Running;
                    batch.ParamsJson = FolioBatchParams.Read(fresh.First(x => x.Id == batch.Id).ParamsJson).WithRuns(root, runId).Write();
                    Beat(batch);
                }

                await _batches.SaveChangesAsync(ct);
            }, cancellationToken: ct);
            return true;
        }
        catch (Exception ex) when (ex is BatchClaimLostException or App.Modules.PMS.Persistence.FolioLockTimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Vị trí (theo thứ tự lô → dòng, khớp thứ tự kế hoạch) của các dòng SẼ chạy ở lần gửi này: Thử lại / Tiếp tục (<paramref name="retry"/>) là dòng Lỗi hoặc Chưa xử lý; gửi lại cùng mã chỉ là dòng Chưa xử lý
    /// không vì sai ngày. null ⇒ không có lô của mã gốc.
    /// </summary>
    private async Task<List<int>?> PendingPositionsAsync(string operationType, string root, bool retry, CancellationToken ct)
    {
        if (_batches is null || _batchItems is null)
            return null;
        var batches = (await _batches.GetByRootRequestIdAsync(root, tracking: false, ct)).Where(x => x.OperationType == operationType).OrderBy(x => x.Id).ToList();
        if (batches.Count == 0)
            return null;
        var order = batches.Select((b, i) => (b.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var items = (await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: false, ct)).OrderBy(x => order[x.BatchId]).ThenBy(x => x.ItemNo).ToList();
        return items.Select((x, i) => (x, i))
            .Where(t => retry ? t.x.Result is EBatchItemResult.Error or EBatchItemResult.NotProcessed : t.x.Result == EBatchItemResult.NotProcessed && t.x.ResultCode != FolioRules.CodeErrDay)
            .Select(t => t.i).ToList();
    }

    /// <summary>
    /// Chạy các dòng cần chạy theo thứ tự lô → dòng. Thử lại: dòng Lỗi + Chưa xử lý; gửi lại: chỉ dòng Chưa xử lý. Mỗi dòng: khoá con «mã-lượt#k.n» → lệnh ghi Folio (giao dịch riêng) → kết quả dòng LƯU ngay.
    /// ERR-DAY ⇒ dừng: dòng đó và mọi dòng sau ghi «Chưa xử lý (ERR-DAY)», lô sang Dừng do ERR-DAY. Lỗi ngoài dòng ⇒ khép lô trong <c>finally</c>.
    /// </summary>
    private async Task<Dictionary<(int BatchId, int ItemNo), FolioBatchOutcome>> RunPlannedAsync(List<BatchOperation> batches, List<BatchOperationItem> items, List<FolioBatchPlan[]> chunks, string runId, bool retry, DateTime expectedDate)
    {
        var none = CancellationToken.None;
        var outcomes = new Dictionary<(int, int), FolioBatchOutcome>();
        var dayStopped = false;
        try
        {
            for (var k = 0; k < batches.Count; k++)
            {
                var batch = batches[k];
                var own = items.Where(x => x.BatchId == batch.Id).OrderBy(x => x.ItemNo).ToList();
                var pending = own.Where(x => x.Result == EBatchItemResult.NotProcessed || (retry && x.Result == EBatchItemResult.Error)).ToList();
                if (pending.Count == 0 && batch.Status != EBatchStatus.Running)
                    continue;

                batch.Status = EBatchStatus.Running;
                batch.ExpectedDate = expectedDate.Date;
                Beat(batch);
                await _batches!.SaveChangesAsync(none);
                foreach (var item in pending)
                {
                    if (dayStopped)
                    {
                        SetItem(item, EBatchItemResult.NotProcessed, FolioRules.CodeErrDay);
                        await _batchItems!.SaveChangesAsync(none);
                        continue;
                    }

                    var plan = chunks[k][item.ItemNo - 1];
                    APIResponse<FolioPostResultDTO> response;
                    try
                    {
                        response = await plan.Run(ChildKey(runId, k + 1, item.ItemNo));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Lô Folio: dòng {ItemNo} của lô {BatchId} lỗi bất ngờ", item.ItemNo, batch.Id);
                        response = Reject<FolioPostResultDTO>(FolioRules.RowUnexpected, "Lỗi bất ngờ khi ghi dòng này, hãy thử lại");
                    }

                    var (result, code) = Classify(response);
                    if (code == FolioRules.CodeErrDay)
                        dayStopped = true;
                    SetItem(item, result, code);
                    outcomes[(batch.Id, item.ItemNo)] = new FolioBatchOutcome(response.Message is { Length: > 0 } m ? m : null, response.Status ? response.Data?.TransactionIds.FirstOrDefault() : null,
                        response.Data?.RecomputedTotal ?? (response.Status ? plan.Total : null), response is { Status: true, Data.IsDuplicate: true });
                    Beat(batch);
                    await _batchItems!.SaveChangesAsync(none);
                }

                Close(batch, own, dayStopped);
                await _batches!.SaveChangesAsync(none);
            }
        }
        finally
        {
            // Không bao giờ để lô kẹt «Đang chạy»: lỗi ngoài dòng ⇒ khép theo kết quả đang có (dòng chưa chạy giữ «Chưa xử lý» để gửi lại / thử lại).
            foreach (var batch in batches.Where(x => x.Status == EBatchStatus.Running))
            {
                Close(batch, items.Where(x => x.BatchId == batch.Id).ToList(), dayStopped);
                try { await _batches!.SaveChangesAsync(none); }
                catch (Exception ex) { _logger.LogError(ex, "Lô Folio {BatchId}: không khép được trạng thái", batch.Id); }
            }
        }

        return outcomes;
    }

    /// <summary>Ghi nhịp sống của lô (giờ thật + người chạy) để <see cref="ClaimBatchesAsync"/> phân biệt lô còn chạy với lô bị bỏ dở. Chưa lưu.</summary>
    private void Beat(BatchOperation batch)
    {
        batch.UpdatedDate = AppClock.Now;
        batch.UpdatedUser = _currentUser.UserId;
        _batches!.Update(batch);
    }

    /// <summary>Đặt kết quả và mã (cắt còn 50 ký tự theo cột) cho một dòng của lô. Chưa lưu.</summary>
    private void SetItem(BatchOperationItem item, EBatchItemResult result, string? code)
    {
        item.Result = result;
        item.ResultCode = code is { Length: > 50 } ? code[..50] : code;
        _batchItems!.Update(item);
    }

    /// <summary>Khép trạng thái lô theo kết quả các dòng của CHÍNH nó: còn dòng chưa xử lý vì sai ngày ⇒ Dừng do ERR-DAY; còn dòng Lỗi / Chưa xử lý ⇒ Hoàn tất có lỗi; còn lại ⇒ Hoàn tất. Chưa lưu.</summary>
    private void Close(BatchOperation batch, List<BatchOperationItem> own, bool dayStopped)
    {
        batch.Status = dayStopped && own.Any(x => x.Result == EBatchItemResult.NotProcessed)
            ? EBatchStatus.StoppedByDayError
            : own.Any(x => x.Result == EBatchItemResult.Error) ? EBatchStatus.CompletedWithErrors
            : own.Any(x => x.Result == EBatchItemResult.NotProcessed) ? EBatchStatus.CompletedWithErrors
            : EBatchStatus.Completed;
        Beat(batch);
    }

    /// <summary>Đổi phản hồi của MỘT lệnh ghi thành kết quả dòng (R-08-06-17, R-08-02-33): thành công (kể cả phát lại ERR-DUP) ⇒ Đã xử lý; TRUNG / CAN_XAC_NHAN_LAI ⇒ Bỏ qua; ERR-DAY ⇒ Chưa xử lý; còn lại ⇒ Lỗi kèm mã (<see cref="FolioRules.RejectedRowCode"/>).</summary>
    private static (EBatchItemResult Result, string Code) Classify(APIResponse<FolioPostResultDTO> response)
    {
        if (response.Status)
            return (EBatchItemResult.Processed, response.Data?.ResultCode is { Length: > 0 } ok ? ok : CommandRequestGuard.CodeOk);
        var code = FolioRules.RejectedRowCode(response.Data?.ResultCode, response.Field);
        return code switch
        {
            FolioRules.CodeErrDay => (EBatchItemResult.NotProcessed, code),
            FolioRules.RowDuplicate or FolioRules.RowReconfirm => (EBatchItemResult.Skipped, code),
            _ => (EBatchItemResult.Error, code),
        };
    }

    /// <summary>Phát lại bảng của lô đã xong (ERR-DUP): không chạy dòng nào, khoản đã ghi đọc từ sổ. Chỉ đọc.</summary>
    private async Task<APIResponse<FolioBatchResultDTO>> ReplayBatchAsync(string root, string runId, List<BatchOperation> batches, List<BatchOperationItem> items, List<FolioBatchPlan[]> chunks, CancellationToken ct)
    {
        var recorded = await LoadRecordedRowsAsync(root, runId, batches, items, [], ct);
        return APIResponseWith<FolioBatchResultDTO>.StatusOk(BuildBatchResult(root, batches, items, chunks, [], recorded, CommandRequestGuard.CodeDuplicate, duplicate: true));
    }

    /// <summary>
    /// Dòng còn Lỗi / Chưa xử lý mà khoá con của một lượt trước ĐÃ ghi tiền (máy chủ dừng, hoặc mất trả lời của CSDL, giữa lúc ghi tiền và lúc lưu kết quả dòng) ⇒ đặt «Đã xử lý», không chạy lại:
    /// lần Thử lại mang mã lượt mới nên khoá con mới không chặn được ghi lần hai. Gọi SAU khi nhận lô. Tác dụng phụ: lưu các dòng nhận lại.
    /// </summary>
    private async Task AdoptWrittenRowsAsync(string root, string runId, List<BatchOperation> batches, List<BatchOperationItem> items)
    {
        var open = batches.SelectMany((b, k) => items.Where(x => x.BatchId == b.Id && x.Result is EBatchItemResult.Error or EBatchItemResult.NotProcessed).Select(x => (k + 1, x))).ToList();
        var written = await FindWrittenAsync(root, runId, batches, open, CancellationToken.None);
        if (written.Count == 0)
            return;
        foreach (var (_, item) in open.Where(x => written.ContainsKey((x.x.BatchId, x.x.ItemNo))))
            SetItem(item, EBatchItemResult.Processed, CommandRequestGuard.CodeOk);
        await _batchItems!.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Giao dịch mà các dòng <paramref name="rows"/> đã ghi, tìm theo kết quả đã lưu của khoá con ở lần lượt từng mã lượt của lô. Dòng chưa ghi thì vắng mặt. Chỉ đọc; không có dòng nào thì không tốn truy vấn.</summary>
    private async Task<Dictionary<(int BatchId, int ItemNo), int>> FindWrittenAsync(string root, string runId, List<BatchOperation> batches, List<(int BatchNo, BatchOperationItem Item)> rows, CancellationToken ct)
    {
        var found = new Dictionary<(int BatchId, int ItemNo), int>();
        var waiting = rows.ToList();
        foreach (var run in FolioBatchParams.Read(batches[0].ParamsJson).WithRuns(root, runId).RunIds)
        {
            if (waiting.Count == 0)
                break;
            var keys = waiting.ToDictionary(x => ChildKey(run, x.BatchNo, x.Item.ItemNo), x => (x.Item.BatchId, x.Item.ItemNo), StringComparer.OrdinalIgnoreCase);
            foreach (var (key, stored) in await _guard.ReadOkAsync<FolioPostResultDTO>(keys.Keys, ct))
            {
                if (stored.TransactionIds.Count > 0)
                    found[keys[key]] = stored.TransactionIds[0];
            }

            waiting.RemoveAll(x => found.ContainsKey((x.Item.BatchId, x.Item.ItemNo)));
        }

        return found;
    }

    /// <summary>
    /// Khoản ĐÃ GHI của các dòng «Đã xử lý» mà lượt này KHÔNG tự ghi (xong ở lượt trước, hoặc khoá con trả lại kết quả cũ): mã giao dịch lấy qua <see cref="FindWrittenAsync"/>,
    /// rồi Folio, trang, số tiền đọc từ chính giao dịch. KHÔNG lấy từ lệnh gửi lên: người dùng có thể đã đổi trang hay số tiền trước khi gửi lại (decisions #105).
    /// Dòng không tìm thấy, hoặc giao dịch sau đó đã huỷ, thì vắng mặt. Lượt ghi mới hoàn toàn không tốn truy vấn. Chỉ đọc.
    /// </summary>
    private async Task<Dictionary<(int BatchId, int ItemNo), FolioRecordedRow>> LoadRecordedRowsAsync(string root, string runId, List<BatchOperation> batches, List<BatchOperationItem> items,
        Dictionary<(int BatchId, int ItemNo), FolioBatchOutcome> outcomes, CancellationToken ct)
    {
        var replayed = new Dictionary<(int BatchId, int ItemNo), int>();
        var waiting = new List<(int BatchNo, BatchOperationItem Item)>();
        for (var k = 0; k < batches.Count; k++)
        {
            foreach (var item in items.Where(x => x.BatchId == batches[k].Id && x.Result == EBatchItemResult.Processed))
            {
                if (!outcomes.TryGetValue((item.BatchId, item.ItemNo), out var outcome))
                    waiting.Add((k + 1, item));
                else if (outcome is { Replayed: true, TransactionId: { } written })
                    replayed[(item.BatchId, item.ItemNo)] = written;
            }
        }

        var transactionIds = replayed.Concat(await FindWrittenAsync(root, runId, batches, waiting, ct)).ToDictionary(x => x.Key, x => x.Value);
        var rows = new Dictionary<int, FolioRecordedRow>();
        foreach (var part in transactionIds.Values.Distinct().Chunk(CommandRequestGuard.ReadChunk))
        {
            var ids = part.ToList();
            var found = await _transactions.SearchAsync(predicate: x => ids.Contains(x.Id) && x.Page != FolioRules.CancelledPage, select: x => new { x.Id, x.FolioReservationRoomId, x.Page, x.Total }, cancellationToken: ct);
            foreach (var x in found)
                rows[x.Id] = new FolioRecordedRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total);
        }

        return transactionIds.Where(x => rows.ContainsKey(x.Value)).ToDictionary(x => x.Key, x => rows[x.Value]);
    }

    /// <summary>
    /// Bảng kết quả của mọi lô con. Phòng, kết quả và mã lấy từ dòng ĐÃ LƯU; câu báo lấy từ lượt chạy này (<paramref name="outcomes"/>).
    /// Folio, trang, số tiền: dòng đã ghi mà lượt này không tự ghi lấy từ sổ (<paramref name="recorded"/>; không tìm thấy hoặc đã huỷ thì để trống, không đoán theo lệnh gửi lên); dòng còn lại lấy từ lượt chạy và lệnh gửi lên. Chỉ đọc.
    /// </summary>
    private static FolioBatchResultDTO BuildBatchResult(string root, List<BatchOperation> batches, List<BatchOperationItem> items, List<FolioBatchPlan[]> chunks, Dictionary<(int BatchId, int ItemNo), FolioBatchOutcome> outcomes,
        Dictionary<(int BatchId, int ItemNo), FolioRecordedRow> recorded, string code, bool duplicate)
    {
        var rows = new List<FolioBatchRowDTO>();
        for (var k = 0; k < batches.Count; k++)
        {
            foreach (var item in items.Where(x => x.BatchId == batches[k].Id).OrderBy(x => x.ItemNo))
            {
                var plan = k < chunks.Count && item.ItemNo - 1 < chunks[k].Length ? chunks[k][item.ItemNo - 1] : null;
                outcomes.TryGetValue((item.BatchId, item.ItemNo), out var outcome);
                recorded.TryGetValue((item.BatchId, item.ItemNo), out var written);
                var fromLedger = item.Result == EBatchItemResult.Processed && outcome is null or { Replayed: true };
                rows.Add(new FolioBatchRowDTO
                {
                    BatchNo = k + 1, ItemNo = item.ItemNo, InputIndex = plan?.InputIndex ?? 0, ReservationRoomId = (int)item.TargetId, ReservationId = plan?.ReservationId,
                    FolioReservationRoomId = fromLedger ? written?.FolioReservationRoomId : plan?.FolioReservationRoomId, Page = fromLedger ? written?.Page : plan?.Page, Result = (byte)item.Result, ResultCode = item.ResultCode,
                    Message = outcome?.Message, TransactionId = outcome?.TransactionId ?? written?.TransactionId, Total = fromLedger ? written?.Total : outcome?.Total ?? plan?.Total,
                });
            }
        }

        // Tổng tiền đã ghi của CẢ lô = cột Thành tiền của mọi dòng Đã xử lý (khớp CountProcessed): dòng ghi ở lượt này lấy số của lượt (đã khớp số mong đợi, lệch thì thành «Cần xác nhận lại»), dòng ghi từ trước lấy số trong sổ.
        var total = rows.Where(x => x.Result == (byte)EBatchItemResult.Processed).Sum(x => x.Total ?? 0);
        var status = batches.Any(x => x.Status == EBatchStatus.StoppedByDayError) ? EBatchStatus.StoppedByDayError
            : batches.Any(x => x.Status == EBatchStatus.Running) ? EBatchStatus.Running
            : batches.Any(x => x.Status == EBatchStatus.CompletedWithErrors) ? EBatchStatus.CompletedWithErrors
            : EBatchStatus.Completed;
        return new FolioBatchResultDTO
        {
            IsDuplicate = duplicate, ResultCode = code, BatchRequestId = root, Status = (byte)status, ExpectedDate = batches.FirstOrDefault()?.ExpectedDate, BatchCount = batches.Count, Rows = rows,
            CountProcessed = rows.Count(x => x.Result == (byte)EBatchItemResult.Processed), CountSkipped = rows.Count(x => x.Result == (byte)EBatchItemResult.Skipped),
            CountError = rows.Count(x => x.Result == (byte)EBatchItemResult.Error), CountNotProcessed = rows.Count(x => x.Result == (byte)EBatchItemResult.NotProcessed),
            Total = total,
        };
    }
}
