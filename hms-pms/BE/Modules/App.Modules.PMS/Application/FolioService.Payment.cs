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
    private const byte KindPayment = 0;
    private const byte KindDeposit = 1;
    private const byte KindRefund = 2;
    private const byte KindReceivable = 3;

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K15 (R-08-03-1…25): bốn loại cùng một lệnh; người dùng nhập số DƯƠNG, hệ thống gán dấu (Payment · Deposit · Receivable ÂM, Refund DƯƠNG); <c>Quantity</c> 1, <c>Price</c> = <c>Total</c> có dấu, không thuế phí;
    /// Refund / Receivable lấy khoá <c>Reservation</c> ĐỘC QUYỀN ngay từ đầu rồi mới đọc số dư (trần theo BILL); dịch vụ <c>IsCash</c> cần ca MỞ của CHÍNH người ghi và <c>ShiftId</c> của giao dịch = ca đó (ca đóng giữa chừng ⇒ ERR-STATE);
    /// phương thức khác gắn ca mở nếu có. [Side-effect] INSERT <c>Transaction</c>, <c>adm.Log</c> (hành động <c>PostPayment</c>), <c>CommandRequest</c>. KHÔNG thanh toán thay khách bỏ đi / các bill còn số dư (M11, M12 — đợt sau).
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostPayment(PostFolioPaymentCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidatePayment(model), timeout => RunPaymentAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidatePayment(PostFolioPaymentCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (m.Kind is not (>= KindPayment and <= KindReceivable))
            return RejectField<FolioPostResultDTO>(nameof(m.Kind), "Loại giao dịch không hợp lệ");
        if (m.Amount is not { } amount || amount <= 0)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgAmountZero);
        if (amount > FolioRules.MaxPrice)
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), FolioRules.MsgPriceLimit);
        if (!FolioRules.IsWhole(amount))
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), "Số tiền phải là số nguyên đồng");
        if (m.PaymentRef is { } reference && reference.Trim().Length > FolioRules.PaymentRefMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.PaymentRef), FolioRules.MsgPaymentRefTooLong);
        if (m.Note is { } note && note.Trim().Length > FolioRules.ReasonMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.Note), "Ghi chú tối đa 500 ký tự");
        return null;
    }

    private Task<FolioAttempt<FolioPostResultDTO>> RunPaymentAsync(PostFolioPaymentCommand m, TimeSpan timeout, CancellationToken ct)
        => RunPaymentCoreAsync(new PaymentArgs(CommandRequestGuard.Normalize(m.RequestId), m.ReservationId!.Value, m.Kind!.Value, m.ServiceId!.Value, m.FolioReservationRoomId, m.Page!.Value, m.Amount!.Value,
            m.PaymentRef, m.Note, m.ConfirmDuplicateRef, m.ExpectedDate, OnBehalf: false, Reason: null), timeout, ct);

    /// <summary>Tham số chung của ghi MỘT khoản thanh toán (K15): <c>PostPayment</c> và <c>PostPaymentOnBehalf</c> (cờ do máy chủ đặt theo điểm vào — R-08-03-27).</summary>
    private sealed record PaymentArgs(string RequestId, int ReservationId, byte Kind, int ServiceId, int? FolioRoomId, int Page, decimal Amount, string? PaymentRef, string? Note, bool ConfirmDuplicateRef, DateTime? ExpectedDate, bool OnBehalf, string? Reason);

    private async Task<FolioAttempt<FolioPostResultDTO>> RunPaymentCoreAsync(PaymentArgs m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = m.RequestId;
        var kind = m.Kind;
        var capped = m.OnBehalf || kind is KindRefund or KindReceivable;   // đổi số dư bill đang kiểm trần ⇒ khoá độc quyền ngay từ đầu (R-08-03-16, R-08-03-27)
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId, m.ExpectedDate, exclusive: capped, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        await _services.RequireSameHotelAsync(m.ServiceId, ct);
        if (m.FolioRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var service = await _services.FirstOrDefaultAsync(x => x.Id == m.ServiceId, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        var serviceKind = (byte)(type.PaymentKind ?? EServiceTypePaymentKind.Payment);
        if (!service.Status || !type.Status || type.Nature != EServiceTypeNature.Payment || serviceKind != kind)
            return Stop(FolioRules.CodeBindingMissing, FolioRules.MsgNoPaymentService(kind));

        var (maxPage, _) = await LimitsAsync(ct);
        var page = m.Page;
        if (CheckTarget(ctx, m.FolioRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);

        // ── Mã tham chiếu (R-08-03-17): bắt buộc theo cờ của dịch vụ HIỆN HÀNH lúc ghi ──
        var paymentRef = FolioRules.Clean(m.PaymentRef);
        if (service.RequirePaymentRef && paymentRef is null)
            return StopAt(nameof(PostFolioPaymentCommand.PaymentRef), FolioRules.MsgPaymentRefRequired);

        // ── Đối tác của Receivable (R-08-03-15): cùng khách sạn và KHÁC đối tác mặc định ──
        if (kind == KindReceivable)
        {
            var partner = await _partners.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.PartnerId, cancellationToken: ct);
            if (partner is null)
                return Stop("PARTNER_HOTEL_MISMATCH", FolioRules.MsgPartnerHotel);
            if (partner.IsDefault)
                return Stop("PARTNER_DEFAULT", FolioRules.MsgPartnerDefault);
        }

        // ── Cảnh báo mềm trùng mã tham chiếu (R-08-03-19): chỉ so với giao dịch đã commit trước lệnh ──
        if (paymentRef is not null && !m.ConfirmDuplicateRef)
        {
            var same = await _transactions.SearchTopAsync(1, x => x.ServiceId == service.Id && x.PaymentRef == paymentRef && x.Page != FolioRules.CancelledPage, q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
            if (same.FirstOrDefault() is { } found)
                return Stop(FolioRules.CodeDuplicateRef, $"Mã tham chiếu {paymentRef} đã được ghi ở giao dịch {found.Id} ngày {FolioRules.FormatDate(found.DateSystem)}");
        }

        // ── Ca (R-08-03-10): tiền mặt cần ca MỞ của chính người ghi; phương thức khác gắn ca mở nếu có ──
        var cash = service.IsCash && kind != KindReceivable;
        var shift = await ResolveShiftAsync(cash, timeout, ct);
        if (shift.StateChanged)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (shift.Error is { } shiftError)
            return StopWith(shiftError);

        // ── Số dư và trần theo BILL, đọc DƯỚI khoá (R-08-03-13, R-08-03-16) ──
        var amount = m.Amount;
        var signed = kind == KindRefund ? amount : -amount;
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var balance = BillBalance(bills, m.FolioRoomId, page);
        if (kind == KindRefund && balance + signed > 0)
            return Stop(FolioRules.CodeRefundCap, $"Hoàn tiền vượt số khách đang thừa {FolioRules.FormatMoney(Math.Max(-balance, 0))}");
        if (kind == KindReceivable && balance + signed < 0)
            return Stop(FolioRules.CodeReceivableCap, $"Công nợ đối tác vượt số khách còn nợ {FolioRules.FormatMoney(Math.Max(balance, 0))}");
        if (m.OnBehalf)
        {
            // R-08-03-27: bill chịu ghi PHẢI còn nợ (số dư dương) và số tiền không vượt số dư dương đọc DƯỚI khoá độc quyền.
            if (balance <= 0)
                return Stop(FolioRules.CodeBillNoDebt, FolioRules.MsgOnBehalfNoDebt);
            if (amount > balance)
                return Stop(FolioRules.CodeOnBehalfCap, FolioRules.MsgOnBehalfCap(balance));
        }

        var row = NewPaymentRow(ctx, service, kind, cash, m.FolioRoomId, page, signed, paymentRef, FolioRules.Clean(m.OnBehalf ? m.Reason : m.Note), date, shift.ShiftId);
        await InsertAsync(row, null, ct);
        var logLines = new List<string> { $"Loại {kind}: {FolioRules.FormatMoney(signed)}, Folio {FolioRules.FolioName(m.FolioRoomId)} trang {page}" + (row.ShiftId is { } sid ? $", ca {sid}" : string.Empty) };
        if (m.OnBehalf)
            logLines.Add($"Thanh toán thay khách bỏ đi: bill (Folio {FolioRules.FolioName(m.FolioRoomId)}, trang {page}), số tiền {FolioRules.FormatMoney(amount)}, lý do: {ChangeLogTextQuote(FolioRules.Clean(m.Reason))}");
        await LogAsync("Transaction", row.Id, "PostPayment", logLines);

        return await FinishAsync(requestId, [row], balance + signed, date, [], ct);
    }

    /// <summary>Dựng giao dịch thanh toán / đặt cọc / hoàn tiền / công nợ (R-08-03-5, R-08-03-37): <c>Total</c> CÓ DẤU (Payment, Deposit, Receivable âm; Refund dương), <c>Quantity</c> 1, <c>Price</c> = <c>Total</c>, không thuế phí; snapshot dịch vụ; <c>ShiftId</c> = ca MỞ của người ghi. Dùng chung cho K15 đơn lẻ và thanh toán các bill còn số dư.</summary>
    private Transaction NewPaymentRow(FolioContext ctx, Service service, byte kind, bool cash, int? folioRoomId, int page, decimal signed, string? paymentRef, string? note, DateTime date, int? shiftId)
    {
        var folioRoom = folioRoomId is { } fid ? ctx.Rooms.First(x => x.Id == fid) : null;
        return new Transaction
        {
            HotelId = ctx.Reservation.HotelId, ReservationId = ctx.Reservation.Id,
            UseReservationRoomId = folioRoom?.Id, FolioReservationRoomId = folioRoomId, RoomId = folioRoom?.RoomId,
            ServiceId = service.Id, ServiceName = service.Name.Trim(), BindingCode = null, IsDiscountTrans = false,
            Nature = 1, PaymentKind = kind, IsCash = cash, BillType = 0, Page = page,
            Price = signed, Quantity = 1, TaxRate = 0, ServiceRate = 0, DiscountRate = 0, DiscountPrice = 0, TotalDiscount = 0,
            TotalFirstTax = signed, TotalService = 0, TotalTax = 0, Total = signed, IsNET = service.IsNET,
            DateSystem = date, ShiftId = shiftId, PaymentRef = paymentRef, PostMode = 0, HasRealCash = true, TaxFormulaVersion = 1,
            Note = note, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        };
    }
}
