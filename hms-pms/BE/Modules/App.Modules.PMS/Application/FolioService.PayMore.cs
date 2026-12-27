using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K15 điểm vào <c>M08-F03-PAY_ON_BEHALF</c> (R-08-03-26, 27): MỘT thanh toán THẬT (<c>PaymentKind</c> 0) vào bill còn nợ, lý do 1..500 lưu ở <c>Note</c> và nhật ký; bill PHẢI có số dư DƯƠNG (<c>BILL_NO_DEBT</c>), số tiền KHÔNG vượt số dư dương (<c>ONBEHALF_CAP</c>) —
    /// đọc DƯỚI khoá <c>Reservation</c> ĐỘC QUYỀN ngay từ đầu; dịch vụ <c>IsCash</c> cần ca MỞ của CHÍNH người ghi và <c>ShiftId</c> = ca đó. [Side-effect] INSERT <c>Transaction</c>, <c>adm.Log</c> (hành động <c>PostPayment</c>), <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostPaymentOnBehalf(PostFolioPaymentOnBehalfCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateOnBehalf(model), timeout => RunOnBehalfAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateOnBehalf(PostFolioPaymentOnBehalfCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (m.Amount is not { } amount || amount <= 0)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgAmountZero);
        if (amount > FolioRules.MaxPrice)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgPriceLimit);
        if (!FolioRules.IsWhole(amount))
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), "Số tiền phải là số nguyên đồng");
        if (m.PaymentRef is { } reference && reference.Trim().Length > FolioRules.PaymentRefMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.PaymentRef), FolioRules.MsgPaymentRefTooLong);
        if (CheckReason(m.Reason, FolioRules.MsgReasonRequired, FolioRules.MsgReasonTooLong) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);
        return null;
    }

    private Task<FolioAttempt<FolioPostResultDTO>> RunOnBehalfAsync(PostFolioPaymentOnBehalfCommand m, TimeSpan timeout, CancellationToken ct)
        => RunPaymentCoreAsync(new PaymentArgs(CommandRequestGuard.Normalize(m.RequestId), m.ReservationId!.Value, KindPayment, m.ServiceId!.Value, m.FolioReservationRoomId, m.Page!.Value, m.Amount!.Value,
            m.PaymentRef, null, m.ConfirmDuplicateRef, m.ExpectedDate, OnBehalf: true, Reason: m.Reason, m.PayFor, m.PayForRoomId), timeout, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K15 điểm vào <c>M08-F03-PAY_ALL_BILLS</c> (R-08-03-28…31): MỘT giao dịch, mỗi bill trong lệnh MỘT dòng đưa bill về ĐÚNG 0 (dư dương: Payment; dư âm: Refund; <c>Total</c> = −số dư). Lệnh BẮT BUỘC mang số dư kỳ vọng của từng bill (thiếu ⇒ <c>ERR-INPUT</c>);
    /// một bill hai lần ⇒ <c>ERR-INPUT</c> (không trả gấp đôi — bài học #29); khoá <c>Reservation</c> ĐỘC QUYỀN rồi đọc lại số dư: khác kỳ vọng ⇒ <c>ERR-STATE</c> (lưu theo <c>RequestId</c>); Folio đã đóng sổ / trang sai ⇒ từ chối CẢ lệnh; dịch vụ <c>IsCash</c> cần ca mở của CHÍNH người ghi.
    /// Một dòng vướng ⇒ không ghi dòng nào. [Side-effect] INSERT <c>Transaction</c> × số bill, <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostPaymentAllBills(PostFolioPaymentAllBillsCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidatePayAll(model), timeout => RunPayAllAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidatePayAll(PostFolioPaymentAllBillsCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        var expected = m.ExpectedBillBalances;
        if (expected is not { Count: > 0 })
            return Reject<FolioPostResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgPayAllInput);
        if (expected.Any(x => x is null))   // phần tử null trong JSON ⇒ ERR-INPUT, không để chạm NullReference (lỗi 500)
            return Reject<FolioPostResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgNullLine);
        if (expected.Count > FolioRules.MaxPayAllBills)
            return RejectField<FolioPostResultDTO>(nameof(m.ExpectedBillBalances), FolioRules.MsgPayAllLimit(expected.Count));
        // MỘT bill MỘT cặp: cặp lặp sẽ khiến hai dòng cùng đưa MỘT bill về 0 ⇒ trả gấp đôi (bài học #29).
        if (expected.GroupBy(x => (x.FolioReservationRoomId, x.Page)).Any(g => g.Count() > 1))
            return Reject<FolioPostResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgPayAllInput);
        if (expected.Any(x => x.Balance == 0 || !FolioRules.IsWhole(x.Balance) || Math.Abs(x.Balance) > FolioRules.MaxPrice))
            return Reject<FolioPostResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgPayAllInput);
        if (m.PaymentRef is { } reference && reference.Trim().Length > FolioRules.PaymentRefMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.PaymentRef), FolioRules.MsgPaymentRefTooLong);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunPayAllAsync(PostFolioPaymentAllBillsCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;
        var expected = m.ExpectedBillBalances!.OrderBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page).ToList();

        foreach (var folio in expected.Where(x => x.FolioReservationRoomId != null).Select(x => x.FolioReservationRoomId!.Value).Distinct())
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var needsPayment = expected.Any(x => x.Balance > 0);
        var needsRefund = expected.Any(x => x.Balance < 0);
        (Service? Service, FolioAttempt<FolioPostResultDTO>? Error) paymentService = needsPayment ? await LoadPaymentServiceAsync(m.PaymentServiceId, KindPayment, nameof(m.PaymentServiceId), ct) : (null, null);
        if (paymentService.Error is { } paymentError)
            return paymentError;
        (Service? Service, FolioAttempt<FolioPostResultDTO>? Error) refundService = needsRefund ? await LoadPaymentServiceAsync(m.RefundServiceId, KindRefund, nameof(m.RefundServiceId), ct) : (null, null);
        if (refundService.Error is { } refundError)
            return refundError;

        var (maxPage, _) = await LimitsAsync(ct);
        foreach (var bill in expected)
        {
            if (CheckTarget(ctx, bill.FolioReservationRoomId, bill.Page, maxPage) is { } blocked)
                return StopWith(blocked);
            if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, bill.FolioReservationRoomId, bill.Page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
                return StopWith(invoiced);
        }

        // ── Mã tham chiếu dùng chung (R-08-03-28): bắt buộc khi MỘT dòng dùng dịch vụ có cờ; cảnh báo mềm chỉ so với giao dịch đã commit trước lệnh (R-08-03-19) ──
        var paymentRef = FolioRules.Clean(m.PaymentRef);
        var used = new[] { paymentService.Service, refundService.Service }.Where(x => x is not null).Select(x => x!).ToList();
        if (paymentRef is null && used.Any(x => x.RequirePaymentRef))
            return StopAt(nameof(m.PaymentRef), FolioRules.MsgPaymentRefRequired);
        if (paymentRef is not null && !m.ConfirmDuplicateRef)
        {
            var usedIds = used.Select(x => x.Id).ToList();
            var same = await _transactions.SearchTopAsync(1, x => usedIds.Contains(x.ServiceId) && x.PaymentRef == paymentRef && x.Page != FolioRules.CancelledPage, q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
            if (same.FirstOrDefault() is { } found)
                return Stop(FolioRules.CodeDuplicateRef, $"Mã tham chiếu {paymentRef} đã được ghi ở giao dịch {found.Id} ngày {FolioRules.FormatDate(found.DateSystem)}");
        }

        // ── Ca: dịch vụ IsCash cần ca MỞ của CHÍNH người ghi; các dòng khác gắn ca mở nếu có (R-08-03-10) ──
        var cashNeeded = used.Any(x => x.IsCash);
        var shift = await ResolveShiftAsync(cashNeeded, timeout, ct);
        if (shift.StateChanged)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (shift.Error is { } shiftError)
            return StopWith(shiftError);

        // ── Số dư đọc DƯỚI khoá độc quyền: khác kỳ vọng ⇒ ERR-STATE cho CẢ lệnh (R-08-03-29) ──
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        foreach (var bill in expected)
        {
            var actual = BillBalance(bills, bill.FolioReservationRoomId, bill.Page);
            if (actual != bill.Balance)
                return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgBillChanged(bill.FolioReservationRoomId, bill.Page, bill.Balance, actual, ctx.Names));
        }

        // ── Trần hoàn theo BILL (A-232, R-08-03-28): bill dư âm mà tiền thật đã thu ròng nhỏ hơn số thừa ⇒ từ chối CẢ lệnh, TRƯỚC khi ghi dòng nào; MỘT cửa kiểm với lệnh Hoàn tiền ──
        foreach (var bill in expected.Where(x => x.Balance < 0))
        {
            if (EnsureRefundAllowed(BillMoney(bills, bill.FolioReservationRoomId, bill.Page), 0m - bill.Balance, wholeOrder: false, messagePrefix: FolioRules.MsgBillPrefix(bill.FolioReservationRoomId, bill.Page, ctx.Names)) is { } refundBlocked)
                return StopWith(refundBlocked);
        }

        // «Trả cho phòng» của bill chính (R-08-03-41): còn lại mỗi phòng sau khi trừ các bill Folio phòng thu / hoàn ngay trong lệnh này.
        var due = await RoomDuesAsync(ctx.Reservation.Id, ct);
        foreach (var bill in expected)
            if (bill.FolioReservationRoomId is { } roomKey)
                due[roomKey] = due.GetValueOrDefault(roomKey) - bill.Balance;
        var openRooms = ctx.Rooms.Where(x => FolioRules.IsOpenGroup(x.Status)).ToList();
        var onlyOpen = openRooms.Count == 1 ? openRooms[0] : null;

        var rows = new List<Transaction>();
        foreach (var bill in expected)
        {
            var kind = bill.Balance > 0 ? KindPayment : KindRefund;
            var service = bill.Balance > 0 ? paymentService.Service! : refundService.Service!;
            var cash = service.IsCash;
            var onMain = bill.FolioReservationRoomId is null;
            var parts = onMain ? SplitByDue(ctx, due, Math.Abs(bill.Balance), Math.Sign(bill.Balance), onlyOpen) : [new PayPart(null, Math.Abs(bill.Balance))];
            foreach (var part in parts)
            {
                var row = NewPaymentRow(ctx, service, kind, cash, bill.FolioReservationRoomId, bill.Page, bill.Balance > 0 ? -part.Amount : part.Amount, paymentRef, null, date, shift.ShiftId);
                if (onMain)
                    Attribute(row, part.Room);
                await InsertAsync(row, null, ct);
                rows.Add(row);
                await LogAsync("Transaction", row.Id, "PostPayment",
                    [$"Thanh toán các bill còn số dư: {PmsText.PaymentKind(kind)}: {FolioRules.FormatMoney(row.Total)}, {ctx.Names.Folio(bill.FolioReservationRoomId)} trang {bill.Page}" + (row.ShiftId is { } sid ? $", ca {sid}" : string.Empty)
                        + (row.UseReservationRoomId is { } payRoom ? $", tính cho {ctx.Names.Room(payRoom)}" : string.Empty)]);
            }
        }

        // Lưới an toàn: mọi bill đã đưa về ĐÚNG 0 — lệch thì ném để cả giao dịch hoàn lại.
        var after = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        if (expected.Any(x => BillBalance(after, x.FolioReservationRoomId, x.Page) != 0))
            throw new FolioAbortException(FolioRules.CodeBalanceMismatch, FolioRules.MsgMoveBalanceMismatch);
        return await FinishAsync(requestId, rows, 0, date, [], ct);
    }

    /// <summary>Nạp và kiểm dịch vụ phương thức của lệnh thanh toán các bill: cùng khách sạn, đang Sử dụng, <c>Nature</c> Payment, <c>PaymentKind</c> đúng loại (R-08-03-4). Trả (dịch vụ, từ chối).</summary>
    private async Task<(Service? Service, FolioAttempt<FolioPostResultDTO>? Error)> LoadPaymentServiceAsync(int? serviceId, byte kind, string field, CancellationToken ct)
    {
        if (serviceId is not { } id)
            return (null, StopAt(field, "Vui lòng chọn phương thức"));
        await _services.RequireSameHotelAsync(id, ct);
        var service = await _services.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return (null, Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound));
        var serviceKind = (byte)(type.PaymentKind ?? EServiceTypePaymentKind.Payment);
        if (!service.Status || !type.Status || type.Nature != EServiceTypeNature.Payment || serviceKind != kind)
            return (null, Stop(FolioRules.CodeBindingMissing, FolioRules.MsgNoPaymentService(kind)));
        return (service, null);
    }
}
