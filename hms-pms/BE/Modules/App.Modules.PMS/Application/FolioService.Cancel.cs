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
    /// [Rule] K16 (R-08-04-4…25, TX-07): tra <c>RequestId</c> → kiểm đầu vào (1..200 giao dịch, lý do) → khoá <c>TimeSystem</c> chia sẻ → <c>ExpectedDate</c> → khoá <c>Reservation</c> (ĐỘC QUYỀN khi có Refund / <c>COMPENSATION</c> trong lệnh hoặc đơn đang có đền bù hiệu lực — R-08-04-45) → <c>Shift</c> chia sẻ của người huỷ → giao dịch gốc độc quyền theo <c>Id</c> tăng dần
    /// → GATE-07 cho TỪNG giao dịch (một giao dịch vướng ⇒ từ chối CẢ lệnh) → ghi giao dịch ĐẢO DẤU (<c>Page</c> 100, <c>ReferentType</c> CreateCancel, <c>ShiftId</c> = ca MỞ của người huỷ cho giao dịch tiền mặt) + dòng sản phẩm đối trừ → đổi ĐÚNG ba cột của gốc (<c>Page</c> 100, <c>ReferentId</c>, <c>ReferentType</c> Cancel;
    /// gốc là giao dịch thay thế chỉ đổi <c>Page</c>) → nhật ký → <c>CommandRequest</c>. Dòng đảo dấu của giao dịch tiền mặt thuộc ca của NGƯỜI HUỶ nên số của ca đã đóng không đổi (R-10-02-19). GATE-07 phần hoá đơn MOD-09 qua IFolioInvoiceLockGate (#35, R-09-06-44). Phân bổ phiếu thu công nợ (R-08-11-39, #32) và công nợ đối tác sau huỷ không âm (R-08-11-54, R-08-04-46, Folio #86) kiểm dưới khoá giao dịch gốc, trước kiểm hoá đơn. Bỏ qua (đợt 1): EV-06.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> CancelTransaction(CancelFolioTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateCancel(model), timeout => RunCancelAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateCancel(CancelFolioTransactionCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        var ids = m.TransactionIds?.Distinct().ToList() ?? [];
        if (ids.Count == 0)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), FolioRules.MsgCancelNoSelection);
        if (ids.Count > FolioRules.MaxCancelCount)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), $"Một lệnh huỷ tối đa {FolioRules.MaxCancelCount} giao dịch, bạn đã chọn {ids.Count}");
        if (CheckReason(m.Reason, FolioRules.MsgReasonRequired, FolioRules.MsgReasonTooLong) is { } reason)
            return RejectField<FolioPostResultDTO>(nameof(m.Reason), reason);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunCancelAsync(CancelFolioTransactionCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var ids = m.TransactionIds!.Distinct().Order().ToList();

        // Khoá Reservation ĐỘC QUYỀN ngay từ đầu khi có giao dịch Refund / COMPENSATION (đổi số dư bill đang kiểm trần) HOẶC khi đơn đang có dòng đền bù hiệu lực (hai lệnh huỷ dịch vụ đồng thời, mỗi lệnh tự qua
        // kiểm COMPENSATION_OVER, vẫn có thể cộng lại làm đền bù lớn hơn dịch vụ — R-08-04-45) — kiểm SAU khi biết loại giao dịch cần đọc trước khoá: đọc không khoá chỉ để CHỌN kiểu khoá (R-08-04-24).
        foreach (var id in ids)
            await _transactions.RequireSameHotelAsync(id, ct);
        var preview = await _transactions.GetAllAsync(x => ids.Contains(x.Id), ct);
        var exclusive = preview.Any(x => x.PaymentKind == KindRefund || x.BindingCode == FolioRules.BindingCompensation)
            || await HasActiveCompensationAsync(m.ReservationId!.Value, ct);

        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        var flags = (m.RealCash ?? []).GroupBy(x => x.TransactionId).ToDictionary(g => g.Key, g => g.Last().HasRealCash);
        var needsCashShift = preview.Any(x => x.IsCash);
        var needsAnyShift = preview.Any(x => x.Nature == 1);
        var shift = needsAnyShift ? await ResolveShiftAsync(needsCashShift, timeout, ct) : (ShiftId: (int?)null, Error: ((string Code, string Message)?)null, StateChanged: false);
        if (shift.StateChanged)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (shift.Error is { } shiftError)
            return StopWith(shiftError);

        await _rowLock.LockTransactionsAsync(ids, timeout, ct);   // độc quyền theo Id tăng dần, SAU Shift (R-08-04-24)

        // Nạp LẠI có theo dõi DƯỚI khoá: thấy bản đã commit mới nhất.
        var roots = new List<Transaction>();
        foreach (var id in ids)
        {
            var root = await _transactions.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
            if (root is null || root.ReservationId != ctx.Reservation.Id)
                return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
            roots.Add(root);
        }

        if (roots.Select(x => (x.FolioReservationRoomId, x.Page)).Distinct().Count() > 1 && roots.All(x => x.Page != FolioRules.CancelledPage))
            return Stop("ADJUST_SOURCE_INVALID", FolioRules.MsgCancelOneBill);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var allIds = roots.Select(x => x.Id).ToList();
        var reversalsOfRoots = await _transactions.GetAllAsync(x => x.ReferentType == ReferentCreateCancel && x.ReferentId != null && allIds.Contains(x.ReferentId.Value), ct);
        var adjustments = await _transactions.GetAllAsync(x => x.ReferentType == ReferentEdit && x.ReferentId != null && allIds.Contains(x.ReferentId.Value) && x.Page != FolioRules.CancelledPage, ct);
        var shiftIds = roots.Where(x => x.IsCash && x.ShiftId != null).Select(x => x.ShiftId!.Value).Distinct().ToList();
        var sourceShifts = shiftIds.Count == 0 ? [] : (await _shifts.GetAllAsync(x => shiftIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);

        // ── GATE-07 cho TỪNG giao dịch: một giao dịch vướng ⇒ từ chối CẢ lệnh (R-08-04-5) ──
        var blocks = new List<(string Code, string Message)>();
        var blockedIds = new List<int>();
        foreach (var root in roots)
        {
            var block = CancelBlock(ctx, root, date, bills, reversalsOfRoots, adjustments);
            if (block is { } found)
            {
                blocks.Add((found.Code, $"Giao dịch {root.Id}: {found.Message}"));
                blockedIds.Add(root.Id);   // G4: trả mã giao dịch vướng để hộp huỷ đánh dấu đỏ (A-111 mục 6c)
            }
        }

        // ── R-08-11-39 (#32): Receivable GỐC đang được phân bổ bởi phiếu thu CHƯA đảo ⇒ từ chối CẢ lệnh; đọc DƯỚI khoá độc quyền giao dịch gốc (TX-07) nên đua với lập phiếu (TX-19 khoá cùng hàng) cho một kết quả ──
        var receivableIds = roots.Where(x => x.Nature == 1 && x.PaymentKind == KindReceivable).Select(x => x.Id).ToList();
        if (_allocationCheck is not null && receivableIds.Count > 0)
        {
            var allocated = await _allocationCheck.GetAllocatedAsync(receivableIds, ct);
            foreach (var id in receivableIds.Where(allocated.Contains).Where(x => !blockedIds.Contains(x)))
            {
                blocks.Add((PartnerReceiptRules.CodeReceivableAllocated, $"Giao dịch {id}: {PartnerReceiptRules.MsgReceivableAllocated}"));
                blockedIds.Add(id);
            }
        }

        // ── R-08-11-54 (dev 2026-12-23, mặc định «chặn», DEV CHỐT 2 của phiếu thu): huỷ Receivable mà công nợ đối tác SAU huỷ nhỏ hơn 0 (phiếu thu đã thu không phân bổ vào Receivable này) ⇒ từ chối CẢ lệnh; cùng công thức R-08-11-10, đọc DƯỚI khoá giao dịch gốc như khối R-08-11-39 ──
        if (_partnerDebtCheck is not null && receivableIds.Count > 0)
        {
            var negative = await _partnerDebtCheck.GetNegativeAfterCancelAsync(receivableIds.Where(x => !blockedIds.Contains(x)).ToList(), date, ct);
            foreach (var (id, debtAfter) in negative.OrderBy(x => x.Key))
            {
                blocks.Add((PartnerReceiptRules.CodeDebtNegativeAfterCancel, $"Giao dịch {id}: {PartnerReceiptRules.MsgDebtNegativeAfterCancel(debtAfter)}"));
                blockedIds.Add(id);
            }
        }

        // ── GATE-07 phần hoá đơn MOD-09 (F-09-06 R-09-06-44, #35): giao dịch nằm trong bill thuộc hoá đơn còn hiệu lực ⇒ Chặn; đọc DƯỚI khoá Reservation + Transaction đang giữ ──
        foreach (var invoiced in await InvoiceLockedTransactionsAsync(FolioInvoiceLockOperation.Cancel, roots.Where(x => !blockedIds.Contains(x.Id)), null, ct))
        {
            blocks.Add((invoiced.Code, invoiced.Message));
            if (invoiced.TransactionId is { } invoicedId)
                blockedIds.Add(invoicedId);
        }

        if (blocks.Count > 0)
            return StopBlocked(blocks[0].Code, string.Join("; ", blocks.Select(x => x.Message)), blockedIds);

        // Huỷ dịch vụ mà để lại đền bù lớn hơn tiền dịch vụ ⇒ bill âm, rút được tiền khách chưa trả (R-08-02-38): chặn, huỷ dòng đền bù trước hoặc huỷ cùng một lần.
        var effective = await CompensationRowsAsync(ctx.Reservation.Id, ct);
        if (CompensationAppearedUnderSharedLock(exclusive, effective))
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (FolioRules.FindCompensationOver(effective, effective.Where(x => !allIds.Contains(x.Id)).ToList()) is { } over)
            return StopBlocked(FolioRules.CodeCompensationOver, FolioRules.MsgCompensationOver(over.Service, over.Compensation), allIds);

        // ── Cờ tiền mặt thật (R-08-04-18, 19): chỉ false cho tiền mặt thuộc ca đã chốt số đếm ──
        var realCash = new Dictionary<int, bool>();
        foreach (var root in roots)
        {
            var closedShift = root.IsCash && root.ShiftId is { } sid && sourceShifts.TryGetValue(sid, out var source) && source.Status is EShiftStatus.Closed or EShiftStatus.PendingClose;
            var wanted = flags.GetValueOrDefault(root.Id, true);
            if (!wanted && !closedShift)
                return Stop("HASREALCASH_INVALID", FolioRules.MsgAllocatedHasRealCash);
            realCash[root.Id] = wanted;
        }

        if (flags.Keys.Any(x => !allIds.Contains(x) && !flags[x]))
            return Stop("HASREALCASH_INVALID", FolioRules.MsgAllocatedHasRealCash);

        var reason = FolioRules.Clean(m.Reason)!;
        await LockStockProductsAsync(roots.Select(x => x.Id).ToList(), null, timeout, ct);   // K59 (A-118, R-12-05-16): hợp sản phẩm của MỌI gốc, SAU khoá Transaction, TRƯỚC lần ghi đầu
        var reversals = new List<Transaction>();
        var billPage = roots[0].Page;   // trang gốc của bill TRƯỚC khi đổi sang trang 100
        var delta = 0m;
        foreach (var root in roots)
        {
            var itemList = root.BillType == (byte)EBillType.BillItems ? await _items.GetAllAsync(x => x.TransactionId == root.Id, ct) : [];
            var reversal = NewReversal(root, reason, date, root.Nature == 1 ? shift.ShiftId : null, realCash[root.Id]);
            var counters = itemList.Select(x => new TransactionItem
            {
                HotelId = x.HotelId, ProductId = x.ProductId, ProductName = x.ProductName, WarehouseId = x.WarehouseId,
                Quantity = -x.Quantity, Price = x.Price, Total = -x.Total, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
            }).ToList();
            await InsertAsync(reversal, counters, ct);

            // Gốc đổi ĐÚNG ba cột (R-08-04-14, R-08-04-44); gốc là giao dịch thay thế chỉ đổi Page.
            var before = (root.Page, root.ReferentId, root.ReferentType);
            root.Page = FolioRules.CancelledPage;
            if (root.ReferentType != ReferentReplace)
            {
                root.ReferentId = reversal.Id;
                root.ReferentType = ReferentCancel;
            }

            await _transactions.SaveChangesAsync(ct);
            reversals.Add(reversal);
            delta += reversal.Total;
            await LogAsync("Transaction", root.Id, "CancelTransaction",
            [
                $"Page: {before.Page} → {root.Page}",
                $"ReferentId: {ChangeLogTextNumber(before.ReferentId)} → {ChangeLogTextNumber(root.ReferentId)}",
                $"ReferentType: {ChangeLogTextNumber(before.ReferentType)} → {ChangeLogTextNumber(root.ReferentType)}",
                $"Giao dịch đảo dấu {reversal.Id}: {FolioRules.FormatMoney(reversal.Total)}, HasRealCash {(reversal.HasRealCash ? "1" : "0")}, lý do: {ChangeLogText.Quote(reason)}",
            ]);
        }

        var first = roots[0];
        var after = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(requestId, reversals, BillBalance(after, first.FolioReservationRoomId, billPage), date, [], ct, roots.Select(x => x.Id).ToList());
    }

    /// <summary>GATE-07 phần của MOD-08 cho MỘT giao dịch (R-08-04-6…12): chưa huỷ, đúng ngày hệ thống, Folio chưa đóng sổ (trừ <c>CANCEL_FEE</c> của phòng-đơn Cancel / NoShow cùng ngày), không còn dòng điều chỉnh hiệu lực. Bỏ qua: hoá đơn MOD-09 (#34). Phân bổ phiếu thu #32 (R-08-11-39) kiểm ở <c>RunCancelAsync</c> ngay sau vòng này (cần đọc CSDL qua <c>IPartnerReceiptAllocationCheck</c>).</summary>
    private (string Code, string Message)? CancelBlock(FolioContext ctx, Transaction root, DateTime date, IReadOnlyList<FolioBillTotal> bills, List<Transaction> reversals, List<Transaction> adjustments)
    {
        if (root.Page == FolioRules.CancelledPage || reversals.Any(x => x.ReferentId == root.Id) || root.ReferentType == ReferentCreateCancel)
            return ("ALREADY_CANCELLED", FolioRules.MsgCancelledAlready);

        if (root.DateSystem.Date != date.Date)
        {
            var bonus = root.IsDiscountTrans || root.BindingCode == FolioRules.BindingCompensation;
            return ("DAY_CLOSED", bonus
                ? $"Hủy thất bại, giao dịch thuộc ngày {FolioRules.FormatDate(root.DateSystem)} đã đóng sổ, hãy ghi giao dịch bù ở ngày hôm nay"
                : $"Hủy thất bại, giao dịch thuộc ngày {FolioRules.FormatDate(root.DateSystem)} đã đóng sổ, hãy dùng Điều chỉnh sau Check-out hoặc sau đóng ngày");
        }

        if (IsFolioClosed(ctx, root.FolioReservationRoomId, bills) && !IsCancelFeeException(ctx, root, date))
            return (FolioRules.CodeFolioClosed, FolioRules.MsgCancelFolioClosed);

        if (adjustments.Any(x => x.ReferentId == root.Id))
            return ("HAS_ADJUSTMENT", FolioRules.MsgHasAdjustment);
        return null;
    }

    /// <summary>
    /// Ngoại lệ có tên duy nhất của Folio đóng sổ (R-08-01-38, R-08-04-8): giao dịch <c>CANCEL_FEE</c> của phòng-đơn Cancel hoặc NoShow có <c>StatusDateSystem</c> bằng ngày hệ thống.
    /// Phí ở Folio phòng: xét phòng CỦA FOLIO đó — huỷ phí không được làm lệch Folio đã đóng của phòng khác. Phí ở sổ quỹ chung (DC-17): xét phòng PHÁT SINH phí (<c>UseReservationRoomId</c>, cùng cách hoàn tác đếm phí).
    /// Dòng bổ sung sau đóng ngày (<c>PostMode</c> 1) không thuộc ngoại lệ.
    /// </summary>
    private static bool IsCancelFeeException(FolioContext ctx, Transaction root, DateTime date)
    {
        if (root.BindingCode != FolioRules.BindingCancelFee || root.PostMode == FolioRules.PostModeAdjustment
            || (root.FolioReservationRoomId ?? root.UseReservationRoomId) is not { } roomId)
            return false;
        var room = ctx.Rooms.FirstOrDefault(x => x.Id == roomId);
        return room is { Status: EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow } && room.StatusDateSystem is { } at && at.ToDateTime(TimeOnly.MinValue) == date.Date;
    }

    /// <summary>Giao dịch ĐẢO DẤU (R-08-04-13): số lượng và các thành phần tiền bằng số ÂM của gốc; giữ nguyên giá, thuế, phí, dịch vụ, snapshot, <c>DateSystem</c>, <c>PostMode</c>; <c>Page</c> 100; <c>ReferentId</c> = gốc, <c>ReferentType</c> CreateCancel; <c>PaymentRef</c> trống; <c>ShiftId</c> = ca MỞ của người huỷ.</summary>
    private Transaction NewReversal(Transaction root, string reason, DateTime date, int? shiftId, bool hasRealCash) => new()
    {
        HotelId = root.HotelId, ReservationId = root.ReservationId, UseReservationRoomId = root.UseReservationRoomId, FolioReservationRoomId = root.FolioReservationRoomId, RoomId = root.RoomId,
        ServiceId = root.ServiceId, ServiceName = root.ServiceName, BindingCode = root.BindingCode, IsDiscountTrans = root.IsDiscountTrans,
        Nature = root.Nature, PaymentKind = root.PaymentKind, IsCash = root.IsCash, BillType = root.BillType, Page = FolioRules.CancelledPage,
        Price = root.Price, Quantity = -root.Quantity, TaxRate = root.TaxRate, ServiceRate = root.ServiceRate, DiscountRate = root.DiscountRate, DiscountPrice = root.DiscountPrice,
        TotalDiscount = -root.TotalDiscount, TotalFirstTax = -root.TotalFirstTax, TotalService = -root.TotalService, TotalTax = -root.TotalTax, Total = -root.Total, IsNET = root.IsNET,
        ReferentId = root.Id, ReferentType = ReferentCreateCancel, DateSystem = root.DateSystem, ShiftId = shiftId, PaymentRef = null, PostMode = root.PostMode,
        HasRealCash = hasRealCash, ChargedToTime = root.ChargedToTime, TaxFormulaVersion = root.TaxFormulaVersion, Note = reason, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
    };

    private static string ChangeLogTextNumber(int? value) => value is { } v ? v.ToString() : ChangeLogText.Empty;

    private static string ChangeLogTextNumber(byte? value) => value is { } v ? v.ToString() : ChangeLogText.Empty;
}
