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
    private const string ModeMovePage = "page";
    private const string ModeMoveFolio = "folio";
    private const byte PostModeAdjustment = 1;

    /// <summary>Cột hẹp của giao dịch hiệu lực để kiểm dấu bill và tổng Balance sau chuyển.</summary>
    private sealed record MoveRow(int Id, int? FolioReservationRoomId, int Page, decimal Total, byte Nature, byte? PaymentKind, string? BindingCode);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K17 (R-08-05-1…26, TX-07): tra <c>RequestId</c> → kiểm đầu vào (1..200 giao dịch, kiểu, trang / Folio đích, ghi chú) → khoá <c>TimeSystem</c> chia sẻ → <c>ExpectedDate</c> → khoá <c>Reservation</c> ĐỘC QUYỀN (chặt hơn đặc tả — decisions #30) → giao dịch gốc độc quyền theo <c>Id</c> tăng dần
    /// → GATE-07 cho TỪNG giao dịch (hiệu lực, cùng bill nguồn, Folio nguồn / đích chưa đóng sổ, chưa điều chỉnh sau đóng, đủ dòng điều chỉnh đi kèm; một giao dịch vướng ⇒ từ chối CẢ lệnh) → kiểm DẤU mọi bill bị chạm (Refund không dương, đền bù không âm — theo <c>Id</c>) → tiền thật đã thu của bill bị chạm không âm thêm (A-235)
    /// → đổi vị trí <c>Page</c> / <c>FolioReservationRoomId</c>; chuyển Folio thì giao dịch THANH TOÁN (<c>Nature</c> 1) đổi luôn phòng được tính tiền (<c>UseReservationRoomId</c>, <c>RoomId</c> = phòng của Folio đích; sổ quỹ chung = trống — R-08-05-37)
    /// (mọi cột tiền, ca, ngày KHÔNG đổi, KHÔNG giao dịch mới) → kiểm tổng <c>Balance</c> của đơn trước = sau (lệch ⇒ ném để hoàn lại toàn bộ) → nhật ký → <c>CommandRequest</c>.
    /// GATE-07 phần hoá đơn MOD-09 qua IFolioInvoiceLockGate (#35, R-09-06-44). Bỏ qua (đợt 2): EV-07. [Side-effect] UPDATE <c>Transaction</c> (vị trí; phòng của phiếu thu), <c>adm.Log</c>, <c>CommandRequest</c>. Giao dịch tiền mặt GIỮ NGUYÊN <c>ShiftId</c> nên số tiền mặt của ca không đổi.
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> MoveTransaction(MoveFolioTransactionCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidateMove(model), timeout => RunMoveAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidateMove(MoveFolioTransactionCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        var ids = m.TransactionIds?.Distinct().ToList() ?? [];
        if (ids.Count == 0)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), FolioRules.MsgCancelNoSelection);
        if (ids.Count > FolioRules.MaxCancelCount)
            return RejectField<FolioPostResultDTO>(nameof(m.TransactionIds), FolioRules.MsgMoveLimit(ids.Count));
        var mode = m.Mode?.Trim().ToLowerInvariant();
        if (mode is not (ModeMovePage or ModeMoveFolio))
            return RejectField<FolioPostResultDTO>(nameof(m.Mode), "Kiểu chuyển không hợp lệ");
        if (m.Note is { } note && note.Trim().Length > FolioRules.ReasonMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.Note), FolioRules.MsgNoteTooLong);
        if (mode == ModeMovePage && m.TargetPage is null)
            return RejectField<FolioPostResultDTO>(nameof(m.TargetPage), FolioRules.MsgPageTargetInvalid);
        if (mode == ModeMoveFolio && m.TargetFolioKey is null or < 0)
            return RejectField<FolioPostResultDTO>(nameof(m.TargetFolioKey), FolioRules.MsgFolioTargetInvalid);
        return null;
    }

    private async Task<FolioAttempt<FolioPostResultDTO>> RunMoveAsync(MoveFolioTransactionCommand m, TimeSpan timeout, CancellationToken ct)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var ids = m.TransactionIds!.Distinct().Order().ToList();
        var moveFolio = m.Mode!.Trim().ToLowerInvariant() == ModeMoveFolio;

        // H1: giao dịch / Folio đích của khách sạn khác (hoặc không có) ⇒ HOTEL_MISMATCH «Dữ liệu không tồn tại», TRƯỚC khoá (R-08-05-1).
        foreach (var id in ids)
            await _transactions.RequireSameHotelAsync(id, ct);
        if (moveFolio && m.TargetFolioKey is > 0)
            await _reservationRooms.RequireSameHotelAsync(m.TargetFolioKey.Value, ct);

        // Khoá Reservation ĐỘC QUYỀN luôn (decisions #30): kiểm dấu bill đích đọc nhiều dòng — hai lệnh chuyển song song không được cùng vượt trần.
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;
        await _rowLock.LockTransactionsAsync(ids, timeout, ct);   // độc quyền theo Id tăng dần, SAU Reservation (R-08-05-20)

        var roots = new List<Transaction>();
        foreach (var id in ids)
        {
            var root = await _transactions.FirstOrDefaultAsync(x => x.Id == id, asNoTracking: false, cancellationToken: ct);
            if (root is null || root.ReservationId != ctx.Reservation.Id)
                return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
            roots.Add(root);
        }

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        var source = (Folio: roots[0].FolioReservationRoomId, Page: roots[0].Page);

        // R-08-05-19: trạng thái đã đổi giữa lúc mở hộp và lúc xác nhận (đã chuyển đi nơi khác) ⇒ ERR-STATE, lưu theo RequestId.
        // So TỪNG giao dịch (không chỉ giao dịch đầu): một giao dịch đã bị chuyển đi nơi khác lúc hộp mở ⇒ ERR-STATE chứ không rơi xuống thông báo «không cùng Folio và trang» (review đợt 2).
        if (m.ExpectedFolioKey is { } expectedFolio && roots.Any(x => (expectedFolio == 0 ? null : expectedFolio) != x.FolioReservationRoomId))
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);
        if (m.ExpectedPage is { } expectedPage && roots.Any(x => expectedPage != x.Page))
            return FolioAttempt<FolioPostResultDTO>.State(FolioRules.ReasonStateChanged, FolioRules.MsgStateFallback);

        // ── Đích ──
        var (maxPage, _) = await LimitsAsync(ct);
        int? targetFolio = source.Folio;
        var targetPage = m.TargetPage ?? source.Page;
        if (moveFolio)
        {
            targetFolio = m.TargetFolioKey == 0 ? null : m.TargetFolioKey;
            if (targetFolio == source.Folio || (targetFolio is { } roomId && ctx.Rooms.All(x => x.Id != roomId)))
                return Stop(FolioRules.CodeFolioInvalid, FolioRules.MsgFolioTargetInvalid);   // trùng nguồn hoặc thuộc đơn khác (INV-16)
        }

        if (targetPage < 1 || targetPage > maxPage || targetPage == FolioRules.CancelledPage || (!moveFolio && targetPage == source.Page))
            return Stop(FolioRules.CodePageInvalid, FolioRules.MsgPageTargetInvalid);

        // ── GATE-07 cho TỪNG giao dịch: một giao dịch vướng ⇒ từ chối CẢ lệnh (R-08-05-4) ──
        var blocks = new List<(string Code, string Message)>();
        var blockedIds = new HashSet<int>();
        void Block(int id, string code, string message)
        {
            blocks.Add((code, message));
            blockedIds.Add(id);
        }

        var allIds = roots.Select(x => x.Id).ToHashSet();
        var companions = await _transactions.GetAllAsync(x => x.ReferentId != null && allIds.Contains(x.ReferentId.Value), ct);
        var effectiveAdjustments = companions.Where(x => x.ReferentType == ReferentEdit && x.Page != FolioRules.CancelledPage && x.PostMode is null or 0).ToList();
        foreach (var root in roots)
        {
            if (root.Page == FolioRules.CancelledPage || root.ReferentType == ReferentCreateCancel || companions.Any(x => x.ReferentType == ReferentCreateCancel && x.ReferentId == root.Id))
                Block(root.Id, FolioRules.CodeNotEffective, $"Giao dịch {root.Id} đã huỷ hoặc không hiệu lực, không chuyển được");
            else if (root.FolioReservationRoomId != source.Folio || root.Page != source.Page)
                Block(root.Id, FolioRules.CodeNotEffective, $"Giao dịch {root.Id} không cùng Folio và trang với các giao dịch đã chọn");
            else if (companions.Any(x => x.PostMode == PostModeAdjustment && x.ReferentId == root.Id && x.Page != FolioRules.CancelledPage))
                Block(root.Id, FolioRules.CodeAdjustedAfterClose, FolioRules.MsgAdjustedAfterClose);

            // R-08-05-13: gốc và MỌI dòng điều chỉnh hiệu lực của nó đi cùng nhau; dòng điều chỉnh không đi một mình.
            if (root.ReferentType == ReferentEdit && root.ReferentId is { } parent && !allIds.Contains(parent))
                Block(root.Id, FolioRules.CodeAdjustmentPair, FolioRules.MsgAdjustmentPair(parent));
            if (effectiveAdjustments.Any(x => x.ReferentId == root.Id && !allIds.Contains(x.Id)))
                Block(root.Id, FolioRules.CodeAdjustmentPair, FolioRules.MsgAdjustmentPair(root.Id));
        }

        // Folio nguồn / đích đã đóng sổ (R-08-05-8). Bản đóng sổ của Folio phòng nói trạng thái phòng; sổ quỹ chung nói đơn đã ở trạng thái cuối.
        foreach (var folio in new[] { source.Folio, targetFolio }.Distinct())
        {
            if (!IsFolioClosed(ctx, folio, bills))
                continue;
            var room = folio is { } rid ? ctx.Rooms.FirstOrDefault(x => x.Id == rid) : null;
            var message = room is null ? "Cập nhật thất bại, đơn đã Checked out, Cancelled hoặc No-show" : $"Cập nhật thất bại, trạng thái phòng {FolioRules.RoomStateLabel(room.Status)} không thể cập nhật";
            Block(roots[0].Id, FolioRules.CodeFolioClosed, message);
        }

        // ── GATE-07 phần hoá đơn MOD-09 (F-09-06 R-09-06-44, #35): bill nguồn hoặc bill đích nằm trong hoá đơn còn hiệu lực ⇒ Chặn; đọc DƯỚI khoá Reservation + Transaction đang giữ ──
        foreach (var invoiced in await InvoiceLockedTransactionsAsync(moveFolio ? FolioInvoiceLockOperation.MoveFolio : FolioInvoiceLockOperation.MovePage, roots, new FolioInvoiceBill(ctx.Reservation.Id, targetFolio, targetPage), ct))
            Block(invoiced.TransactionId ?? roots[0].Id, invoiced.Code, invoiced.Message);

        if (blocks.Count > 0)
            return StopBlocked(blocks[0].Code, string.Join("; ", blocks.Select(x => x.Message).Distinct()), blockedIds);

        // ── Điều kiện dấu của mọi bill bị chạm, tính trên giao dịch hiệu lực SAU khi chuyển (R-08-05-12) ──
        var effective = await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id && x.Page != FolioRules.CancelledPage, null,
            x => new MoveRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total, x.Nature, x.PaymentKind, x.BindingCode), ct);
        var signRows = effective.Select(x => allIds.Contains(x.Id)
                ? new FolioRules.FolioSignRow(x.Id, targetFolio, targetPage, x.Total, IsRefund(x), x.BindingCode == FolioRules.BindingCompensation)
                : new FolioRules.FolioSignRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total, IsRefund(x), x.BindingCode == FolioRules.BindingCompensation))
            .ToList();
        if (FolioRules.FindSignViolation(signRows, [(source.Folio, source.Page), (targetFolio, targetPage)]) is { } violation)
            return StopBlocked(FolioRules.CodeSignRule, FolioRules.MsgSignRule(violation.FolioReservationRoomId, violation.Page, violation.TransactionId, ctx.Names), [violation.TransactionId]);

        // Điều kiện (c), A-235: chuyển đi không được làm tiền thật của bill âm thêm (lách trần hoàn A-232).
        var cashAfter = effective.Select(x => allIds.Contains(x.Id) ? CashRow(x) with { FolioReservationRoomId = targetFolio, Page = targetPage } : CashRow(x));
        if (FolioRules.FindCashNegative(effective.Select(CashRow), cashAfter, [(source.Folio, source.Page), (targetFolio, targetPage)]) is { } cash)
        {
            var intoTarget = (cash.FolioReservationRoomId, cash.Page) == (targetFolio, targetPage);
            return StopBlocked(FolioRules.CodeSignRule, FolioRules.MsgMoveCashNegative(cash.FolioReservationRoomId, cash.Page, cash.CashNet, intoTarget, ctx.Names), cash.TransactionIds);
        }

        // ── Ghi: chỉ đổi vị trí (R-08-05-2); tiền đã thu đi theo Folio đích (R-08-05-37) ──
        var before = bills.Sum(x => x.Total);
        var note = FolioRules.Clean(m.Note);
        var noteText = note is null ? string.Empty : $" · ghi chú: {ChangeLogText.Quote(note)}";
        var targetRoom = moveFolio && targetFolio is { } targetRoomKey ? ctx.Rooms.First(x => x.Id == targetRoomKey) : null;
        var lines = new List<LogLine> { new("Folio", ctx.Reservation.Id.ToString(), "MoveTransaction") };
        var roomIds = roots.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Append(targetRoom?.RoomId ?? 0).Distinct().ToList();
        var roomCodes = (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        foreach (var root in roots)
        {
            var objectId = root.Id.ToString();
            void Change(string label, string key, int? from, int? to, Func<int?, string> name)
            {
                if (from != to)
                    lines.Add(new LogLine("Transaction", objectId, $"{label}: {name(from)} → {name(to)}{noteText} {PmsText.PlaceMark(key, from)}"));
            }

            Change("Trang", "page", root.Page, targetPage, ChangeLogTextNumber);
            Change("Folio", "folio", root.FolioReservationRoomId, targetFolio, ctx.Names.FolioTitle);
            root.FolioReservationRoomId = targetFolio;
            root.Page = targetPage;

            // R-08-05-37: tiền thanh toán (thu, cọc, hoàn, công nợ) tính cho phòng của Folio đích; sổ quỹ chung = không phòng nào. Tiền dịch vụ giữ phòng đã dùng.
            if (moveFolio && root.Nature == 1 && root.UseReservationRoomId != targetFolio)
            {
                Change("Phòng phát sinh", "use", root.UseReservationRoomId, targetRoom?.Id, x => x is { } id ? ctx.Names.Label(id) : ChangeLogText.Empty);
                Change("Phòng", "room", root.RoomId, targetRoom?.RoomId, x => roomCodes.GetValueOrDefault(x ?? 0) ?? ChangeLogText.Empty);
                root.UseReservationRoomId = targetRoom?.Id;
                root.RoomId = targetRoom?.RoomId;
            }
        }

        await _transactions.SaveChangesAsync(ct);
        await _logService.AddLogsAsync(lines);

        // R-08-05-11: tổng Balance của đơn trước và sau bằng nhau tuyệt đối — lệch thì HUỶ TOÀN BỘ (ném ⇒ giao dịch hoàn lại).
        var after = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        if (after.Sum(x => x.Total) != before)
            throw new FolioAbortException(FolioRules.CodeBalanceMismatch, FolioRules.MsgMoveBalanceMismatch);

        var result = new FolioPostResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, TransactionIds = ids, BillBalance = BillBalance(after, targetFolio, targetPage), DateSystem = date, Warnings = [],
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return FolioAttempt<FolioPostResultDTO>.Done(APIResponseWith<FolioPostResultDTO>.StatusOk(result));
    }

    /// <summary>Dòng hiệu lực ở vị trí hiện tại, cho điều kiện tiền thật (<see cref="FolioRules.FindCashNegative"/>).</summary>
    private static FolioCashRow CashRow(MoveRow x) => new(x.Id, x.FolioReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.Total);

    /// <summary>Dòng hoàn tiền: thanh toán (<c>Nature</c> 1) có <c>PaymentKind</c> Refund.</summary>
    private static bool IsRefund(MoveRow x) => x.Nature == 1 && x.PaymentKind == KindRefund;
}
