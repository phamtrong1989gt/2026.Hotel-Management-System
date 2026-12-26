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
            m.PaymentRef, m.Note, m.ConfirmDuplicateRef, m.ExpectedDate, OnBehalf: false, Reason: null, m.PayFor, m.PayForRoomId), timeout, ct);

    /// <summary>Tham số chung của ghi MỘT khoản thanh toán (K15): <c>PostPayment</c> và <c>PostPaymentOnBehalf</c> (cờ do máy chủ đặt theo điểm vào — R-08-03-27).</summary>
    private sealed record PaymentArgs(string RequestId, int ReservationId, byte Kind, int ServiceId, int? FolioRoomId, int Page, decimal Amount, string? PaymentRef, string? Note, bool ConfirmDuplicateRef, DateTime? ExpectedDate, bool OnBehalf, string? Reason, string? PayFor = null, int? PayForRoomId = null);

    private async Task<FolioAttempt<FolioPostResultDTO>> RunPaymentCoreAsync(PaymentArgs m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = m.RequestId;
        var kind = m.Kind;
        var capped = m.OnBehalf || kind is KindRefund or KindReceivable || FolioRules.Clean(m.PayFor)?.ToUpperInvariant() == FolioRules.PayForDueRooms;   // đổi số dư bill đang kiểm trần ⇒ khoá độc quyền ngay từ đầu (R-08-03-16, R-08-03-27)
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId, m.ExpectedDate, exclusive: capped, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);

        var written = await WritePaymentAsync(context!, date, m, timeout, ct);
        if (written.Halt is not null)
            return written.Halt;
        return await FinishAsync(requestId, written.Rows.ToList(), written.BalanceAfter, date, [], ct);
    }

    /// <summary>
    /// Kết cục của bước ghi MỘT khoản thanh toán dưới khoá đã có (<see cref="WritePaymentAsync"/>): đã ghi (<see cref="Row"/> + số dư bill sau ghi) HOẶC dừng (<see cref="Halt"/> — từ chối / ERR-STATE, CHƯA ghi gì).
    /// Đổi ngầm từ <see cref="FolioAttempt{TResult}"/> để thân hàm giữ nguyên các lệnh <c>return Stop(…)</c>.
    /// </summary>
    private sealed record PaymentWrite(IReadOnlyList<Transaction> Rows, decimal BalanceAfter, FolioAttempt<FolioPostResultDTO>? Halt)
    {
        /// <summary>Dòng đầu (khoản chia theo nhiều phòng ghi nhiều dòng — «Các phòng còn thiếu»).</summary>
        public Transaction? Row => Rows.Count > 0 ? Rows[0] : null;

        public static implicit operator PaymentWrite(FolioAttempt<FolioPostResultDTO> halt) => new([], 0, halt);
    }

    /// <summary>
    /// LUẬT CHUNG của K15 (R-08-03-1…25, 27) — MỘT nơi duy nhất, dùng cho <c>PostPayment</c> / <c>PostPaymentOnBehalf</c> (sau <c>BeginAsync</c>) và cho cọc lúc tạo đơn (<see cref="IFolioDepositPoster"/>, F-06-02 R-06-02-36 — TRONG giao dịch của MOD-06):
    /// dịch vụ cùng khách sạn + đúng loại (Nature Payment, PaymentKind = loại, đang Sử dụng) → Folio / trang đích → GATE-09 phần hoá đơn → mã tham chiếu bắt buộc theo dịch vụ → đối tác của Receivable → trùng mã tham chiếu (cảnh báo mềm)
    /// → ca (tiền mặt cần ca MỞ của chính người ghi — khoá CHIA SẺ hàng ca, khoá CUỐI) → trần theo bill → INSERT giao dịch → nhật ký <c>PostPayment</c>. Mọi kiểm chạy TRƯỚC lần ghi duy nhất (lessons #26).
    /// Tham số: <paramref name="ctx"/> đơn + phòng-đơn đọc DƯỚI khoá của người gọi; <paramref name="date"/> ngày hệ thống đọc dưới khoá <c>TimeSystem</c>. Trả về: dòng đã ghi + số dư bill sau ghi, hoặc dừng.
    /// </summary>
    private async Task<PaymentWrite> WritePaymentAsync(FolioContext ctx, DateTime date, PaymentArgs m, TimeSpan timeout, CancellationToken ct)
    {
        var kind = m.Kind;
        await _services.RequireSameHotelAsync(m.ServiceId, ct);
        if (m.FolioRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var service = await _services.FirstOrDefaultAsync(x => x.Id == m.ServiceId, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (!service.Status || !IsPaymentTypeOf(type, kind))
            return Stop(FolioRules.CodeBindingMissing, FolioRules.MsgNoPaymentService(kind));

        var (maxPage, _) = await LimitsAsync(ct);
        var page = m.Page;
        if (CheckTarget(ctx, m.FolioRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, m.FolioRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);

        var payFor = FolioRules.Clean(m.PayFor)?.ToUpperInvariant();
        if (CheckPayFor(ctx, kind, payFor, m.PayForRoomId) is { } badPayFor)
            return StopAt(badPayFor.Field, badPayFor.Message);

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
        var billMoney = BillMoney(bills, m.FolioRoomId, page);
        var balance = billMoney.Balance;
        // MỘT cửa kiểm trần Hoàn tiền (A-232): vượt số khách đang thừa ⇒ câu cũ + gợi ý (R-08-03-13); không vượt số thừa nhưng vượt tiền thật đã thu ròng của bill ⇒ REFUND_CAP câu mới.
        if (kind == KindRefund && EnsureRefundAllowed(billMoney, amount, wholeOrder: false,
                overSurplus: () => $"Hoàn tiền vượt số khách đang thừa {FolioRules.FormatMoney(Math.Max(-balance, 0))}" + RefundElsewhereHint(ctx, bills, balance, maxPage)) is { } refundBlocked)
            return StopWith(refundBlocked);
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

        var parts = payFor is null ? [new PayPart(null, amount)] : await PayPartsAsync(ctx, payFor, m.PayForRoomId, amount, ct);
        var rows = new List<Transaction>();
        foreach (var part in parts)
        {
            var partSigned = kind == KindRefund ? part.Amount : -part.Amount;
            var row = NewPaymentRow(ctx, service, kind, cash, m.FolioRoomId, page, partSigned, paymentRef, FolioRules.Clean(m.OnBehalf ? m.Reason : m.Note), date, shift.ShiftId);
            if (payFor is not null)
                Attribute(row, part.Room);   // tiền tính theo phòng ĐÍNH (Reservation #147 / #148); bill chịu ghi không đổi
            await InsertAsync(row, null, ct);
            rows.Add(row);
            var logLines = new List<string> { $"Loại {kind}: {FolioRules.FormatMoney(partSigned)}, Folio {FolioRules.FolioName(m.FolioRoomId)} trang {page}" + (row.ShiftId is { } sid ? $", ca {sid}" : string.Empty) };
            if (payFor is not null)
                logLines.Add(row.UseReservationRoomId is { } payRoom ? $"Trả cho phòng-đơn {payRoom}" : "Không gắn phòng");
            if (m.OnBehalf)
                logLines.Add($"Thanh toán thay khách bỏ đi: bill (Folio {FolioRules.FolioName(m.FolioRoomId)}, trang {page}), số tiền {FolioRules.FormatMoney(part.Amount)}, lý do: {ChangeLogTextQuote(FolioRules.Clean(m.Reason))}");
            await LogAsync("Transaction", row.Id, "PostPayment", logLines);
        }

        return new PaymentWrite(rows, balance + signed, null);
    }

    /// <summary>
    /// Gợi ý nối sau câu chặn hoàn tiền (R-08-03-13, dev 2026-12-12; A-232 «Bổ sung (i)»; chỉ chữ — mã <c>REFUND_CAP</c> và điều kiện chặn không đổi): bill đích KHÔNG thừa (<paramref name="balance"/> ≥ 0)
    /// nhưng bill khác của cùng đơn còn TRẦN HOÀN lớn hơn 0 (<see cref="FolioMoney.RefundableMax"/>) VÀ còn ghi được (cùng kiểm <see cref="CheckTarget"/>) ⇒ chỉ bill có trần lớn nhất, số trong ngoặc là TRẦN của bill đó
    /// (bill thừa mà trần 0 thì không trỏ: tới đó cũng bị chặn «tối đa 0»). Dùng số <c>SumByBillAsync</c> đã đọc dưới khoá, không thêm truy vấn.
    /// </summary>
    /// <returns>«. Tiền thừa đang ở [tên bill] ([trần hoàn]), hãy hoàn ở đó» hoặc chuỗi rỗng.</returns>
    private string RefundElsewhereHint(FolioContext ctx, IReadOnlyList<FolioBillTotal> bills, decimal balance, int maxPage)
    {
        if (balance < 0)
            return string.Empty;
        var elsewhere = bills.Where(x => x.Money.RefundableMax > 0 && CheckTarget(ctx, x.FolioReservationRoomId, x.Page, maxPage) is null)
            .OrderByDescending(x => x.Money.RefundableMax).ThenBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page).FirstOrDefault();
        return elsewhere is null ? string.Empty : ". " + FolioRules.MsgRefundElsewhere(elsewhere.FolioReservationRoomId, elsewhere.Page, elsewhere.Money.RefundableMax);
    }

    /// <summary>Loại dịch vụ ghi được giao dịch loại <paramref name="kind"/> (R-08-03-4): đang Sử dụng, <c>Nature</c> Payment, <c>PaymentKind</c> (trống = Payment) bằng loại. Dùng chung cho K15 và danh sách «Phương thức cọc» của form Tạo đơn.</summary>
    private static bool IsPaymentTypeOf(ServiceType type, byte kind)
        => type.Status && type.Nature == EServiceTypeNature.Payment && (byte)(type.PaymentKind ?? EServiceTypePaymentKind.Payment) == kind;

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
