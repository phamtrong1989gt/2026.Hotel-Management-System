using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-05-27…36: tra <c>RequestId</c> → kiểm đầu vào → khoá như lệnh Chuyển (Reservation độc quyền → giao dịch gốc) → chỉ chia phiếu Thanh toán / Đặt cọc hiệu lực, chưa điều chỉnh, tổng phần ≤ số tiền
    /// → Folio nguồn / đích chưa đóng sổ, trang hợp lệ, hoá đơn MOD-09 → kiểm DẤU bill nguồn theo đúng thứ tự <c>Id</c> sau khi chia → tiền thật đã thu của bill không âm thêm (A-235) → ghi: gốc sang trang 100 (<c>ReferentType</c> Split) + MỘT dòng đảo (Split) +
    /// các phần (và phần còn lại ở bill cũ) giữ ngày, ca, hình thức, mã tham chiếu của gốc (<c>ReferentType</c> Replace, <c>PostMode</c> Split) → tổng <c>Balance</c> đơn không đổi → nhật ký → <c>CommandRequest</c>.
    /// Sổ chỉ ghi thêm: không sửa số tiền của dòng nào. [Side-effect] INSERT / UPDATE <c>Transaction</c>, <c>adm.Log</c>, <c>CommandRequest</c>. Không đòi ca mở: không có tiền vào / ra.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> SplitPayment(SplitFolioPaymentCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateSplit(model), timeout => RunSplitAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateSplit(SplitFolioPaymentCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (m.TransactionId is not > 0)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionId), FolioRules.MsgSplitNoSource);
        var parts = m.Parts ?? [];
        if (parts.Count == 0)
            return RejectField<FolioPostResultDTO>(nameof(m.Parts), FolioRules.MsgSplitNoParts);
        if (parts.Count > FolioRules.MaxSplitParts)
            return RejectField<FolioPostResultDTO>(nameof(m.Parts), FolioRules.MsgSplitTooMany);
        if (parts.Any(x => x is null || x.Amount <= 0 || x.Amount != decimal.Truncate(x.Amount)))
            return RejectField<FolioPostResultDTO>(nameof(m.Parts), FolioRules.MsgSplitAmount);
        if (parts.Any(x => x.FolioKey < 0 || x.UseRoomKey < 0) || parts.Select(x => (x.FolioKey, x.Page, x.UseRoomKey)).Distinct().Count() != parts.Count)
            return RejectField<FolioPostResultDTO>(nameof(m.Parts), FolioRules.MsgSplitDuplicate);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunSplitAsync(SplitFolioPaymentCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var id = m.TransactionId!.Value;
        var parts = m.Parts!;

        // H1: phiếu / phòng đích của khách sạn khác (hoặc không có) ⇒ «Dữ liệu không tồn tại», TRƯỚC khoá.
        await _transactions.RequireSameHotelAsync(id, ct);
        foreach (var roomKey in parts.Where(x => x.FolioKey > 0).Select(x => x.FolioKey).Concat(parts.Where(x => x.UseRoomKey > 0).Select(x => x.UseRoomKey!.Value)).Distinct())
            await _reservationRooms.RequireSameHotelAsync(roomKey, ct);

        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;
        await _rowLock.LockTransactionsAsync([id], timeout, ct);

        var root = await _transactions.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
        if (root is null || root.ReservationId != ctx.Reservation.Id)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (m.ExpectedFolioKey is { } expectedFolio && (expectedFolio == 0 ? null : expectedFolio) != root.FolioReservationRoomId)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (m.ExpectedPage is { } expectedPage && expectedPage != root.Page)
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);

        // ── Chỉ phiếu Thanh toán / Đặt cọc còn nguyên hiệu lực ──
        if (root.Nature != 1 || (root.PaymentKind ?? KindPayment) is not (KindPayment or KindDeposit))
            return StopBlocked(FolioRules.CodeNotEffective, FolioRules.MsgSplitKind, [id]);
        if (root.Page == FolioRules.CancelledPage || root.Total >= 0 || root.ReferentType is { } referent && referent != ReferentReplace)
            return StopBlocked(FolioRules.CodeNotEffective, FolioRules.MsgSplitNotEffective, [id]);
        if (await _transactions.AnyAsync(x => x.ReferentId == id && x.Page != FolioRules.CancelledPage && (x.ReferentType == ReferentEdit || x.PostMode == PostModeAdjustment), ct))
            return StopBlocked(FolioRules.CodeAdjustedAfterClose, FolioRules.MsgSplitAdjusted, [id]);

        var amount = -root.Total;
        var moved = parts.Sum(x => x.Amount);
        if (moved > amount)
            return StopAt(nameof(m.Parts), FolioRules.MsgSplitOver(amount));

        // ── Bill đích ──
        var source = (Folio: root.FolioReservationRoomId, Page: root.Page);
        var targets = parts.Select(x => (Folio: x.FolioKey == 0 ? (int?)null : x.FolioKey, x.Page, x.Amount, x.UseRoomKey)).ToList();
        var (maxPage, _) = await LimitsAsync(ct);
        if (targets.Any(x => x.Page < 1 || x.Page > maxPage || x.Page == FolioRules.CancelledPage))
            return Stop(FolioRules.CodePageInvalid, FolioRules.MsgPageTargetInvalid);
        // Phần ở NGAY bill đang giữ phiếu chỉ có nghĩa khi gắn phòng (R-08-05-38): tiền không đổi chỗ, chỉ đổi phòng được tính.
        if (targets.Any(x => (x.Folio == source.Folio && x.Page == source.Page && x.UseRoomKey is not > 0) || (x.Folio is { } roomId && ctx.Rooms.All(r => r.Id != roomId))
                || (x.UseRoomKey is { } use && use > 0 && ctx.Rooms.All(r => r.Id != use))))
            return Stop(FolioRules.CodeFolioInvalid, FolioRules.MsgFolioTargetInvalid);
        // Trùng đích tính theo PHÒNG THỰC TẾ được tính (khớp lúc ghi): (5, 1, trống) và (5, 1, 5) cùng là phòng 5 ở bill (5, 1) ⇒ hai dòng trùng đích; «0» = không gắn phòng là dòng khác. Kiểm thô ở ValidateSplit chỉ bắt trùng nguyên văn.
        if (targets.Select(x => (x.Folio, x.Page, Use: SplitAttributedRoom(root, x.Folio, x.UseRoomKey))).Distinct().Count() != targets.Count)
            return StopAt(nameof(m.Parts), FolioRules.MsgSplitDuplicate);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        foreach (var folio in targets.Select(x => x.Folio).Prepend(source.Folio).Distinct())
        {
            if (!IsFolioClosed(ctx, folio, bills))
                continue;
            var room = folio is { } rid ? ctx.Rooms.FirstOrDefault(x => x.Id == rid) : null;
            return StopBlocked(FolioRules.CodeFolioClosed,
                room is null ? "Cập nhật thất bại, đơn đã Checked out, Cancelled hoặc No-show" : $"Cập nhật thất bại, trạng thái phòng {FolioRules.RoomStateLabel(room.Status)} không thể cập nhật", [id]);
        }

        // Hoá đơn còn hiệu lực ở bill nguồn hoặc bill đích ⇒ Chặn (cùng cổng với lệnh Chuyển).
        foreach (var target in targets.Select(x => (x.Folio, x.Page)).Distinct())
        {
            var operation = target.Folio == source.Folio ? FolioInvoiceLockOperation.MovePage : FolioInvoiceLockOperation.MoveFolio;
            var locked = await InvoiceLockedTransactionsAsync(operation, [root], new FolioInvoiceBill(ctx.Reservation.Id, target.Folio, target.Page), ct);
            if (locked.Count > 0)
                return StopBlocked(locked[0].Code, string.Join("; ", locked.Select(x => x.Message).Distinct()), [id]);
        }

        // ── Các dòng sẽ ghi: phần chuyển đi + phần còn lại ở bill cũ ──
        var pieces = targets.ToList();
        if (amount - moved > 0)
            pieces.Add((source.Folio, source.Page, amount - moved, null));

        // Điều kiện dấu tính theo ĐÚNG thứ tự Id sau khi ghi (dòng mới đứng sau mọi dòng cũ) — để lệnh Chuyển / Huỷ về sau không vướng.
        var effective = await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id && x.Page != FolioRules.CancelledPage && x.Id != id, null,
            x => new MoveRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total, x.Nature, x.PaymentKind, x.BindingCode), ct);
        // Phần ở lại bill cũ chỉ đổi phòng được tính (tiền của bill không đổi) ⇒ xét ở đúng vị trí của phiếu gốc.
        var signRows = effective.Select(x => new FolioRules.FolioSignRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total, IsRefund(x), x.BindingCode == FolioRules.BindingCompensation))
            .Concat(pieces.Select((x, i) => new FolioRules.FolioSignRow(x.Folio == source.Folio && x.Page == source.Page ? id : int.MaxValue - pieces.Count + i, x.Folio, x.Page, -x.Amount, false, false)))
            .ToList();
        if (FolioRules.FindSignViolation(signRows, pieces.Select(x => (x.Folio, x.Page)).Append(source)) is { } violation)
            return StopBlocked(FolioRules.CodeSignRule, FolioRules.MsgSplitSign, [violation.TransactionId]);

        // Điều kiện (c), A-235: TRƯỚC lệnh còn phiếu gốc ở bill cũ; SAU lệnh phiếu gốc ra, các phần vào (giữ Nature / PaymentKind của gốc).
        var cashBefore = effective.Select(CashRow).Append(new FolioCashRow(id, source.Folio, source.Page, root.Nature, root.PaymentKind, root.Total));
        var cashAfter = effective.Select(CashRow).Concat(pieces.Select(x => new FolioCashRow(0, x.Folio, x.Page, root.Nature, root.PaymentKind, -x.Amount)));
        if (FolioRules.FindCashNegative(cashBefore, cashAfter, pieces.Select(x => (x.Folio, x.Page)).Append(source)) is { } cash)
            return StopBlocked(FolioRules.CodeSignRule, FolioRules.MsgSplitCashNegative(cash.FolioReservationRoomId, cash.Page, cash.CashNet, ctx.Names), [id]);

        // ── Ghi: sổ chỉ ghi thêm ──
        var before = bills.Sum(x => x.Total);
        var reversal = NewSplitReversal(root);
        await InsertAsync(reversal, null, ct);

        var created = new List<Transaction>();
        foreach (var piece in pieces)
        {
            var row = NewSplitPart(ctx, root, piece.Folio, piece.Page, piece.Amount);
            if (piece.UseRoomKey is { } useKey)
                Attribute(row, useKey == 0 ? null : ctx.Rooms.First(x => x.Id == useKey));
            await InsertAsync(row, null, ct);
            created.Add(row);
        }

        var old = (root.Page, root.ReferentId, root.ReferentType);
        root.Page = FolioRules.CancelledPage;
        root.ReferentId = reversal.Id;
        root.ReferentType = FolioRules.ReferentSplit;
        await _transactions.SaveChangesAsync(ct);

        var lines = new List<string>
        {
            $"Trang: {old.Page} → {root.Page} {PmsText.PlaceMark("page", old.Page)}",
            $"Giao dịch gốc: {ChangeLogTextNumber(old.ReferentId)} → {ChangeLogTextNumber(root.ReferentId)}",
            $"Loại liên kết: {PmsText.ReferentType(old.ReferentType)} → {PmsText.ReferentType(root.ReferentType)}",
        };
        lines.AddRange(created.Select(x => $"Chia thành giao dịch {x.Id} ({ctx.Names.Folio(x.FolioReservationRoomId)}, trang {x.Page}): {FolioRules.FormatMoney(-x.Total)}"
            + (x.UseReservationRoomId is { } use ? $", tính cho {ctx.Names.Room(use)}" : string.Empty)));
        await LogAsync("Transaction", root.Id, "SplitPayment", lines);

        var after = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        if (after.Sum(x => x.Total) != before)
            throw new FolioAbortException(FolioRules.CodeBalanceMismatch, FolioRules.MsgMoveBalanceMismatch);

        return await FinishAsync(requestId, created, BillBalance(after, source.Folio, source.Page), date, [], ct, [id]);
    }

    /// <summary>
    /// Phòng-đơn thực tế được TÍNH của một phần, đúng như lúc ghi (<see cref="NewSplitPart"/> rồi <c>Attribute</c>): <paramref name="useKey"/> &gt; 0 = phòng đó; 0 = không gắn phòng (null);
    /// trống = theo Folio đích (cùng Folio với phiếu gốc thì giữ phòng của phiếu, khác Folio thì chính phòng của Folio đó, sổ quỹ chung thì không gắn).
    /// </summary>
    private static int? SplitAttributedRoom(Transaction root, int? folio, int? useKey)
        => useKey is { } key
            ? (key == 0 ? null : key)
            : folio == root.FolioReservationRoomId ? root.UseReservationRoomId : folio;

    /// <summary>Dòng đảo của phiếu bị chia: đối số mọi thành phần tiền, giữ ngày, ca, mã tham chiếu bỏ trống; <c>Page</c> 100, <c>ReferentType</c> Split, <c>PostMode</c> Split.</summary>
    private Transaction NewSplitReversal(Transaction root)
    {
        var row = NewReversal(root, FolioRules.NoteSplit, root.DateSystem, root.ShiftId, root.HasRealCash);
        row.ReferentType = FolioRules.ReferentSplit;
        row.PostMode = FolioRules.PostModeSplit;
        return row;
    }

    /// <summary>Một phần của phiếu bị chia: chép dịch vụ, hình thức, ngày, ca, mã tham chiếu, ghi chú của gốc; chỉ số tiền, Folio, trang là mới. Người ghi / giờ ghi là người chia, lúc chia.</summary>
    private Transaction NewSplitPart(FolioContext ctx, Transaction root, int? folioRoomId, int page, decimal amount)
    {
        var sameFolio = folioRoomId == root.FolioReservationRoomId;
        var folioRoom = folioRoomId is { } fid ? ctx.Rooms.First(x => x.Id == fid) : null;
        return new Transaction
        {
            HotelId = root.HotelId, ReservationId = root.ReservationId,
            UseReservationRoomId = sameFolio ? root.UseReservationRoomId : folioRoom?.Id, FolioReservationRoomId = folioRoomId, RoomId = sameFolio ? root.RoomId : folioRoom?.RoomId,
            ServiceId = root.ServiceId, ServiceName = root.ServiceName, BindingCode = root.BindingCode, IsDiscountTrans = false,
            Nature = root.Nature, PaymentKind = root.PaymentKind, IsCash = root.IsCash, BillType = root.BillType, Page = page,
            Price = -amount, Quantity = 1, TaxRate = 0, ServiceRate = 0, DiscountRate = 0, DiscountPrice = 0, TotalDiscount = 0,
            TotalFirstTax = -amount, TotalService = 0, TotalTax = 0, Total = -amount, IsNET = root.IsNET,
            ReferentId = root.Id, ReferentType = ReferentReplace, DateSystem = root.DateSystem, ShiftId = root.ShiftId, PaymentRef = root.PaymentRef, PostMode = FolioRules.PostModeSplit,
            HasRealCash = root.HasRealCash, TaxFormulaVersion = root.TaxFormulaVersion, Note = root.Note, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        };
    }
}
