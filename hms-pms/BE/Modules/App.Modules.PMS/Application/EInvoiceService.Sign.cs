using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceService
{
    /// <inheritdoc />
    /// <remarks>[Rule] K39 — R-09-02-3…8, 27…29, 36, 37; R-09-03-12 (thay thế: chuyển khoá bill từ gốc). [Side-effect] TX-15: khoá bill, chụp cấu hình / người bán, Signed, nhật ký SignInvoice.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> Sign(EInvoiceSignCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => null, (requestId, timeout) => SignBodyAsync(requestId, command.Id!.Value, timeout, ct), ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-09-02-9, 10: chỉ bộ chuyển đổi OneStep; pha một = K39 (commit), pha hai = K40; pha hai lỗi ⇒ giữ Signed, trả hai dòng. [Side-effect] Hai TX-15 + gọi nhà cung cấp + log.</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> SignIssue(EInvoiceSignCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => null, async (requestId, timeout) =>
        {
            var (adapter, problem) = ResolveAdapter(await ActiveConfigAsync(ct));
            if (adapter is null)
                return Reject(problem!.Code, problem.Message);
            if (adapter.Capabilities.IssueMode != EInvoiceIssueMode.OneStep)
                return Reject(EInvoiceRules.CodeOperationNotSupported, "Nhà cung cấp phát hành hai bước: hãy Ký rồi Phát hành");
            var signed = await _transaction.ExecuteInTransactionAsync(() => SignBodyAsync(requestId, command.Id!.Value, timeout, ct), System.Data.IsolationLevel.ReadCommitted, ct);
            if (!signed.Status || signed.Data?.ResultCode != CommandRequestGuard.CodeOk)
                return signed;   // pha một dừng: giữ Nháp, không gọi nhà cung cấp (R-09-02-9)
            APIResponse<EInvoiceWriteResultDTO> issued;
            try
            {
                issued = await IssueFlowAsync(null, command.Id!.Value, manualConfirmed: false, timeout, ct);
            }
            catch (EInvoiceAbortException ex)
            {
                issued = Reject(ex.Code, ex.Message);   // pha một ĐÃ commit: không để lỗi pha hai che kết quả ký (R-09-02-10)
            }
            catch (EInvoiceLockTimeoutException)
            {
                issued = Reject(EInvoiceRules.CodeErrBusy, EInvoiceRules.MsgErrBusy);
            }
            if (issued.Status)
            {
                signed.Data!.Status = EInvoiceStatus.Issued;   // review vòng 1 mục 14: thành công cả hai pha ⇒ trả trạng thái cuối
                return signed;
            }
            signed.Data!.Phase2Message = $"Đã ký hoá đơn nháp số {command.Id}. Phát hành chưa thành công: {issued.Message}";
            signed.Data.Status = EInvoiceStatus.Signed;
            return signed;
        }, ct, inTransaction: false);

    /// <summary>Thân K39 (chạy trong giao dịch của người gọi). Trả về: OK (đã lưu CommandRequest) / vướng Chặn (không lưu) / ném ERR-STATE.</summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> SignBodyAsync(string requestId, int id, TimeSpan timeout, CancellationToken ct)
    {
        var peek = await _invoices.GetByIdAsync(id, cancellationToken: ct) ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
        var billRows = await _invoiceBills.GetAllAsync(x => x.EInvoiceId == id, ct);
        var items = await _items.GetAllAsync(x => x.EInvoiceId == id, ct);
        var sources = await _itemSources.GetAllAsync(x => x.EInvoiceId == id, ct);
        var txIds = items.Where(x => x.TransactionId is not null).Select(x => x.TransactionId!.Value).Concat(sources.Select(x => x.TransactionId)).ToList();
        var lockIds = new List<int> { id };
        if (peek.RelatedInvoiceId is { } relatedId)
            lockIds.Add(relatedId);
        int? customerId = peek.BuyerSourceType == (byte)EInvoiceBuyerSourceType.Customer ? peek.BuyerSourceId : null;
        await BeginTx15Async(billRows.Select(x => x.ReservationId), txIds, lockIds, customerId, timeout, ct);

        var invoice = await LoadTrackedAsync(id, ct);
        if (invoice.Status != EInvoiceStatus.Draft)
            throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
        var issues = await SignIssuesAsync(invoice, strictProvider: true, ct);
        var changed = issues.FirstOrDefault(x => x.Code == EInvoiceRules.CodeBillChanged || x.Code == EInvoiceRules.CodeAlreadyInvoiced);
        if (changed is not null)
            throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, $"{EInvoiceRules.MsgStateChanged} {changed.Message}", isState: true);   // R-09-02-6: bill đổi / đã bị hoá đơn khác khoá
        if (issues.Any(x => x.Level == EInvoiceIssueLevel.Block))
            return RejectIssues(issues);

        var config = (await ActiveConfigAsync(ct))!;
        var hotel = await CurrentHotelAsync(ct);
        var now = AppClock.Now;

        // TaxRateType ghi cứng theo ánh xạ HIỆN HÀNH (R-09-02-4, 7) + tổng hợp thuế lần cuối.
        var map = await _bills.TaxMapAsync(ct);
        var txs = (await _transactions.GetAllAsync(x => txIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var firstSource = sources.GroupBy(x => x.EInvoiceItemId).ToDictionary(x => x.Key, x => x.First().TransactionId);
        var trackedItems = await _items.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct);
        foreach (var item in trackedItems.Where(_ => !invoice.LinesAdjusted))   // điều chỉnh tay (#39): giữ loại thuế người dùng chọn
        {
            var sourceId = item.TransactionId ?? firstSource.GetValueOrDefault(item.Id);
            if (txs.TryGetValue(sourceId, out var tx) && EInvoiceBillReader.MapRate(map, tx.TaxRate) is { } type)
                item.TaxRateType = type;
        }
        foreach (var row in await _taxSummaries.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
            _taxSummaries.Delete(row);
        await _items.SaveChangesAsync(ct);
        await _taxSummaries.AddRangeAsync(trackedItems.GroupBy(x => x.TaxRateType).Select(g => new EInvoiceTaxSummary
        {
            EInvoiceId = id, TaxRateType = g.Key, TotalAmountBeforeTax = g.Sum(x => x.AmountBeforeTax), TotalTaxAmount = g.Sum(x => x.TaxAmount),
        }).ToList(), ct);

        // Khoá bill (INV-13). Thay thế: gốc nhả khoá TRƯỚC (lưu) rồi hoá đơn thay thế khoá — chỉ mục lọc IsLocked = 1 không vỡ giữa chừng (R-09-03-12).
        var keys = Keys(billRows).ToHashSet();
        if (invoice.RelationType == (byte)EInvoiceRelationType.Replacement && invoice.RelatedInvoiceId is { } originalId)
        {
            foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == originalId && x.IsLocked, cancellationToken: ct))
            {
                if (keys.Contains(new EInvoiceBillKey(row.ReservationId, row.FolioReservationRoomId, row.Page)))
                    row.IsLocked = false;
            }
            await _invoiceBills.SaveChangesAsync(ct);
        }
        foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == id, cancellationToken: ct))
        {
            row.IsLocked = true;
            row.LockedAt = now;
        }

        invoice.TemplateNo = config.TemplateNo;
        invoice.SeriesSymbol = config.SeriesSymbol;
        invoice.ProviderCode = config.ProviderCode;
        invoice.ProviderConfigId = config.Id;
        invoice.SellerName = string.IsNullOrWhiteSpace(hotel?.CompanyName) ? hotel?.Name : hotel.CompanyName;
        invoice.SellerTaxCode = hotel?.TaxCode;
        invoice.SellerAddress = hotel?.Address;
        invoice.SignedAt = now;
        invoice.SignedBy = _currentUser.UserId;
        invoice.LegalInvoiceDate = DateOnly.FromDateTime(now);   // ngày đồng hồ lúc ký, KHÔNG phải ngày hệ thống (R-09-02-7)
        invoice.TotalAmountBeforeTax = trackedItems.Sum(x => x.AmountBeforeTax);
        invoice.TotalTaxAmount = trackedItems.Sum(x => x.TaxAmount);
        invoice.TotalAmount = invoice.TotalAmountBeforeTax + invoice.TotalTaxAmount;
        invoice.AmountInWords = EInvoiceMath.AmountInWords(invoice.TotalAmount);
        invoice.Status = EInvoiceStatus.Signed;
        Touch(invoice);
        await WriteLogAsync(id, $"{EInvoiceRules.ActionSign}: ký hoá đơn nháp số {id}", [$"Trạng thái: {EInvoiceStatus.Draft.ToDisplayName()} → {EInvoiceStatus.Signed.ToDisplayName()}"]);
        return await SaveOkAsync(requestId, [invoice], ct, issues.Where(x => x.Level == EInvoiceIssueLevel.Warn).ToList());
    }

    /// <inheritdoc />
    /// <remarks>[Rule] K41 — R-09-02-26: lý do 5…500; chưa thử ⇒ huỷ ngay; đã thử ⇒ tra cứu trước (Đã phát hành ⇒ cập nhật Issued, ALREADY_ISSUED); không tra cứu được ⇒ cần tick xác nhận. [Side-effect] TX-15 huỷ + mở khoá bill (thay thế: trả khoá cho gốc).</remarks>
    public Task<APIResponse<EInvoiceWriteResultDTO>> CancelSigned(CancelSignedEInvoiceCommand command, CancellationToken ct = default)
        => ExecuteAsync(command.RequestId, () => ValidateReason(command.Reason), async (requestId, timeout) =>
        {
            var id = command.Id!.Value;
            var invoice = await _invoices.GetByIdAsync(id, cancellationToken: ct) ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
            if (invoice.Status != EInvoiceStatus.Signed)
                throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
            var reason = command.Reason!.Trim();
            // Q4 (review vòng 1, điều phối áp fail-closed): phát hành đang chạy ⇒ chặn; «đã thử» = có lần thử HOẶC đã sinh IssueRequestId (lần gọi trước có thể đã tới nhà cung cấp).
            if (invoice.IssueStartedAt is { } started && AppClock.Now - started < EInvoiceRules.IssueHold)
                return Reject(EInvoiceRules.CodeIssueInProgress, EInvoiceRules.MsgIssueInProgress);
            var manualUsed = false;
            var seenRequestId = invoice.IssueRequestId;   // bản đọc đầu — so lại dưới khoá (review vòng 2 mục 2)
            var seenAttempts = invoice.IssueAttemptCount;
            if (invoice.IssueAttemptCount > 0 || invoice.IssueRequestId is not null)
            {
                var config = invoice.ProviderConfigId is { } cid ? await _configs.GetByIdAsync(cid, cancellationToken: ct) : null;
                var adapter = config is null ? null : _adapters.Find(config.ProviderCode);
                EInvoiceQueryState? state = null;
                if (adapter is { Capabilities.SupportsQuery: true })
                {
                    var query = await QueryAsync(invoice, config!, adapter, ct);
                    if (query.Outcome == EInvoiceAdapterOutcome.Success)
                        state = query.QueryState;
                    if (state == EInvoiceQueryState.Issued)
                    {
                        await FinalizeIssuedAsync(null, id, query, countAttempt: false, timeout, ct);
                        return Reject(EInvoiceRules.CodeAlreadyIssued, EInvoiceRules.MsgAlreadyIssuedUseCancelIssued);
                    }
                }
                if (state != EInvoiceQueryState.NotFound)
                {
                    if (command.ManualReconcileConfirmed != true)
                        return Reject(EInvoiceRules.CodeReconcileRequired, EInvoiceRules.MsgReconcileRequired);
                    reason = EInvoiceRules.AppendNote(reason, EInvoiceRules.ManualReconcileNote);
                    manualUsed = true;
                }
            }
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var billRows = await _invoiceBills.GetAllAsync(x => x.EInvoiceId == id, ct);
                var lockIds = new List<int> { id };
                if (invoice.RelatedInvoiceId is { } relatedId)
                    lockIds.Add(relatedId);
                await BeginTx15Async(billRows.Select(x => x.ReservationId), [], lockIds, null, timeout, ct);
                var tracked = await LoadTrackedAsync(id, ct);
                if (tracked.Status != EInvoiceStatus.Signed)
                    throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);
                if (tracked.IssueStartedAt is { } running && AppClock.Now - running < EInvoiceRules.IssueHold)
                    return Reject(EInvoiceRules.CodeIssueInProgress, EInvoiceRules.MsgIssueInProgress);   // đọc lại DƯỚI khoá (lessons #26)
                if (tracked.IssueRequestId != seenRequestId || tracked.IssueAttemptCount != seenAttempts)
                    throw new EInvoiceAbortException(EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, isState: true);   // có lượt phát hành chen giữa lần tra cứu / tick và khoá ⇒ quyết định huỷ dựa trên dữ liệu cũ
                await ReleaseBillsAsync(tracked, returnToOriginal: true, ct);
                tracked.Status = EInvoiceStatus.Cancelled;
                tracked.CancelledAt = AppClock.Now;
                tracked.CancelledBy = _currentUser.UserId;
                tracked.CancelReason = reason;
                tracked.IssueStartedAt = null;
                Touch(tracked);
                var lines = new List<string> { $"Trạng thái: {EInvoiceStatus.Signed.ToDisplayName()} → {EInvoiceStatus.Cancelled.ToDisplayName()}", $"Lý do huỷ: {ChangeLogText.Quote(reason, 500)}" };
                if (manualUsed)
                    lines.Add(EInvoiceRules.ManualReconcileLog);   // chỉ khi nhánh tick chạy thật (review vòng 1 mục 5)
                await WriteLogAsync(id, $"{EInvoiceRules.ActionCancelSigned}: huỷ hoá đơn đã ký số {id}", lines);
                return await SaveOkAsync(requestId, [tracked], ct);
            }, System.Data.IsolationLevel.ReadCommitted, ct);
        }, ct, inTransaction: false);

    /// <summary>
    /// Mở khoá bill của hoá đơn khi huỷ (R-09-02-26, R-09-03-15): đặt <c>IsLocked</c> false (lưu) rồi — khi <paramref name="returnToOriginal"/> và là hoá đơn thay thế — trả khoá các bill thuộc gốc về gốc (R-09-03-12).
    /// </summary>
    private async Task ReleaseBillsAsync(EInvoice invoice, bool returnToOriginal, CancellationToken ct)
    {
        var rows = await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == invoice.Id, cancellationToken: ct);
        foreach (var row in rows)
            row.IsLocked = false;
        await _invoiceBills.SaveChangesAsync(ct);
        if (!returnToOriginal || invoice.RelationType != (byte)EInvoiceRelationType.Replacement || invoice.RelatedInvoiceId is not { } originalId)
            return;
        var keys = Keys(rows).ToHashSet();
        var now = AppClock.Now;
        foreach (var row in await _invoiceBills.SearchAsync(false, x => x.EInvoiceId == originalId, cancellationToken: ct))
        {
            if (keys.Contains(new EInvoiceBillKey(row.ReservationId, row.FolioReservationRoomId, row.Page)) && !row.IsLocked)
            {
                row.IsLocked = true;
                row.LockedAt = now;
            }
        }
    }
}
