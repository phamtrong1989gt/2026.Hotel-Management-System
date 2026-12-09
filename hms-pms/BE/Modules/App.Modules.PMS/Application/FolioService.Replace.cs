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
    /// [Rule] K18 (R-08-04-29…43, TX-21): MỘT lệnh sửa đúng MỘT giao dịch — tra <c>RequestId</c> → kiểm đầu vào (lý do 1..500, số liệu) → khoá <c>TimeSystem</c> chia sẻ → <c>ExpectedDate</c> → khoá <c>Reservation</c> (ĐỘC QUYỀN khi giao dịch là Refund) → <c>Shift</c> chia sẻ của người sửa
    /// (giao dịch tiền mặt cũ HOẶC mới cần ca MỞ của CHÍNH người sửa) → giao dịch cũ độc quyền → <c>ExpectedUpdated</c> (lệch ⇒ <c>ERR-STATE</c>) → GATE-07 cho giao dịch cũ (đúng ngày, Folio chưa đóng sổ, không còn dòng điều chỉnh, loại được phép) → dựng giao dịch MỚI tính NHƯ THỂ giao dịch cũ đã huỷ
    /// (trần Refund theo bill, <c>PaymentRef</c>, dịch vụ còn Sử dụng, có thay đổi) → ghi đảo dấu + đổi ba cột của gốc (gốc là giao dịch thay thế chỉ đổi <c>Page</c>) → ghi giao dịch mới (<c>ReferentId</c> = cũ, <c>ReferentType</c> Replace) → nhật ký → <c>CommandRequest</c>.
    /// Toàn bộ kiểm chạy TRƯỚC mọi lệnh ghi nên lỗi ở bất kỳ phần nào thì không đổi gì. GATE-07 / GATE-09 phần hoá đơn MOD-09 qua IFolioInvoiceLockGate (#35, R-09-06-44, 45). Bỏ qua (đợt 2): EV-05 / EV-06. [Side-effect] INSERT <c>Transaction</c> × 2 (+ <c>TransactionItem</c>), UPDATE gốc, <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> ReplaceTransaction(ReplaceFolioTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateReplace(model), timeout => RunReplaceAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateReplace(ReplaceFolioTransactionCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (CheckReason(m.Reason, FolioRules.MsgReplaceReason, FolioRules.MsgReasonTooLong) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);
        // Phần tử null trong JSON ([null]) ⇒ ERR-INPUT, không để chạm NullReference ở máy chủ (lỗi 500).
        if (m.Products is { } lines && lines.Any(x => x is null))
            return Reject<FolioPostResultDTO>(FolioRules.CodeErrInput, FolioRules.MsgNullLine);
        if (m.Note is { } note && note.Trim().Length > FolioRules.ReasonMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.Note), FolioRules.MsgNoteTooLong);
        if (m.PaymentRef is { } reference && reference.Trim().Length > FolioRules.PaymentRefMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.PaymentRef), FolioRules.MsgPaymentRefTooLong);
        if (m.Amount is { } amount && (amount <= 0 || !FolioRules.IsWhole(amount) || amount > FolioRules.MaxPrice))
            return RejectField<FolioPostResultDTO>(nameof(m.Amount), amount <= 0 ? FolioRules.MsgAmountZero : "Số tiền phải là số nguyên đồng, tối đa 9,999,999,999,999");
        if (m.Quantity is { } quantity && (quantity <= 0 || FolioRules.Scale(quantity) > 3))
            return RejectField<FolioPostResultDTO>(nameof(m.Quantity), "Số lượng phải lớn hơn 0, tối đa 3 chữ số thập phân");
        if (m.Price is { } price && (price < 0 || price > FolioRules.MaxPrice || !FolioRules.IsWhole(price)))
            return RejectField<FolioPostResultDTO>(nameof(m.Price), price < 0 ? FolioRules.MsgPriceNegative : "Giá phải là số nguyên đồng, tối đa 9,999,999,999,999");
        if (m.DiscountRate is > 0 && m.DiscountPrice is > 0)
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountPrice), "Chỉ nhập chiết khấu theo phần trăm hoặc theo số tiền, không nhập đồng thời");
        if (m.DiscountRate is < 0 or > 100 || (m.DiscountRate is { } rate && FolioRules.Scale(rate) > 3))
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountRate), "Chiết khấu phần trăm phải từ 0 đến 100, tối đa 3 chữ số thập phân");
        if (m.DiscountPrice is { } dp && (dp < 0 || !FolioRules.IsWhole(dp)))
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountPrice), "Chiết khấu theo số tiền phải là số nguyên đồng không âm");
        return null;
    }

    /// <summary>
    /// Điều kiện «Huỷ và ghi lại» ở MÁY CHỦ (R-08-04-30, 31): điều kiện của K16 (chưa huỷ, đúng ngày hệ thống, Folio chưa đóng sổ, không còn dòng điều chỉnh) CỘNG loại được thay — dịch vụ Revenue thường, sản phẩm, hoặc Payment / Deposit / Refund;
    /// KHÔNG nhận tiền phòng, phí huỷ, đền bù, giảm giá, dòng của F-08-08, dòng điều chỉnh một phần, công nợ đối tác. Trả (mã, câu lý do + luồng thay thế) hoặc null khi đủ điều kiện.
    /// </summary>
    private (string Code, string Message)? ReplaceBlock(FolioContext ctx, Transaction root, DateTime date, IReadOnlyList<FolioBillTotal> bills, List<Transaction> reversals, List<Transaction> adjustments)
    {
        if (CancelBlock(ctx, root, date, bills, reversals, adjustments) is { } cancel)
            return cancel;
        if (root.PostMode == PostModeAdjustment)
            return (FolioRules.CodeReplaceNotAllowed, "Giao dịch điều chỉnh sau Check-out hoặc sau đóng ngày, hãy ghi điều chỉnh mới bằng chức năng Điều chỉnh sau Check-out");
        if (root.ReferentType == ReferentEdit)
            return (FolioRules.CodeReplaceNotAllowed, "Dòng điều chỉnh một phần, hãy huỷ dòng rồi điều chỉnh lại bằng Điều chỉnh một phần");
        if (root.IsDiscountTrans)
            return (FolioRules.CodeReplaceNotAllowed, "Giao dịch giảm giá, hãy huỷ rồi ghi lại bằng hộp Giảm giá toàn đơn");
        if (root.BindingCode == FolioRules.BindingCompensation)
            return (FolioRules.CodeReplaceNotAllowed, "Đền bù, hãy huỷ rồi ghi lại bằng hộp ghi đền bù");
        if (root.BindingCode == FolioRules.BindingCancelFee)
            return (FolioRules.CodeReplaceNotAllowed, "Phí huỷ phòng, hãy huỷ rồi ghi lại ở hộp Huỷ hoặc NoShow của đơn");
        if (root.BindingCode is { } binding && FolioRules.RoomBindings.Contains(binding))
            return (FolioRules.CodeReplaceNotAllowed, "Tiền phòng, hãy huỷ rồi tính lại ở màn tính tiền phòng");
        if (root.Nature == 1 && root.PaymentKind is not (KindPayment or KindDeposit or KindRefund))
            return (FolioRules.CodeReplaceNotAllowed, "Công nợ đối tác, hãy huỷ khi chưa phân bổ hoặc thu công nợ bằng phiếu thu");
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunReplaceAsync(ReplaceFolioTransactionCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var oldId = m.TransactionId!.Value;

        // H1 (R-08-04-2): giao dịch / dịch vụ / phòng của khách sạn khác ⇒ HOTEL_MISMATCH «Dữ liệu không tồn tại», TRƯỚC khoá.
        await _transactions.RequireSameHotelAsync(oldId, ct);
        await _services.RequireSameHotelAsync(m.ServiceId!.Value, ct);
        if (m.UseReservationRoomId is { } use)
            await _reservationRooms.RequireSameHotelAsync(use, ct);
        if (m.FolioReservationRoomId is { } folioRoom)
            await _reservationRooms.RequireSameHotelAsync(folioRoom, ct);
        foreach (var line in m.Products ?? [])
            await _products.RequireSameHotelAsync(line.ProductId, ct);

        // Đọc KHÔNG khoá chỉ để CHỌN kiểu khoá và ca (R-08-04-38): Refund ⇒ Reservation độc quyền ngay từ đầu.
        var preview = await _transactions.FirstOrDefaultAsync(x => x.Id == oldId, cancellationToken: ct);
        if (preview is null || preview.ReservationId != m.ReservationId)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        var exclusive = preview.Nature == 1 && preview.PaymentKind == KindRefund;

        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        var service = await _services.FirstOrDefaultAsync(x => x.Id == m.ServiceId!.Value, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);

        var serviceChanged = service.Id != preview.ServiceId;
        var newKind = preview.PaymentKind;
        var newCash = preview.Nature == 1 && (serviceChanged ? service.IsCash && newKind != KindReceivable : preview.IsCash);
        var shift = (ShiftId: (int?)null, Error: ((string Code, string Message)?)null, StateChanged: false);
        if (preview.Nature == 1)
        {
            // Tiền mặt cũ HOẶC mới cần ca MỞ của CHÍNH người sửa (R-08-04-38); phương thức khác gắn ca mở nếu có.
            shift = await ResolveShiftAsync(preview.IsCash || newCash, timeout, ct);
            if (shift.StateChanged)
                return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
            if (shift.Error is { } shiftError)
                return StopWith(shiftError);
        }

        await _rowLock.LockTransactionsAsync([oldId], timeout, ct);   // độc quyền, SAU Shift (R-08-04-38)
        var old = await _transactions.FirstOrDefaultAsync(x => x.Id == oldId, asNoTracking: false, cancellationToken: ct);
        if (old is null || old.ReservationId != ctx.Reservation.Id)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);

        // R-08-04-39: bốn cột duy nhất đổi được của giao dịch cũ phải đúng như lúc mở hộp.
        var expected = m.ExpectedUpdated!;
        if (expected.Page != old.Page || expected.FolioReservationRoomId != old.FolioReservationRoomId || expected.ReferentId != old.ReferentId || expected.ReferentType != old.ReferentType)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var related = await _transactions.GetAllAsync(x => x.ReferentId == old.Id, ct);
        var reversals = related.Where(x => x.ReferentType == ReferentCreateCancel).ToList();
        var adjustments = related.Where(x => x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage).ToList();
        if (ReplaceBlock(ctx, old, date, bills, reversals, adjustments) is { } blocked)
            return StopBlocked(blocked.Code, blocked.Message, [old.Id]);
        if ((await InvoiceLockedTransactionsAsync(FolioInvoiceLockOperation.Cancel, [old], null, ct)).FirstOrDefault() is { } oldInvoiced)   // GATE-07 phần hoá đơn MOD-09 (R-09-06-44, #35)
            return StopBlocked(oldInvoiced.Code, oldInvoiced.Message, [old.Id]);

        // ── Giao dịch MỚI (CMD-02 chế độ Normal), tính như thể giao dịch cũ đã huỷ ──
        var (maxPage, maxQuantity) = await LimitsAsync(ct);
        var page = m.Page!.Value;
        if (CheckTarget(ctx, m.FolioReservationRoomId, page, maxPage) is { } targetBlock)
            return StopWith(targetBlock);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, m.FolioReservationRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);
        if (CheckUseRoom(ctx, m.UseReservationRoomId, anyStatus: false) is { } roomBlock)
            return StopWith(roomBlock);
        if (!service.Status || !type.Status)
            return Stop(FolioRules.CodeServiceInactive, $"Dịch vụ {service.Name.Trim()} đã ngừng sử dụng, hãy chọn dịch vụ khác");

        var useRoom = m.UseReservationRoomId is { } useId ? ctx.Rooms.First(x => x.Id == useId) : null;
        var note = FolioRules.Clean(m.Note);
        Transaction row;
        List<TransactionItem>? items = null;
        if (old.Nature == 0)
        {
            if (type.Nature != EServiceTypeNature.Revenue)
                return StopAt(nameof(m.ServiceId), "Dịch vụ không dùng được để ghi giao dịch doanh thu");
            var bindingCode = serviceChanged ? await BindingCodeOfAsync(service.Id, ct) : old.BindingCode;
            if (serviceChanged && FolioRules.RouteMessage(bindingCode, service.IsDiscountTrans) is { } route)
                return Stop(FolioRules.CodeServiceRoute, route);
            if (type.RequireRoom && m.UseReservationRoomId is null)
                return StopAt(nameof(m.UseReservationRoomId), FolioRules.MsgRoomRequired);
            if (FolioRules.Clean(m.PaymentRef) is not null)
                return StopAt(nameof(m.PaymentRef), FolioRules.MsgPaymentRefRevenue);

            // Dịch vụ không đổi ⇒ chép snapshot thuế, phí, IsNET từ giao dịch cũ (R-08-04-33); đổi dịch vụ ⇒ lấy theo dịch vụ mới (giá niêm yết hiện hành).
            var taxRate = serviceChanged ? service.TaxRate : old.TaxRate;
            var serviceRate = serviceChanged ? service.ServiceCharge : old.ServiceRate;
            var isNet = serviceChanged ? service.IsNET : old.IsNET;
            var listPrice = serviceChanged ? service.Price : old.Price;
            var price = service.IsAllowEditPrice && m.Price is { } typed ? typed : listPrice;
            decimal quantity;
            if (service.BillType == EBillType.BillItems)
            {
                var built = await BuildItemsAsync(service, m.Products, maxQuantity, ct);
                if (built.Error is { } itemError)
                    return StopAt(nameof(m.Products), itemError);
                items = built.Items;
                quantity = 1;
                price = built.Items!.Sum(x => x.Total);
            }
            else
            {
                quantity = m.Quantity ?? old.Quantity;
                if (quantity > maxQuantity)
                    return StopAt(nameof(m.Quantity), $"Số lượng vượt giới hạn {FolioRules.Num(maxQuantity)}");
            }

            // Fail-closed (review đợt 2): giao dịch cũ CÓ chiết khấu mà lệnh không gửi cả hai trường ⇒ KHÔNG mặc định 0 (sẽ lặng lẽ mất chiết khấu); hộp phải gửi đủ giá trị cuối (R-08-04-32).
            if (m.DiscountRate is null && m.DiscountPrice is null && (old.TotalDiscount != 0 || (old.DiscountRate ?? 0) != 0 || (old.DiscountPrice ?? 0) != 0))
                return Stop(FolioRules.CodeErrInput, FolioRules.MsgReplaceDiscountMissing);
            var discountRate = m.DiscountRate ?? 0;
            var discountPrice = m.DiscountPrice ?? 0;
            var gross = FolioMath.Round(price * quantity);
            if (discountPrice > Math.Abs(gross))
                return StopAt(nameof(m.DiscountPrice), "Chiết khấu theo số tiền không được vượt Giá × Số lượng");
            var amounts = FolioMath.Compute(price, quantity, discountRate, discountPrice, taxRate, serviceRate, isNet);
            if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
                return StopAt(nameof(m.Quantity), FolioRules.MsgTotalLimit);

            row = NewRevenue(ctx, service, bindingCode, useRoom, m.FolioReservationRoomId, page, price, quantity, discountRate, discountPrice, amounts, note, date, (byte)service.BillType);
            row.TaxRate = taxRate;
            row.ServiceRate = serviceRate;
            row.IsNET = isNet;
            row.IsDiscountTrans = serviceChanged ? service.IsDiscountTrans : old.IsDiscountTrans;
            row.ServiceName = serviceChanged ? service.Name.Trim() : old.ServiceName;
        }
        else
        {
            var kind = old.PaymentKind!.Value;   // KHÔNG đổi loại giao dịch (R-08-04-32)
            var serviceKind = (byte)(type.PaymentKind ?? EServiceTypePaymentKind.Payment);
            if (type.Nature != EServiceTypeNature.Payment || serviceKind != kind)
                return Stop(FolioRules.CodeBindingMissing, FolioRules.MsgNoPaymentService(kind));
            var amount = m.Amount ?? Math.Abs(old.Total);
            var signed = kind == KindRefund ? amount : -amount;

            // Mã tham chiếu (R-08-04-41): chỉ kiểm cờ khi ĐỔI dịch vụ hoặc ĐỔI mã so với giao dịch cũ.
            var paymentRef = FolioRules.Clean(m.PaymentRef);
            if ((serviceChanged || paymentRef != old.PaymentRef) && service.RequirePaymentRef && paymentRef is null)
                return StopAt(nameof(m.PaymentRef), FolioRules.MsgPaymentRefRequired);

            // Trần Refund theo BILL đích tính NHƯ THỂ giao dịch cũ đã huỷ (R-08-04-38).
            var targetBalance = BillBalance(bills, m.FolioReservationRoomId, page);
            if (old.Page != FolioRules.CancelledPage && old.FolioReservationRoomId == m.FolioReservationRoomId && old.Page == page)
                targetBalance -= old.Total;
            if (kind == KindRefund && targetBalance + signed > 0)
                return Stop(FolioRules.CodeRefundCap, $"Hoàn tiền vượt số khách đang thừa {FolioRules.FormatMoney(Math.Max(-targetBalance, 0))}");

            row = NewPaymentRow(ctx, service, kind, newCash, m.FolioReservationRoomId, page, signed, paymentRef, note, date, shift.ShiftId);
            if (!serviceChanged)
            {
                row.ServiceName = old.ServiceName;
                row.IsNET = old.IsNET;
            }
        }

        row.ReferentId = old.Id;
        row.ReferentType = ReferentReplace;

        var changes = ReplaceChanges(old, row, items, await _items.GetAllAsync(x => x.TransactionId == old.Id, ct), bills);
        if (changes.Count == 0)
            return Stop(FolioRules.CodeNoChange, FolioRules.MsgReplaceNoChange);

        // ── Ghi (mọi kiểm đã xong): đảo dấu giao dịch cũ như K16, rồi giao dịch mới ──
        var reason = FolioRules.Clean(m.Reason)!;
        var oldItems = old.BillType == (byte)EBillType.BillItems ? await _items.GetAllAsync(x => x.TransactionId == old.Id, ct) : [];
        await LockStockProductsAsync([old.Id], items?.Select(x => x.ProductId), timeout, ct);   // K59 (R-12-05-19): hợp sản phẩm giao dịch cũ + mới, MỘT lần, TRƯỚC lần ghi đầu
        var reversal = NewReversal(old, reason, date, old.Nature == 1 ? shift.ShiftId : null, hasRealCash: true);
        var counters = oldItems.Select(x => new TransactionItem
        {
            HotelId = x.HotelId, ProductId = x.ProductId, ProductName = x.ProductName, WarehouseId = x.WarehouseId,
            Quantity = -x.Quantity, Price = x.Price, Total = -x.Total, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        }).ToList();
        await InsertAsync(reversal, counters, ct);

        var before = (old.Page, old.ReferentId, old.ReferentType);
        old.Page = FolioRules.CancelledPage;
        if (old.ReferentType != ReferentReplace)
        {
            old.ReferentId = reversal.Id;
            old.ReferentType = ReferentCancel;
        }

        await _transactions.SaveChangesAsync(ct);
        await InsertAsync(row, items, ct);

        await LogAsync("Transaction", old.Id, "ReplaceTransaction",
        [
            $"Page: {before.Page} → {old.Page}",
            $"ReferentId: {ChangeLogTextNumber(before.ReferentId)} → {ChangeLogTextNumber(old.ReferentId)}",
            $"ReferentType: {ChangeLogTextNumber(before.ReferentType)} → {ChangeLogTextNumber(old.ReferentType)}",
            $"Giao dịch đảo dấu {reversal.Id}: {FolioRules.FormatMoney(reversal.Total)}, HasRealCash 1, lý do: {ChangeLogText.Quote(reason)}",
        ]);
        await LogAsync("Transaction", row.Id, "ReplaceTransaction", [$"Thay thế giao dịch {old.Id}, lý do: {ChangeLogText.Quote(reason)}", .. changes]);

        var after = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(requestId, [reversal, row], BillBalance(after, row.FolioReservationRoomId, row.Page), date, [], ct, [old.Id], row.Id);
    }

    /// <summary>Danh sách thay đổi giữa giao dịch cũ và mới theo R-08-04-35 (mỗi dòng một thay đổi, số tiền có dấu phẩy nghìn); rỗng ⇒ <c>NO_CHANGE</c>. Ghi chú và mã tham chiếu chỉ ghi «đã đổi» (chữ nhân viên nhập).</summary>
    private static List<string> ReplaceChanges(Transaction old, Transaction row, List<TransactionItem>? newItems, List<TransactionItem> oldItems, IReadOnlyList<FolioBillTotal> bills)
    {
        var lines = new List<string>();
        if (old.ServiceId != row.ServiceId)
            lines.Add($"Dịch vụ: {ChangeLogText.Quote(old.ServiceName)} sang {ChangeLogText.Quote(row.ServiceName)}");
        if (old.UseReservationRoomId != row.UseReservationRoomId)
            lines.Add($"Phòng phát sinh: {ChangeLogTextNumber(old.UseReservationRoomId)} sang {ChangeLogTextNumber(row.UseReservationRoomId)}");
        if (old.Nature == 0 && old.BillType == 0 && old.Quantity != row.Quantity)
            lines.Add($"Số lượng: {FolioRules.Num(old.Quantity)} sang {FolioRules.Num(row.Quantity)}");
        if (old.Nature == 0 && old.BillType == 0 && old.Price != row.Price)
            lines.Add($"Giá: {FolioRules.FormatMoney(old.Price)} sang {FolioRules.FormatMoney(row.Price)}");
        if (old.Nature == 0 && ((old.DiscountRate ?? 0) != (row.DiscountRate ?? 0) || (old.DiscountPrice ?? 0) != (row.DiscountPrice ?? 0)))
            lines.Add($"Chiết khấu: {FolioRules.Num(old.DiscountRate ?? 0)}% / {FolioRules.FormatMoney(old.DiscountPrice ?? 0)} sang {FolioRules.Num(row.DiscountRate ?? 0)}% / {FolioRules.FormatMoney(row.DiscountPrice ?? 0)}");
        if (old.BillType == (byte)EBillType.BillItems || newItems is not null)
        {
            var left = oldItems.GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => (Quantity: g.Sum(x => x.Quantity), Price: g.First().Price));
            var right = (newItems ?? []).GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => (Quantity: g.Sum(x => x.Quantity), Price: g.First().Price));
            foreach (var productId in left.Keys.Union(right.Keys).Order())
            {
                var was = left.GetValueOrDefault(productId);
                var now = right.GetValueOrDefault(productId);
                if (was != now)
                    lines.Add($"Sản phẩm {productId}: {FolioRules.Num(was.Quantity)} × {FolioRules.FormatMoney(was.Price)} sang {FolioRules.Num(now.Quantity)} × {FolioRules.FormatMoney(now.Price)}");
            }
        }

        if (old.Nature == 1 && old.Total != row.Total)
            lines.Add($"Số tiền: {FolioRules.FormatMoney(Math.Abs(old.Total))} sang {FolioRules.FormatMoney(Math.Abs(row.Total))}");
        if ((FolioRules.Clean(old.Note)) != FolioRules.Clean(row.Note))
            lines.Add("Ghi chú: đã đổi");
        if (old.Nature == 1 && FolioRules.Clean(old.PaymentRef) != FolioRules.Clean(row.PaymentRef))
            lines.Add("Mã tham chiếu: đã đổi");
        if (old.FolioReservationRoomId != row.FolioReservationRoomId || old.Page != row.Page)
            lines.Add($"Bill: Folio {FolioRules.FolioName(old.FolioReservationRoomId)} trang {old.Page} sang Folio {FolioRules.FolioName(row.FolioReservationRoomId)} trang {row.Page}");
        if (lines.Count > 0 && old.Total != row.Total)
            lines.Add($"Tổng: {FolioRules.FormatMoney(old.Total)} sang {FolioRules.FormatMoney(row.Total)} ({(row.Total - old.Total >= 0 ? "+" : string.Empty)}{FolioRules.FormatMoney(row.Total - old.Total)})");
        return lines;
    }
}
