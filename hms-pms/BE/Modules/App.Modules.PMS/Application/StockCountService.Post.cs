using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI NHIỀU GIAO DỊCH của <see cref="StockCountService"/>: K61 Ghi phiếu + Xác nhận tồn mới (F-12-04), K63 Duyệt / K64 Từ chối (F-12-06).
/// Ghi phiếu / Duyệt: giao dịch ĐẦU PHIẾU (S TimeSystem → X StockCount → so mốc → kiểm → CF-21) → MỖI sản phẩm một giao dịch TX-13 theo <c>ProductId</c> TĂNG DẦN (S TimeSystem → X StockCount, so Trạng thái → X Product → đọc lại Kết quả → tồn S → ghi)
/// → giao dịch TÍNH TRẠNG THÁI (R-12-04-25, 32, 36; R-12-06-12, 15; A-125). Dòng kho Điều chỉnh ghi qua đường ghi sổ của #38 (<see cref="IStockMovementRepository"/>, chỉ ghi thêm — DEV CHỐT 4).
/// </summary>
public partial class StockCountService
{
    /// <summary>Một dòng cần ghi (Id dòng + sản phẩm — sắp theo sản phẩm tăng dần) + ẢNH CHỤP số đếm / tồn lúc bắt đầu đếm / đơn giá ở giao dịch đầu phiếu (A-139 (2)).</summary>
    private sealed record PostTarget(int LineId, int ProductId, decimal? CountedQuantity, decimal ExpectedStock, decimal UnitPrice);

    /// <summary>Kết cục giao dịch đầu phiếu / tính trạng thái: phản hồi cuối, phiếu lệch mốc (ERR-STATE) hoặc danh sách dòng cần ghi.</summary>
    private sealed record HeadOutcome(APIResponse<StockCountSaveResultDTO>? Response, StockCount? Conflict, List<PostTarget>? Targets);

    /// <summary>Kết cục giao dịch của một dòng: kết quả dòng (null = dòng không còn / đã xong bởi lệnh khác), lệnh dừng (ERR-DAY / NOT_FOUND…), hoặc phiếu đổi trạng thái (ERR-STATE).</summary>
    private sealed record LineOutcome(StockCountLineResultDTO? Line, APIResponse<StockCountSaveResultDTO>? Stop, StockCount? Conflict);

    /// <summary>Tham số chung của một lần chạy ghi từng dòng.</summary>
    private sealed record PostRun(string RequestId, int CountId, EStockCountStatus ExpectedStatus, DateTime ExpectedDate, TimeSpan Timeout, IReadOnlyDictionary<int, decimal>? Overrides, string Action, string? ApproveNote);

    /// <summary>Thực thể đang ghi của một dòng — để dọn DbContext khi giao dịch của dòng hỏng (R-12-04-31).</summary>
    private sealed class LineWork
    {
        public StockCount? Count { get; set; }

        public StockCountLine? Line { get; set; }

        public StockMovement? Movement { get; set; }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K61 (R-12-04-20…33, 37, 38): lệnh KHÔNG mang tồn (Lines rỗng). [Side-effect] Chờ duyệt (không ghi kho) hoặc dòng Điều chỉnh từng sản phẩm + trạng thái + nhật ký PostStockCount + CommandRequest.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> Post(PostStockCountCommand model, CancellationToken ct = default) => PostCoreAsync(model, confirm: false, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-12-04-34: ExpectedStock + UnitPrice của dòng nêu trong lệnh lưu ở giao dịch đầu phiếu TRƯỚC khi xét CF-21; bị chặn ⇒ không lưu. [Side-effect] như Ghi phiếu.</remarks>
    public Task<APIResponse<StockCountSaveResultDTO>> ConfirmPost(PostStockCountCommand model, CancellationToken ct = default) => PostCoreAsync(model, confirm: true, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] K63 (R-12-06-3, 4, 7, 8, 11…16, 19…23): người thứ hai, CountDate ≥ ngày; ExpectedStock của lệnh KHÔNG lưu; CreatedUser của dòng kho = người duyệt. [Side-effect] dòng Điều chỉnh + Đã ghi / giữ Chờ duyệt + nhật ký ApproveStockCount.</remarks>
    public async Task<APIResponse<StockCountSaveResultDTO>> Approve(ApproveStockCountCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var early = await EarlyChecksAsync(requestId, model, ct);
            if (early is not null)
                return early;
            var note = StockCountRules.Clean(model.Note);
            if (note is null)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgApproveNoteRequired, nameof(model.Note));
            if (note.Length > StockCountRules.ResolveNoteMaxLength)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgResolveNoteTooLong, nameof(model.Note));
            var shapeError = CheckExpectedItems(model.Lines);
            if (shapeError is not null)
                return shapeError;

            StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate);
            var id = model.Id!.Value;
            var expectedStatus = model.ExpectedStatus!.Value;
            var timeout = await LockTimeoutAsync(ct);
            var overrides = model.Lines.ToDictionary(x => x.LineId, x => x.ExpectedStock);
            var run = new PostRun(requestId, id, EStockCountStatus.PendingApproval, expectedDate, timeout, overrides, "ApproveStockCount", note);

            var head = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var gate = await LockHeadAsync(id, expectedStatus, model.ExpectedUpdatedDate, expectedDate, timeout, ct);
                if (gate.Response is not null || gate.Conflict is not null)
                    return gate;
                var count = (await _counts.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct))!;
                if (count.Status != EStockCountStatus.PendingApproval)
                    return new HeadOutcome(Fail(StockCountRules.CodeNotSupported, StockCountRules.MsgNotSupported, id: id), null, null);
                var blocked = SecondPersonError(count);
                if (blocked is not null)
                    return new HeadOutcome(blocked, null, null);
                if (count.CountDate.Date < expectedDate)
                    return new HeadOutcome(Fail(StockCountRules.CodeApproveAfterDay, StockCountRules.ApproveAfterDayMessage(count.CountDate), id: id), null, null);

                var lines = await _lines.GetAllAsync(x => x.StockCountId == id, ct);
                if (overrides.Keys.Any(lineId => lines.All(x => x.Id != lineId)))
                    return new HeadOutcome(Fail(StockTransferRules.CodeErrInput, StockCountRules.MsgLineNotInCount, nameof(model.Lines), id), null, null);
                var pending = lines.Where(x => StockCountRules.NeedsPosting(x.Result)).ToList();
                if (pending.Count == 0)
                    return await CompleteAsync(run, count, lines, [], ct);   // mạng đứt trước bước tính trạng thái (R-12-06-15)
                return new HeadOutcome(null, null, Targets(pending));
            }, IsolationLevel.ReadCommitted, ct);

            return await ContinueAsync(run, head, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Duyệt phiếu kiểm kê: chờ khoá quá hạn");
            return Fail(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K64 (R-12-06-3, 4, 17…21): một giao dịch; phiếu qua ngày vẫn Từ chối được; KHÔNG ghi StockMovement, dòng đã ghi (Duyệt dở dang) giữ nguyên. [Side-effect] Rejected + Resolved* + nhật ký RejectStockCount + CommandRequest.</remarks>
    public async Task<APIResponse<StockCountSaveResultDTO>> Reject(RejectStockCountCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var early = await EarlyChecksAsync(requestId, model, ct, model.ExpectedDate);
            if (early is not null)
                return early;
            var note = StockCountRules.Clean(model.Note);
            if (note is null)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgRejectNoteRequired, nameof(model.Note));
            if (note.Length > StockCountRules.ResolveNoteMaxLength)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgResolveNoteTooLong, nameof(model.Note));

            StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate);
            var id = model.Id!.Value;
            var expectedStatus = model.ExpectedStatus!.Value;
            var timeout = await LockTimeoutAsync(ct);
            var head = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var gate = await LockHeadAsync(id, expectedStatus, model.ExpectedUpdatedDate, expectedDate, timeout, ct);
                if (gate.Response is not null || gate.Conflict is not null)
                    return gate;
                var count = (await _counts.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct))!;
                if (count.Status != EStockCountStatus.PendingApproval)
                    return new HeadOutcome(Fail(StockCountRules.CodeNotSupported, StockCountRules.MsgNotSupported, id: id), null, null);
                var blocked = SecondPersonError(count);
                if (blocked is not null)
                    return new HeadOutcome(blocked, null, null);

                count.Status = EStockCountStatus.Rejected;
                count.ResolvedUser = _currentUser.UserId;
                count.ResolvedDate = AppClock.Now;
                count.ResolveNote = note;
                Stamp(count);
                await _counts.SaveChangesAsync(ct);
                await _logService.AddLogAsync(count.Id, $"RejectStockCount: phiếu kiểm kê {count.Id} — Trạng thái: {EStockCountStatus.PendingApproval.ToDisplayName()} → {EStockCountStatus.Rejected.ToDisplayName()}; lý do từ chối {ChangeLogText.Quote(note, 300)}; không ghi dòng kho nào");
                var result = Saved(count);
                result.SystemDate = expectedDate;
                await _guard.StoreOkAsync(requestId, Slim(result), ct);
                return new HeadOutcome(APIResponseWith<StockCountSaveResultDTO>.StatusOk(result), null, null);
            }, IsolationLevel.ReadCommitted, ct);

            return head.Conflict is { } conflict ? await StateChangedAsync(requestId, conflict.Id, conflict.Status, ct) : head.Response!;
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Từ chối phiếu kiểm kê: chờ khoá quá hạn");
            return Fail(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    private async Task<APIResponse<StockCountSaveResultDTO>> PostCoreAsync(PostStockCountCommand model, bool confirm, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var early = await EarlyChecksAsync(requestId, model, ct);
            if (early is not null)
                return early;
            var items = model.Lines ?? [];
            if (!confirm && items.Count > 0)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgPostNoExpected, nameof(model.Lines));
            if (confirm && items.Count == 0)
                return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgConfirmNeedsLines, nameof(model.Lines));
            var shapeError = CheckExpectedItems(items);
            if (shapeError is not null)
                return shapeError;

            StockTransferRules.TryParseBusinessDate(model.ExpectedDate, out var expectedDate);
            var id = model.Id!.Value;
            var expectedStatus = model.ExpectedStatus!.Value;
            var timeout = await LockTimeoutAsync(ct);
            var run = new PostRun(requestId, id, EStockCountStatus.Draft, expectedDate, timeout, null, "PostStockCount", null);
            var head = await _transaction.ExecuteInTransactionAsync(
                () => PostHeadAsync(run, expectedStatus, model.ExpectedUpdatedDate, items, ct),
                IsolationLevel.ReadCommitted, ct);
            return await ContinueAsync(run, head, ct);
        }
        catch (StockTransferLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Ghi phiếu kiểm kê: chờ khoá quá hạn");
            return Fail(StockTransferRules.CodeErrBusy, StockTransferRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await ConflictAsync(requestId, ex, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockCountSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: giao dịch ĐẦU PHIẾU của Ghi phiếu (R-12-04-20…24, 34): khoá + so mốc → Nháp → có dòng → [Xác nhận tồn mới: đặt ExpectedStock / UnitPrice] → số đếm hợp lệ → CF-21 từng dòng ⇒ Chờ duyệt (kết thúc) hoặc trả danh sách dòng cần ghi.
    /// Bị chặn ⇒ nạp lại các dòng đã đổi trong bộ nhớ (không lưu). Trả về: kết cục. Tác dụng phụ: có thể lưu Chờ duyệt / ExpectedStock + nhật ký + CommandRequest (khi kết thúc ở đây).
    /// </summary>
    private async Task<HeadOutcome> PostHeadAsync(PostRun run, EStockCountStatus expectedStatus, DateTime? expectedUpdatedDate, List<StockCountExpectedStockItem> items, CancellationToken ct)
    {
        var gate = await LockHeadAsync(run.CountId, expectedStatus, expectedUpdatedDate, run.ExpectedDate, run.Timeout, ct);
        if (gate.Response is not null || gate.Conflict is not null)
            return gate;
        var count = (await _counts.GetByIdAsync(run.CountId, asNoTracking: false, cancellationToken: ct))!;
        if (count.Status != EStockCountStatus.Draft)
            return new HeadOutcome(Fail(StockCountRules.CodeNotSupported, StockCountRules.MsgNotSupported, id: count.Id), null, null);

        var lines = await _lines.SearchAsync(false, x => x.StockCountId == count.Id, cancellationToken: ct);
        if (lines.Count == 0)
            return new HeadOutcome(Fail(StockCountRules.CodeEmpty, StockCountRules.MsgEmpty, id: count.Id), null, null);
        var byId = lines.ToDictionary(x => x.Id);
        if (items.Any(x => !byId.ContainsKey(x.LineId)))
            return new HeadOutcome(Fail(StockTransferRules.CodeErrInput, StockCountRules.MsgLineNotInCount, "Lines", count.Id), null, null);
        // A-139 (1): CHỈ dòng Tồn đã đổi và tồn trong lệnh = tồn lúc ghi ĐÃ HIỆN — dòng khác (kể cả dòng chưa ghi) ⇒ ERR-INPUT, không lộ / không đổi gì.
        if (items.Any(x => byId[x.LineId].Result != EStockCountLineResult.StockChanged || byId[x.LineId].StockAtPosting != x.ExpectedStock))
            return new HeadOutcome(Fail(StockTransferRules.CodeErrInput, StockCountRules.MsgConfirmInvalid, "Lines", count.Id), null, null);

        // R-12-04-34: Xác nhận tồn mới — đặt ExpectedStock (+ chép lại UnitPrice) của dòng cần ghi nêu trong lệnh, TRƯỚC khi xét CF-21; dòng đã xong bị bỏ qua.
        var changed = new List<(StockCountLine Line, decimal Old)>();
        if (items.Count > 0)
        {
            var productIds = items.Select(x => byId[x.LineId].ProductId).Distinct().ToList();
            var prices = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Price);
            foreach (var item in items)
            {
                var line = byId[item.LineId];
                changed.Add((line, line.ExpectedStock));
                line.ExpectedStock = item.ExpectedStock;
                if (prices.TryGetValue(line.ProductId, out var price))
                    line.UnitPrice = price;
            }
        }

        var pending = lines.Where(x => StockCountRules.NeedsPosting(x.Result)).ToList();
        if (pending.Count == 0)
            return await CompleteAsync(run, count, lines, [], ct);   // R-12-04-21: chỉ tính trạng thái

        var errors = pending
            .Select(x => x.CountedQuantity is null ? (x, StockCountRules.MsgCountRequired) : StockCountRules.CheckCount(x.CountedQuantity) is { } e ? (x, e) : (x, (string?)null))
            .Where(x => x.Item2 is not null)
            .Select(x => new StockCountLineResultDTO { LineId = x.x.Id, ProductId = x.x.ProductId, Result = x.x.Result, Message = x.Item2 })
            .ToList();
        if (errors.Count > 0)
        {
            await RevertAsync(changed.Select(x => x.Line), ct);
            var rejected = Fail(StockCountRules.CodeCountInvalid, errors[0].Message!, "Lines", count.Id);
            rejected.Data.Lines = errors;
            return new HeadOutcome(rejected, null, null);
        }

        var threshold = await ThresholdAsync(ct);
        var over = pending.Count(x => StockCountRules.OverThreshold(x.CountedQuantity!.Value - x.ExpectedStock, x.UnitPrice, threshold));
        if (over > 0)
        {
            // R-12-04-24: phiếu qua ngày có dòng vượt ngưỡng ⇒ KHÔNG gửi duyệt, giữ Nháp, không đổi UpdatedDate (DEV CHỐT 3).
            if (count.CountDate.Date < run.ExpectedDate)
            {
                await RevertAsync(changed.Select(x => x.Line), ct);
                return new HeadOutcome(Fail(StockCountRules.CodeSubmitAfterDay, StockCountRules.SubmitAfterDayMessage(count.CountDate), id: count.Id), null, null);
            }

            // R-12-04-23: CẢ phiếu sang Chờ duyệt, KHÔNG ghi StockMovement nào.
            count.Status = EStockCountStatus.PendingApproval;
            count.SubmittedUser = _currentUser.UserId;
            count.SubmittedDate = AppClock.Now;
            count.ThresholdAtSubmit = threshold;
            foreach (var (line, _) in changed)
                Stamp(line);
            Stamp(count);
            await _counts.SaveChangesAsync(ct);
            await LogConfirmedAsync(count.Id, changed, ct);
            await _logService.AddLogAsync(count.Id, $"PostStockCount: phiếu kiểm kê {count.Id} — Trạng thái: {EStockCountStatus.Draft.ToDisplayName()} → {EStockCountStatus.PendingApproval.ToDisplayName()}; {over} dòng lệch vượt ngưỡng duyệt CF-21 = {StockTransferRules.FormatQuantity(threshold!.Value)} đồng (so từng dòng); không ghi dòng kho nào; lý do kiểm kê {ChangeLogText.Quote(count.Reason, 200)}");
            var result = Saved(count);
            result.MovedToPending = true;
            result.SystemDate = run.ExpectedDate;
            await _guard.StoreOkAsync(run.RequestId, Slim(result), ct);
            return new HeadOutcome(APIResponseWith<StockCountSaveResultDTO>.StatusOk(result), null, null);
        }

        if (changed.Count > 0)
        {
            foreach (var (line, _) in changed)
                Stamp(line);
            Stamp(count);
            await _lines.SaveChangesAsync(ct);
            await LogConfirmedAsync(count.Id, changed, ct);
        }

        return new HeadOutcome(null, null, Targets(pending));
    }

    /// <summary>
    /// Hàm làm gì: phần CHUNG của giao dịch đầu phiếu (R-12-04-35, 37; R-12-06-20, 21): khoá S TimeSystem (chưa có ⇒ NO_SYSTEM_DATE; khác ExpectedDate ⇒ ERR-DAY) → khoá X StockCount (không có ⇒ NOT_FOUND) → nạp lại → so mốc (lệch ⇒ phiếu cho ERR-STATE).
    /// Trả về: <see cref="HeadOutcome"/> rỗng khi qua (phiếu đã được theo dõi trong DbContext). Tác dụng phụ: giữ hai khoá tới hết giao dịch.
    /// </summary>
    private async Task<HeadOutcome> LockHeadAsync(int id, EStockCountStatus expectedStatus, DateTime? expectedUpdatedDate, DateTime expectedDate, TimeSpan timeout, CancellationToken ct)
    {
        var day = (await _rowLock.LockSystemDateAsync(timeout, ct))?.Date;
        if (day is null)
            return new HeadOutcome(Fail(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate, id: id), null, null);
        if (day.Value != expectedDate)
            return new HeadOutcome(DayChanged(expectedDate, day.Value), null, null);
        if (!await _countLock.LockStockCountAsync(id, timeout, ct))
            return new HeadOutcome(NotFound(id), null, null);
        var count = await LoadTrackedCountAsync(id, ct);
        if (count is null)
            return new HeadOutcome(NotFound(id), null, null);
        return Matches(count, expectedStatus, expectedUpdatedDate) ? new HeadOutcome(null, null, null) : new HeadOutcome(null, count, null);
    }

    /// <summary>Sau giao dịch đầu phiếu: kết thúc (phản hồi / ERR-STATE) hoặc ghi từng dòng rồi tính trạng thái.</summary>
    private async Task<APIResponse<StockCountSaveResultDTO>> ContinueAsync(PostRun run, HeadOutcome head, CancellationToken ct)
    {
        if (head.Conflict is { } conflict)
            return await StateChangedAsync(run.RequestId, conflict.Id, conflict.Status, ct);
        if (head.Response is { } response)
            return response;

        var outcomes = new List<StockCountLineResultDTO>();
        foreach (var target in head.Targets!)
        {
            ct.ThrowIfCancellationRequested();
            var work = new LineWork();
            LineOutcome outcome;
            try
            {
                outcome = await _transaction.ExecuteInTransactionAsync(() => PostLineAsync(run, target, work, ct), IsolationLevel.ReadCommitted, ct);
            }
            catch (Exception ex) when (ex is not (StockTransferLockTimeoutException or OperationCanceledException or HotelAccessDeniedException or HotelReferenceNotFoundException or HotelContextRequiredException))
            {
                // R-12-04-31: lỗi ghi một dòng ⇒ hoàn giao dịch của dòng đó (đã hoàn), dòng giữ Kết quả cũ, ResultMessage nêu lỗi; các dòng khác vẫn chạy.
                _logger.LogWarning(ex, "Ghi dòng phiếu kiểm kê {CountId} / dòng {LineId} lỗi", run.CountId, target.LineId);
                await DiscardAsync(work, ct);
                outcome = new LineOutcome(await MarkLineFailedAsync(run, target, ct), null, null);
            }

            if (outcome.Conflict is { } changed)
                return await StateChangedAsync(run.RequestId, changed.Id, changed.Status, ct);
            if (outcome.Stop is { } stop)
                return stop;
            if (outcome.Line is { } line)
                outcomes.Add(line);
        }

        var finish = await _transaction.ExecuteInTransactionAsync(async () =>
        {
            await _rowLock.LockSystemDateAsync(run.Timeout, ct);   // thứ tự khoá; giao dịch tính trạng thái chỉ so Trạng thái (R-12-04-35)
            if (!await _countLock.LockStockCountAsync(run.CountId, run.Timeout, ct))
                return new HeadOutcome(NotFound(run.CountId), null, null);
            var count = await LoadTrackedCountAsync(run.CountId, ct);
            if (count is null)
                return new HeadOutcome(NotFound(run.CountId), null, null);
            if (count.Status != run.ExpectedStatus)
                return new HeadOutcome(null, count, null);   // R-12-06-19: Từ chối đã commit ⇒ KHÔNG chuyển về Đã ghi
            var lines = await _lines.GetAllAsync(x => x.StockCountId == count.Id, ct);
            return await CompleteAsync(run, count, lines, outcomes, ct);
        }, IsolationLevel.ReadCommitted, ct);

        return finish.Conflict is { } c ? await StateChangedAsync(run.RequestId, c.Id, c.Status, ct) : finish.Response!;
    }

    /// <summary>
    /// Hàm làm gì: giao dịch TX-13 của MỘT sản phẩm (R-12-04-25…31; R-12-06-12…14). Tham số: lần chạy, dòng, sổ thực thể đang ghi, token.
    /// Trả về: kết quả dòng / lệnh dừng / phiếu đổi trạng thái. Tác dụng phụ: có thể INSERT MỘT dòng Điều chỉnh + UPDATE dòng + mốc phiếu + nhật ký.
    /// </summary>
    private async Task<LineOutcome> PostLineAsync(PostRun run, PostTarget target, LineWork work, CancellationToken ct)
    {
        var day = (await _rowLock.LockSystemDateAsync(run.Timeout, ct))?.Date;
        if (day is null)
            return new LineOutcome(null, Fail(StockTransferRules.CodeNoSystemDate, StockTransferRules.MsgNoSystemDate, id: run.CountId), null);
        if (day.Value != run.ExpectedDate)
            return new LineOutcome(null, DayChanged(run.ExpectedDate, day.Value), null);
        if (!await _countLock.LockStockCountAsync(run.CountId, run.Timeout, ct))
            return new LineOutcome(null, NotFound(run.CountId), null);
        var count = await LoadTrackedCountAsync(run.CountId, ct);
        if (count is null)
            return new LineOutcome(null, NotFound(run.CountId), null);
        if (count.Status != run.ExpectedStatus)
            return new LineOutcome(null, null, count);
        work.Count = count;

        var productLocked = await _rowLock.LockProductAsync(target.ProductId, run.Timeout, ct);
        var line = await LoadTrackedLineAsync(target.LineId, ct);
        if (line is null || line.StockCountId != count.Id || StockCountRules.IsDone(line.Result))
            return new LineOutcome(null, null, null);   // dòng đã bỏ / đã xong do lệnh khác ⇒ bỏ qua, không tính lại
        // A-139 (2): số đếm / tồn lúc bắt đầu đếm / đơn giá khác ẢNH CHỤP của giao dịch đầu phiếu (lệnh song song Lưu nháp / Lấy lại tồn chen vào) ⇒ KHÔNG ghi dòng này,
        // giữ nguyên trạng thái, báo «cần xem lại» — CF-21 đã xét trên ảnh chụp nên không được ghi giá trị mới chưa qua CF-21.
        if (line.CountedQuantity != target.CountedQuantity || line.ExpectedStock != target.ExpectedStock || line.UnitPrice != target.UnitPrice)
            return new LineOutcome(new StockCountLineResultDTO { LineId = line.Id, ProductId = line.ProductId, Result = line.Result, NeedsReview = true, Message = StockCountRules.MsgLineChangedDuringPost }, null, null);
        work.Line = line;

        var before = line.Result;
        var product = productLocked ? await _products.FirstOrDefaultAsync(x => x.Id == line.ProductId, cancellationToken: ct) : null;
        decimal? stock = null;
        if (product is null)
        {
            line.ResultMessage = ResponseMessages.NotFound;
        }
        else if (!product.UseWarehouse)
        {
            // R-12-04-30 / R-12-06-14: không còn theo dõi kho ⇒ Bỏ qua, không xử lý lại.
            line.Result = EStockCountLineResult.Skipped;
            line.StockAtPosting = null;
            line.Difference = null;
            line.ResultMessage = StockCountRules.MsgSkipped;
        }
        else
        {
            var s = (await _movements.GetStockByWarehouseAsync(product.Id, [count.WarehouseId], day.Value, ct)).GetValueOrDefault(count.WarehouseId);
            stock = s;
            var expected = run.Overrides is not null && run.Overrides.TryGetValue(line.Id, out var shown) ? shown : line.ExpectedStock;
            if (s != expected)
            {
                // R-12-04-26 / R-12-06-13: tồn đổi kể từ lúc đếm / lúc xem ⇒ KHÔNG ghi.
                line.Result = EStockCountLineResult.StockChanged;
                line.StockAtPosting = s;
                line.Difference = null;
                line.ResultMessage = StockCountRules.StockChangedMessage(product.Name, expected, s);
            }
            else if (line.CountedQuantity is not { } counted)
            {
                line.Result = EStockCountLineResult.NotPosted;
                line.StockAtPosting = null;   // A-139 (3): dòng còn Chưa ghi không lưu tồn (đếm mù)
                line.ResultMessage = StockCountRules.MsgCountRequired;
            }
            else
            {
                var difference = counted - s;
                if (difference == 0)
                {
                    line.Result = EStockCountLineResult.Matched;
                    line.StockAtPosting = s;
                    line.Difference = 0;
                    line.ResultMessage = null;
                }
                else if (Math.Abs(difference) > StockCountRules.MaxQuantity)
                {
                    // R-12-04-29: lệch vượt giới hạn một dòng kho ⇒ giữ Chưa ghi.
                    line.Result = EStockCountLineResult.NotPosted;
                    line.StockAtPosting = null;   // A-139 (3)
                    line.Difference = null;
                    line.ResultMessage = StockCountRules.MsgQuantityLimit;
                }
                else
                {
                    // R-12-04-27 / R-12-06-12: đúng MỘT dòng Điều chỉnh, kho của phiếu, NGÀY HỆ THỐNG lúc ghi, CreatedUser = người bấm (người duyệt khi Duyệt).
                    var movement = new StockMovement
                    {
                        ProductId = product.Id, WarehouseId = count.WarehouseId, Type = EStockMovementType.Adjustment, Quantity = difference, Date = day.Value,
                        ReferenceTransactionItemId = null, TransferId = null, Note = StockCountRules.MovementNote(count.Id, line.Note, count.Reason),
                        CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
                    };
                    work.Movement = movement;
                    await _movements.AddAsync(movement, ct);
                    await _movements.SaveChangesAsync(ct);
                    line.Result = EStockCountLineResult.Posted;
                    line.StockAtPosting = s;
                    line.Difference = difference;
                    line.StockMovementId = movement.Id;
                    line.ResultMessage = null;
                }
            }
        }

        Stamp(line);
        Stamp(count);
        await _lines.SaveChangesAsync(ct);
        await _logService.AddLogAsync(count.Id, LineLogText(run.Action, count.Id, product, before, line, stock));
        return new LineOutcome(LineResult(line, product?.Name), null, null);
    }

    /// <summary>
    /// Hàm làm gì: bước TÍNH TRẠNG THÁI (R-12-04-32; R-12-06-15) trên phiếu ĐÃ KHOÁ: có ≥ 1 dòng và mọi dòng xong ⇒ Đã ghi (Duyệt: + Resolved*); còn dòng ⇒ giữ (ghi dở dang). Nhật ký hành động quy trình + CommandRequest OK.
    /// </summary>
    private async Task<HeadOutcome> CompleteAsync(PostRun run, StockCount count, List<StockCountLine> lines, List<StockCountLineResultDTO> outcomes, CancellationToken ct)
    {
        var before = count.Status;
        if (StockCountRules.AllDone(lines.Select(x => x.Result).ToList()))
        {
            count.Status = EStockCountStatus.Posted;
            if (run.ApproveNote is not null)
            {
                count.ResolvedUser = _currentUser.UserId;
                count.ResolvedDate = AppClock.Now;
                count.ResolveNote = run.ApproveNote;
            }

            Stamp(count);
            await _counts.SaveChangesAsync(ct);
        }

        var result = Saved(count);
        result.SystemDate = run.ExpectedDate;
        result.Lines = outcomes;
        result.PostedCount = outcomes.Count(x => x.Result == EStockCountLineResult.Posted);
        result.MatchedCount = outcomes.Count(x => x.Result == EStockCountLineResult.Matched);
        result.StockChangedCount = outcomes.Count(x => x.Result == EStockCountLineResult.StockChanged);
        result.SkippedCount = outcomes.Count(x => x.Result == EStockCountLineResult.Skipped);
        result.NotPostedCount = outcomes.Count(x => x.Result == EStockCountLineResult.NotPosted && !x.NeedsReview);
        result.NeedsReviewCount = outcomes.Count(x => x.NeedsReview);
        var state = count.Status == before
            ? $"phiếu giữ {before.ToDisplayName()} (ghi dở dang — còn {lines.Count(x => StockCountRules.NeedsPosting(x.Result))} dòng cần ghi)"
            : $"Trạng thái: {before.ToDisplayName()} → {count.Status.ToDisplayName()}";
        var note = run.ApproveNote is null ? string.Empty : $"; ghi chú duyệt {ChangeLogText.Quote(run.ApproveNote, 300)}";
        await _logService.AddLogAsync(count.Id, $"{run.Action}: phiếu kiểm kê {count.Id} — {state}; lần chạy: Đã ghi {result.PostedCount} · Khớp {result.MatchedCount} · Tồn đã đổi {result.StockChangedCount} · Bỏ qua {result.SkippedCount} · Chưa ghi {result.NotPostedCount} · Cần xem lại {result.NeedsReviewCount}{note}");
        await _guard.StoreOkAsync(run.RequestId, Slim(result), ct);
        return new HeadOutcome(APIResponseWith<StockCountSaveResultDTO>.StatusOk(result), null, null);
    }

    /// <summary>Kiểm chung TRƯỚC khoá (R-12-04-37, 38): hình dạng + tra RequestId → ExpectedDate (ERR-INPUT, không lưu) → Id / ExpectedStatus.</summary>
    private async Task<APIResponse<StockCountSaveResultDTO>?> EarlyChecksAsync(string requestId, StockCountStateCommand model, CancellationToken ct, string? expectedDateText = null)
    {
        var shape = CommandRequestGuard.ValidateRequestId<StockCountSaveResultDTO>(requestId);
        if (shape is not null)
            return shape;
        var replay = await _guard.ReplayAsync<StockCountSaveResultDTO>(requestId, StockCountRules.MsgStateFallback, result => RebuildAsync(result, ct), ct);
        if (replay is not null)
            return replay;
        var dateText = expectedDateText ?? (model as PostStockCountCommand)?.ExpectedDate;
        if (!StockTransferRules.TryParseBusinessDate(dateText, out _))
            return Fail(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput);
        if (model.Id is not > 0)
            return NotFound();
        if (model.ExpectedStatus is null)
            return Fail(StockTransferRules.CodeErrInput, StockTransferRules.MsgErrInput, nameof(model.ExpectedStatus));
        return null;
    }

    /// <summary>Danh sách tồn đã hiện: ≤ 1000 dòng, không trùng LineId (lessons #29).</summary>
    private static APIResponse<StockCountSaveResultDTO>? CheckExpectedItems(List<StockCountExpectedStockItem>? items)
    {
        var list = items ?? [];
        if (list.Count > StockCountRules.MaxExpectedLines)
            return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgTooManyLines, "Lines");
        if (list.Select(x => x.LineId).Distinct().Count() != list.Count)
            return Fail(StockCountRules.CodeInvalid, StockCountRules.MsgLineRepeated, "Lines");
        return list.Any(x => StockCountRules.CheckExpectedStock(x.ExpectedStock) is not null) ? Fail(StockTransferRules.CodeErrInput, StockCountRules.MsgExpectedStockInvalid, "Lines") : null;
    }

    /// <summary>R-12-06-4: người duyệt / từ chối khác người lập (ưu tiên câu người lập) và khác người gửi.</summary>
    private APIResponse<StockCountSaveResultDTO>? SecondPersonError(StockCount count)
    {
        var me = _currentUser.UserId;
        if (me == count.CreatedUser)
            return Fail(StockCountRules.CodeApproverIsCreator, StockCountRules.MsgApproverIsCreator, id: count.Id);
        return me == count.SubmittedUser ? Fail(StockCountRules.CodeApproverIsSubmitter, StockCountRules.MsgApproverIsSubmitter, id: count.Id) : null;
    }

    /// <summary>Dòng cần ghi sắp theo <c>ProductId</c> TĂNG DẦN (A-125) rồi Id.</summary>
    private static List<PostTarget> Targets(IEnumerable<StockCountLine> pending)
        => pending.OrderBy(x => x.ProductId).ThenBy(x => x.Id).Select(x => new PostTarget(x.Id, x.ProductId, x.CountedQuantity, x.ExpectedStock, x.UnitPrice)).ToList();

    /// <summary>Bỏ mọi đổi trong bộ nhớ của các dòng (nạp lại từ CSDL) — lệnh bị chặn không được lưu gì.</summary>
    private async Task RevertAsync(IEnumerable<StockCountLine> lines, CancellationToken ct)
    {
        foreach (var line in lines)
            await _lines.ReloadEntityAsync(line, ct);
    }

    /// <summary>Dọn DbContext sau giao dịch dòng bị hoàn: nạp lại phiếu / dòng; dòng kho chưa có ở CSDL ⇒ bị tách (Reload không thấy hàng).</summary>
    private async Task DiscardAsync(LineWork work, CancellationToken ct)
    {
        foreach (var entity in new object?[] { work.Movement, work.Line, work.Count })
        {
            if (entity is null)
                continue;
            try
            {
                if (entity is StockMovement movement)
                    await _movements.ReloadEntityAsync(movement, ct);
                else if (entity is StockCountLine line)
                    await _lines.ReloadEntityAsync(line, ct);
                else
                    await _counts.ReloadEntityAsync(entity, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Không dọn được thực thể sau lỗi ghi dòng phiếu kiểm kê");
            }
        }
    }

    /// <summary>Ghi <c>ResultMessage</c> «lỗi ghi dòng» trong giao dịch riêng (cùng thứ tự khoá) — cố gắng tối đa; hỏng nữa thì chỉ báo ở kết quả.</summary>
    private async Task<StockCountLineResultDTO> MarkLineFailedAsync(PostRun run, PostTarget target, CancellationToken ct)
    {
        var outcome = new StockCountLineResultDTO { LineId = target.LineId, ProductId = target.ProductId, Result = EStockCountLineResult.NotPosted, Message = StockCountRules.MsgLineWriteFailed };
        try
        {
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _rowLock.LockSystemDateAsync(run.Timeout, ct);
                if (!await _countLock.LockStockCountAsync(run.CountId, run.Timeout, ct))
                    return;
                var line = await LoadTrackedLineAsync(target.LineId, ct);
                if (line is null)
                    return;
                outcome.Result = line.Result;
                line.ResultMessage = StockCountRules.MsgLineWriteFailed;
                Stamp(line);
                await _lines.SaveChangesAsync(ct);
            }, IsolationLevel.ReadCommitted, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được thông điệp lỗi của dòng phiếu kiểm kê {LineId}", target.LineId);
        }

        return outcome;
    }

    /// <summary>Nhật ký Xác nhận tồn mới: một dòng mỗi dòng đổi «Tồn lúc bắt đầu đếm: cũ → mới».</summary>
    private async Task LogConfirmedAsync(int countId, List<(StockCountLine Line, decimal Old)> changed, CancellationToken ct)
    {
        if (changed.Count == 0)
            return;
        var names = await ProductNamesAsync(changed.Select(x => x.Line.ProductId), ct);
        await _logService.AddLogsAsync(changed.Select(x => LineLog(countId, names, x.Line,
            $"Xác nhận tồn mới — Tồn lúc bắt đầu đếm: {StockTransferRules.FormatQuantity(x.Old)} → {StockTransferRules.FormatQuantity(x.Line.ExpectedStock)}")).ToList());
    }

    /// <summary>Nhật ký của một dòng sau ghi (R-12-04-41): tồn trước, số đếm, lệch, tồn sau, mã dòng kho, Kết quả cũ → mới.</summary>
    private static string LineLogText(string action, int countId, Product? product, EStockCountLineResult before, StockCountLine line, decimal? stock)
    {
        var name = product is null ? $"#{line.ProductId}" : $"{ChangeLogText.Quote(product.Name)} ({product.Code})";
        var facts = line.Result == EStockCountLineResult.Posted
            ? $"; tồn trước {Qty(stock)}, số đếm {Qty(line.CountedQuantity)}, lệch {Qty(line.Difference)}, tồn sau {Qty(line.CountedQuantity)}, dòng kho {line.StockMovementId}"
            : stock is null ? string.Empty : $"; tồn lúc ghi {Qty(stock)}, số đếm {Qty(line.CountedQuantity)}";
        var message = line.ResultMessage is null ? string.Empty : $" — {line.ResultMessage}";
        return $"{action}: phiếu kiểm kê {countId}, sản phẩm {name}: Kết quả: {before.ToDisplayName()} → {line.Result.ToDisplayName()}{facts}{message}";
    }

    /// <summary>Kết quả một dòng cho bảng kết quả.</summary>
    private static StockCountLineResultDTO LineResult(StockCountLine line, string? productName) => new()
    {
        LineId = line.Id, ProductId = line.ProductId, ProductName = productName, Result = line.Result, StockAtPosting = line.StockAtPosting, Difference = line.Difference,
        StockMovementId = line.StockMovementId, Message = line.ResultMessage,
    };
}
