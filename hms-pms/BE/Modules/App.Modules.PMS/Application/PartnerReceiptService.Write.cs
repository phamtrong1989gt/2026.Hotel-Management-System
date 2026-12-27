using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class PartnerReceiptService
{
    /// <summary>Đầu vào đã chuẩn hoá của K20 (kiểm xong TRƯỚC khoá).</summary>
    private sealed record CreatePlan(int PartnerId, int ServiceId, decimal Amount, string? PaymentRef, string? Note, Dictionary<int, decimal> Allocations, DateTime ExpectedDate);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-11-15…34: kiểm đầu vào TRƯỚC khoá (<see cref="ValidateCreate"/>) → TX-19 {khoá chia sẻ TimeSystem → ERR-DAY → RequireSameHotel(đối tác, dịch vụ) → Khách lẻ ⇒ NO_DEBT → dịch vụ ⇒ SERVICE_INVALID / CASH_NOT_SUPPORTED
    /// → mã tham chiếu bắt buộc / trùng (cảnh báo mềm) → trần đọc (NO_DEBT / AMOUNT_EXCEEDS_DEBT / ALLOCATION_INVALID, không lưu) → khoá độc quyền Partner → khoá Receivable Id tăng → trần TÍNH LẠI dưới khoá (ERR-STATE, lưu)
    /// → INSERT phiếu Kind 0 + phân bổ → nhật ký CreatePartnerReceipt → CommandRequest}. [Side-effect] Một giao dịch; không ghi Transaction, không gắn ca (R-08-11-6).
    /// </remarks>
    public Task<APIResponse<PartnerReceiptSaveResultDTO>> Create(CreatePartnerReceiptCommand model, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        CreatePlan? plan = null;
        return ExecuteAsync<PartnerReceiptSaveResultDTO>(model.RequestId, () => ValidateCreate(model, out plan), (requestId, timeout) => RunCreateAsync(requestId, plan!, model.ConfirmDuplicateRef, timeout, ct), ct);
    }

    /// <summary>
    /// Kiểm đầu vào độc lập giao diện (R-08-11-18, 20, 22, 24…27, 33): ExpectedDate, đối tác, dịch vụ, số tiền, độ dài chữ, dòng phân bổ (bỏ dòng 0, CỘNG DỒN dòng trùng — bài học #29, ≤ 200, tổng ≤ số tiền).
    /// Trả null + <paramref name="plan"/> khi hợp lệ; ngược lại trả từ chối (không lưu RequestId).
    /// </summary>
    private static APIResponse<PartnerReceiptSaveResultDTO>? ValidateCreate(CreatePartnerReceiptCommand model, out CreatePlan? plan)
    {
        plan = null;
        if (model.ExpectedDate is not { } expected || expected == default)
            return Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgErrInput);
        if (model.PartnerId is not > 0)
            return Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound);
        if (model.ServiceId is not > 0)
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.ServiceId), PartnerReceiptRules.MsgServiceInvalid, PartnerReceiptRules.CodeServiceInvalid);
        if (model.Amount is not { } amount)
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Amount), PartnerReceiptRules.MsgAmountInvalid);
        if (amount == 0)
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Amount), PartnerReceiptRules.MsgAmountZero, PartnerReceiptRules.CodeAmountZero);
        if (!PartnerReceiptRules.IsValidAmount(amount))
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Amount), PartnerReceiptRules.MsgAmountInvalid);
        var paymentRef = FolioRules.Clean(model.PaymentRef);
        if (paymentRef is { Length: > PartnerReceiptRules.PaymentRefMaxLength })
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.PaymentRef), PartnerReceiptRules.MsgPaymentRefTooLong);
        var note = FolioRules.Clean(model.Note);
        if (note is { Length: > PartnerReceiptRules.NoteMaxLength })
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Note), PartnerReceiptRules.MsgNoteTooLong);

        var lines = model.Allocations ?? [];
        foreach (var line in lines)
        {
            if (line is null || line.TransactionId is not > 0 || line.Amount is not { } part || part < 0 || !PartnerReceiptRules.IsWhole(part))
                return Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeAllocationInvalid, PartnerReceiptRules.AllocationInvalid(0));
        }
        var nonZero = lines.Where(x => x!.Amount!.Value > 0).ToList();
        if (nonZero.Count > PartnerReceiptRules.MaxAllocationLines)
            return Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeAllocationTooMany, PartnerReceiptRules.MsgAllocationTooMany);
        var allocations = nonZero.GroupBy(x => x.TransactionId!.Value).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount!.Value));   // cộng dồn trùng TRƯỚC khi so trần (bài học #29)
        if (allocations.Values.Sum() > amount)
            return Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeAllocationExceedsAmount, PartnerReceiptRules.MsgAllocationExceedsAmount);

        plan = new CreatePlan(model.PartnerId.Value, model.ServiceId.Value, amount, paymentRef, note, allocations, expected.Date);
        return null;
    }

    private async Task<FolioAttempt<PartnerReceiptSaveResultDTO>> RunCreateAsync(string requestId, CreatePlan plan, bool confirmDuplicateRef, TimeSpan timeout, CancellationToken ct)
    {
        // ── Khoá 1 (R-08-11-29): chia sẻ TimeSystem; ExpectedDate (R-08-11-33) ──
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } locked)
            return Done(Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeNoSystemDate, FolioRules.MsgNoSystemDate));
        var date = locked.Date;
        if (plan.ExpectedDate != date)
            return Done(Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeErrDay, FolioRules.MsgErrDay(plan.ExpectedDate, date)));

        // ── Đối tác cùng khách sạn, khác Khách lẻ (R-08-11-3 / 4) ──
        await _partners.RequireSameHotelAsync(plan.PartnerId, ct);   // khách sạn khác ⇒ 403 (HOTEL_MISMATCH); không còn ⇒ NOT_FOUND
        var partner = await _partners.FirstOrDefaultAsync(x => x.Id == plan.PartnerId, cancellationToken: ct);
        if (partner is null)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound));
        if (partner.IsDefault)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNoDebt, PartnerReceiptRules.MsgNoDebt));

        // ── Dịch vụ (R-08-11-15…17) ──
        await _services.RequireSameHotelAsync(plan.ServiceId, ct);
        var service = await _services.FirstOrDefaultAsync(x => x.Id == plan.ServiceId, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || !service.Status || type is null || type.Nature != EServiceTypeNature.Payment || type.PaymentKind != EServiceTypePaymentKind.Payment)
            return Done(RejectField<PartnerReceiptSaveResultDTO>(nameof(CreatePartnerReceiptCommand.ServiceId), PartnerReceiptRules.MsgServiceInvalid, PartnerReceiptRules.CodeServiceInvalid));
        if (service.IsCash)
            return Done(RejectField<PartnerReceiptSaveResultDTO>(nameof(CreatePartnerReceiptCommand.ServiceId), PartnerReceiptRules.MsgCashNotSupported, PartnerReceiptRules.CodeCashNotSupported));

        // ── Mã tham chiếu (R-08-11-20 / 21) ──
        if (service.RequirePaymentRef && plan.PaymentRef is null)
            return Done(RejectField<PartnerReceiptSaveResultDTO>(nameof(CreatePartnerReceiptCommand.PaymentRef), FolioRules.MsgPaymentRefRequired, PartnerReceiptRules.CodePaymentRefRequired));
        if (plan.PaymentRef is { } reference && !confirmDuplicateRef && await IsDuplicateRefAsync(plan.ServiceId, reference, ct))
            return Done(RejectField<PartnerReceiptSaveResultDTO>(nameof(CreatePartnerReceiptCommand.PaymentRef), PartnerReceiptRules.DuplicateRef(reference), FolioRules.CodeDuplicateRef));

        // ── Trần ĐỌC trước khoá Partner (R-08-11-19 / 25 / 26) — không lưu ──
        var before = await _debts.LoadAsync(plan.PartnerId, date, ct);
        if (before.Debt <= 0)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNoDebt, PartnerReceiptRules.MsgNoDebt));
        if (plan.Amount > before.Debt)
            return Done(RejectField<PartnerReceiptSaveResultDTO>(nameof(CreatePartnerReceiptCommand.Amount), PartnerReceiptRules.AmountExceedsDebt(before.Debt), PartnerReceiptRules.CodeAmountExceedsDebt));
        foreach (var (transactionId, part) in plan.Allocations)
        {
            if (!before.KnownTransactionIds.Contains(transactionId))
                return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeAllocationInvalid, PartnerReceiptRules.MsgAllocationNotReceivable));
            var line = before.Lines.FirstOrDefault(x => x.TransactionId == transactionId);
            if (line is null || part > line.Outstanding)
                return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeAllocationInvalid, PartnerReceiptRules.AllocationInvalid(line?.Outstanding ?? 0)));
        }

        // ── Khoá 2 + 3 (R-08-11-29): độc quyền Partner → độc quyền Receivable theo Id tăng ──
        if (!await _rowLock.LockPartnerAsync(plan.PartnerId, timeout, ct))
            return FolioAttempt<PartnerReceiptSaveResultDTO>.State(PartnerReceiptRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (plan.Allocations.Count > 0)
            await _receivables.LockReceivablesAsync(plan.Allocations.Keys.Order().ToList(), timeout, ct);

        // ── Trần TÍNH LẠI dưới khoá (R-08-11-19 / 30 / 31) — ERR-STATE (lưu) ──
        var ledger = await _debts.LoadAsync(plan.PartnerId, date, ct);
        if (plan.Amount > ledger.Debt)
            return FolioAttempt<PartnerReceiptSaveResultDTO>.State(PartnerReceiptRules.ReasonStateChanged, PartnerReceiptRules.AmountExceedsDebt(ledger.Debt));
        foreach (var (transactionId, part) in plan.Allocations)
        {
            var line = ledger.Lines.FirstOrDefault(x => x.TransactionId == transactionId);
            if (line is null || part > line.Outstanding)
                return FolioAttempt<PartnerReceiptSaveResultDTO>.State(PartnerReceiptRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        }

        // ── Ghi (R-08-11-9 / 26 / 49) ──
        var now = AppClock.Now;
        var me = _currentUser.UserId;
        var receipt = new PartnerReceipt
        {
            PartnerId = plan.PartnerId, ServiceId = plan.ServiceId, Kind = PartnerReceiptRules.KindReceipt, Amount = plan.Amount, PaymentRef = plan.PaymentRef, ReversesReceiptId = null,
            Note = plan.Note, DateSystem = date, CreatedDate = now, CreatedUser = me,
        };
        await _receipts.AddAsync(receipt, ct);   // HotelId do repository có phạm vi đóng dấu (A-83)
        await _receipts.SaveChangesAsync(ct);
        var allocations = plan.Allocations.OrderBy(x => x.Key)
            .Select(x => new PartnerReceiptAllocation { PartnerReceiptId = receipt.Id, TransactionId = x.Key, Amount = x.Value, CreatedDate = now, CreatedUser = me }).ToList();
        if (allocations.Count > 0)
            await _allocations.AddRangeAsync(allocations, ct);
        var allocated = allocations.Sum(x => x.Amount);
        await WriteLogAsync(receipt.Id,
            $"CreatePartnerReceipt: phiếu thu {receipt.Id} · đối tác {(await _partners.FirstOrDefaultAsync(x => x.Id == plan.PartnerId, cancellationToken: ct))?.Name} · dịch vụ {(await _services.FirstOrDefaultAsync(x => x.Id == plan.ServiceId, cancellationToken: ct))?.Name} · số tiền {FolioRules.FormatMoney(plan.Amount)} · mã tham chiếu {(plan.PaymentRef is null ? "trống" : ChangeLogText.Quote(plan.PaymentRef))} · {allocations.Count} dòng phân bổ ({FolioRules.FormatMoney(allocated)})");
        await _allocations.SaveChangesAsync(ct);

        var result = new PartnerReceiptSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, ReceiptId = receipt.Id, PartnerId = plan.PartnerId, Amount = plan.Amount, AllocatedAmount = allocated, DebtAfter = ledger.Debt - plan.Amount,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(APIResponseWith<PartnerReceiptSaveResultDTO>.StatusOk(result));
    }

    /// <summary>R-08-11-21: đã có phiếu thu CHƯA bị đảo hoặc giao dịch Payment hiệu lực (qua Folio) trùng (<c>ServiceId</c>, <c>PaymentRef</c>) ở khách sạn.</summary>
    private async Task<bool> IsDuplicateRefAsync(int serviceId, string paymentRef, CancellationToken ct)
    {
        var same = await _receipts.GetAllAsync(x => x.Kind == PartnerReceiptRules.KindReceipt && x.ServiceId == serviceId && x.PaymentRef == paymentRef, ct);
        if (same.Count > 0)
        {
            var ids = same.Select(x => x.Id).ToList();
            var reversed = (await _receipts.GetAllAsync(x => x.ReversesReceiptId != null && ids.Contains(x.ReversesReceiptId.Value), ct)).Select(x => x.ReversesReceiptId!.Value).ToHashSet();
            if (ids.Any(id => !reversed.Contains(id)))
                return true;
        }
        return await _receivables.HasPaymentRefAsync(serviceId, paymentRef, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-11-35…37 / 50: lý do 1–500 TRƯỚC khoá → TX-19 {khoá chia sẻ TimeSystem → ERR-DAY → RequireSameHotel(phiếu) → phiếu đảo ⇒ REVERSE_NOT_ALLOWED → khoá độc quyền Partner của phiếu
    /// → đã có phiếu đảo ⇒ REVERSE_NOT_ALLOWED → INSERT phiếu Kind 1 (Amount, ServiceId của phiếu gốc; không PaymentRef; Note = lý do) → nhật ký ReversePartnerReceipt → CommandRequest}.
    /// [Side-effect] KHÔNG sửa / xoá phiếu gốc hay phân bổ (R-08-11-8); không kiểm lại RequirePaymentRef.
    /// </remarks>
    public Task<APIResponse<PartnerReceiptSaveResultDTO>> Reverse(ReversePartnerReceiptCommand model, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        return ExecuteAsync<PartnerReceiptSaveResultDTO>(model.RequestId, () => ValidateReverse(model), (requestId, timeout) => RunReverseAsync(requestId, model, timeout, ct), ct);
    }

    private static APIResponse<PartnerReceiptSaveResultDTO>? ValidateReverse(ReversePartnerReceiptCommand model)
    {
        if (model.ExpectedDate is not { } expected || expected == default)
            return Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgErrInput);
        if (model.ReceiptId is not > 0)
            return Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound);
        var reason = FolioRules.Clean(model.Reason);
        if (reason is null)
            return RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Reason), PartnerReceiptRules.MsgReasonRequired, PartnerReceiptRules.CodeReasonRequired);
        return reason.Length > PartnerReceiptRules.NoteMaxLength ? RejectField<PartnerReceiptSaveResultDTO>(nameof(model.Reason), PartnerReceiptRules.MsgReasonTooLong) : null;
    }

    private async Task<FolioAttempt<PartnerReceiptSaveResultDTO>> RunReverseAsync(string requestId, ReversePartnerReceiptCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } locked)
            return Done(Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeNoSystemDate, FolioRules.MsgNoSystemDate));
        var date = locked.Date;
        if (model.ExpectedDate!.Value.Date != date)
            return Done(Reject<PartnerReceiptSaveResultDTO>(FolioRules.CodeErrDay, FolioRules.MsgErrDay(model.ExpectedDate.Value.Date, date)));

        var id = model.ReceiptId!.Value;
        await _receipts.RequireSameHotelAsync(id, ct);   // khách sạn khác ⇒ 403; không còn ⇒ NOT_FOUND (R-08-11-3)
        var original = await _receipts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        if (original is null)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound));
        if (original.Kind != PartnerReceiptRules.KindReceipt)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeReverseNotAllowed, PartnerReceiptRules.MsgReverseNotAllowed));

        if (!await _rowLock.LockPartnerAsync(original.PartnerId, timeout, ct))
            return FolioAttempt<PartnerReceiptSaveResultDTO>.State(PartnerReceiptRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (await _receipts.FirstOrDefaultAsync(x => x.ReversesReceiptId == id, cancellationToken: ct) is not null)
            return Done(Reject<PartnerReceiptSaveResultDTO>(PartnerReceiptRules.CodeReverseNotAllowed, PartnerReceiptRules.MsgReverseNotAllowed));

        var reason = FolioRules.Clean(model.Reason)!;
        var reversal = new PartnerReceipt
        {
            PartnerId = original.PartnerId, ServiceId = original.ServiceId, Kind = PartnerReceiptRules.KindReversal, Amount = original.Amount, PaymentRef = null, ReversesReceiptId = original.Id,
            Note = reason, DateSystem = date, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        };
        await _receipts.AddAsync(reversal, ct);
        await _receipts.SaveChangesAsync(ct);
        await WriteLogAsync(reversal.Id,
            $"ReversePartnerReceipt: phiếu đảo {reversal.Id} đảo phiếu thu {original.Id} · đối tác {(await _partners.FirstOrDefaultAsync(x => x.Id == original.PartnerId, cancellationToken: ct))?.Name} · số tiền {FolioRules.FormatMoney(original.Amount)} · lý do {ChangeLogText.Quote(reason)}");
        await _receipts.SaveChangesAsync(ct);

        var ledger = await _debts.LoadAsync(original.PartnerId, date, ct);
        var result = new PartnerReceiptSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, ReceiptId = reversal.Id, PartnerId = original.PartnerId, Amount = original.Amount, AllocatedAmount = 0, DebtAfter = ledger.Debt,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(APIResponseWith<PartnerReceiptSaveResultDTO>.StatusOk(result));
    }
}
