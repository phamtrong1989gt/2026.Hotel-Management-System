using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt kiểm GATE-03 / GATE-04 của MOD-08 (<see cref="IFolioCheckoutGate"/>; F-08-09 R-08-09-33…39): chỉ đọc, dùng <see cref="IFolioBalanceView"/> cho tiền phòng và repository có phạm vi khách sạn cho số dư bill — KHÔNG khoá, KHÔNG nhật ký.
/// </summary>
public sealed class FolioCheckoutGate : IFolioCheckoutGate
{
    private const string CodeRoomFee = "THIEU_TIEN_PHONG";
    private const string CodeBillBalance = "SO_DU_BILL";
    private const string CodeLateFee = "THIEU_PHU_PHI_EAL_OUT";
    private const string CodeNotFound = "NOT_FOUND";
    private const string CodeRoomPayment = "LECH_THANH_TOAN_PHONG";

    private readonly IRoomRepository? _roomNames;
    private readonly IRoomTypeRepository? _roomTypes;
    private readonly ITransactionRepository _transactions;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IFolioBalanceView _view;
    private readonly IHotelRepository _hotels;
    private readonly IHotelServiceBindingRepository _bindings;

    /// <summary>Tạo cổng kiểm.</summary>
    /// <param name="transactions">Repository giao dịch (có phạm vi khách sạn).</param>
    /// <param name="reservationRooms">Repository phòng-đơn.</param>
    /// <param name="view">VW-06 / VW-22.</param>
    /// <param name="hotels">Repository khách sạn (giờ chuẩn trả phòng, ân hạn).</param>
    /// <param name="bindings">Repository gán dịch vụ (đã gán <c>EAL_OUT</c> chưa).</param>
    public FolioCheckoutGate(ITransactionRepository transactions, IReservationRoomRepository reservationRooms, IFolioBalanceView view, IHotelRepository hotels, IHotelServiceBindingRepository bindings,
        IRoomRepository? roomNames = null, IRoomTypeRepository? roomTypes = null)
    {
        _roomNames = roomNames;
        _roomTypes = roomTypes;
        _transactions = transactions;
        _reservationRooms = reservationRooms;
        _view = view;
        _hotels = hotels;
        _bindings = bindings;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-33…37: thiếu tiền phòng (Chặn) · mỗi bill khác 0 của Folio phòng-đơn (Chặn) · PHÒNG CUỐI của đơn ⇒ mọi bill của mọi Folio còn lại kể cả MAIN bằng 0 · Reservation #148: Tiền DV ≠ Tiền thanh toán đính phòng (Chặn) · cảnh báo về muộn khi đã gán <c>EAL_OUT</c>. [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<FolioGateIssue>> CheckCheckoutAsync(FolioCheckoutGateRequest request, CancellationToken ct = default)
    {
        var room = await _reservationRooms.FirstOrDefaultAsync(x => x.Id == request.ReservationRoomId && x.ReservationId == request.ReservationId, cancellationToken: ct);
        if (room is null)
            return [new FolioGateIssue(CodeNotFound, FolioRules.MsgNotFound, FolioGateLevel.Block)];
        var issues = new List<FolioGateIssue>();
        var facts = await _view.GetRoomFactsAsync(room.Id, request.CheckoutDate, request.SameDayCheckout, ct);
        if (facts is { RoomFeeEnough: false })
            issues.Add(new FolioGateIssue(CodeRoomFee, "Chưa POS giao dịch vụ tiền phòng theo ngày/giờ", FolioGateLevel.Block));

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == request.ReservationId, ct);
        var bills = (await _transactions.SumByBillAsync(request.ReservationId, ct)).Where(x => x.Page != FolioRules.CancelledPage).ToList();
        var names = await NamesAsync(rooms, ct);
        issues.AddRange(BillIssues(bills.Where(x => x.FolioReservationRoomId == room.Id), names, CollectedInMain(bills) ? FolioRules.HintCollectedInMain : null));

        // R-08-09-35: phòng-đơn là phòng cuối còn Booked / Checkin của đơn ⇒ đơn phải thoả DC-16 SAU thao tác: mọi bill của mọi Folio còn lại, kể cả MAIN, bằng 0.
        if (!rooms.Any(x => x.Id != room.Id && FolioRules.IsOpenGroup(x.Status)))
            issues.AddRange(BillIssues(bills.Where(x => x.FolioReservationRoomId != room.Id), names));

        if (await RoomPaymentIssueAsync(request.ReservationId, room.Id, ct) is { } mismatch)
            issues.Add(mismatch);

        if (await LateFeeIssueAsync(room, request, facts, ct) is { } late)
            issues.Add(late);
        return issues;
    }

    private async Task<PmsRoomLabels> NamesAsync(IEnumerable<ReservationRoom> rooms, CancellationToken ct)
        => _roomNames is null ? PmsRoomLabels.Empty : await PmsRoomLabels.LoadAsync(rooms, _roomNames, _roomTypes, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] R-08-09-38, 39: mỗi bill của Folio phòng-đơn được chọn bằng 0; không còn phòng-đơn Booked / Checkin sau thao tác ⇒ mọi bill của mọi Folio (kể cả MAIN) bằng 0. [Side-effect] Chỉ đọc.</remarks>
    public async Task<IReadOnlyList<FolioGateIssue>> CheckCancelAsync(FolioCancelGateRequest request, CancellationToken ct = default)
    {
        var selected = request.ReservationRoomIds.Distinct().ToList();
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == request.ReservationId, ct);
        if (selected.Count == 0 || selected.Any(id => rooms.All(x => x.Id != id)))
            return [new FolioGateIssue(CodeNotFound, FolioRules.MsgNotFound, FolioGateLevel.Block)];

        var bills = (await _transactions.SumByBillAsync(request.ReservationId, ct)).Where(x => x.Page != FolioRules.CancelledPage).ToList();
        if (request.PlannedAmounts.Count > 0)
            bills = bills.Concat(request.PlannedAmounts.Select(x => new FolioBillTotal(x.FolioReservationRoomId, x.Page, x.Total, 0)))
                .GroupBy(x => (x.FolioReservationRoomId, x.Page))
                .Select(g => new FolioBillTotal(g.Key.FolioReservationRoomId, g.Key.Page, g.Aggregate(FolioMoney.Zero, (sum, bill) => sum + bill.Money), g.Sum(x => x.Count)))
                .ToList();
        var issues = new List<FolioGateIssue>();
        var names = await NamesAsync(rooms, ct);
        issues.AddRange(BillIssues(bills.Where(x => x.FolioReservationRoomId is { } folio && selected.Contains(folio)), names, CollectedInMain(bills) ? FolioRules.HintCollectedInMain : null));   // cùng gợi ý như check-out (R-08-09-34): phí huỷ ở Folio phòng còn dương, cọc nằm sổ quỹ chung
        if (!rooms.Any(x => !selected.Contains(x.Id) && FolioRules.IsOpenGroup(x.Status)))
            issues.AddRange(BillIssues(bills.Where(x => x.FolioReservationRoomId is not { } folio || !selected.Contains(folio)), names));
        return issues;
    }

    /// <summary>
    /// Mỗi bill khác 0 là MỘT vướng Chặn <c>SO_DU_BILL</c> «Trang [n] của Folio [tên] còn nợ / thừa [số]» (R-08-09-34; [tên] là «Folio phòng …» hoặc «sổ quỹ chung»; số luôn dương, chữ nói chiều — dev 2026-12-31).
    /// <paramref name="hintWhenOwing"/> (dev 2026-12-12) chỉ được NỐI sau câu gốc ở bill còn DƯƠNG (khách còn nợ); câu gốc, mức Chặn, mã, Folio / Trang / Số dư không đổi.
    /// </summary>
    private static IEnumerable<FolioGateIssue> BillIssues(IEnumerable<FolioBillTotal> bills, PmsRoomLabels names, string? hintWhenOwing = null)
        => bills.Where(x => x.Total != 0).OrderBy(x => x.FolioReservationRoomId ?? int.MinValue).ThenBy(x => x.Page)
            .Select(x => new FolioGateIssue(CodeBillBalance,
                $"Trang {x.Page} của {names.Folio(x.FolioReservationRoomId)} {FolioRules.BalanceWords(x.Total)}" + (x.Total > 0 && hintWhenOwing is not null ? ". " + hintWhenOwing : string.Empty),
                FolioGateLevel.Block, x.FolioReservationRoomId, x.Page, x.Total));

    /// <summary>
    /// Tiền đã thu đang nằm ở sổ quỹ chung (R-08-09-34, dev 2026-12-12): bill sổ quỹ chung đang ÂM. CHỈ điều kiện này: tiền đính phòng (<see cref="FolioOrderBalance.RoomMoney"/>.Paid &lt; 0)
    /// có thể đang nằm ngay Folio phòng (thu thiếu), khi đó nói «ở sổ quỹ chung» là sai. Dùng số bill đã đọc, không thêm truy vấn.
    /// </summary>
    private static bool CollectedInMain(IEnumerable<FolioBillTotal> bills)
        => bills.Any(x => x.FolioReservationRoomId is null && x.Total < 0);

    /// <summary>
    /// Reservation decisions #148 (dev 2026-12-11): trả phòng chỉ khi tiền dịch vụ và tiền thanh toán ĐÍNH phòng đó (<c>UseReservationRoomId</c>) khớp nhau — thiếu hay thừa đều Chặn, kể cả khi mọi Folio đã bằng 0.
    /// Số lấy từ <see cref="FolioOrderBalance.RoomMoney"/> (CÙNG số của lưới «Phòng &amp; giá»): khoản thu không đính phòng (vd ở sổ quỹ chung) không được tính cho phòng.
    /// </summary>
    private async Task<FolioGateIssue?> RoomPaymentIssueAsync(int reservationId, int reservationRoomId, CancellationToken ct)
    {
        var order = await _view.GetOrderBalanceAsync(reservationId, null, ct);
        if (order is null || !order.RoomMoney.TryGetValue(reservationRoomId, out var money))
            return null;
        var paid = 0m - money.Paid;   // khoản thu ghi âm trong sổ
        var due = money.Due;
        if (due == 0)
            return null;
        var hint = due > 0 ? "thu thêm và chọn «Trả cho phòng» là phòng này" : "hoàn tiền và chọn «Trả cho phòng» là phòng này";
        return new FolioGateIssue(CodeRoomPayment,
            $"Phòng {FolioRules.BalanceWords(due)} (Tiền DV {FolioRules.FormatMoney(money.Charges)}, đã thanh toán cho phòng này {FolioRules.FormatMoney(paid)}). Cách gỡ: {hint}, hoặc dùng «Chia cho các phòng» với khoản đã thu", FolioGateLevel.Block);
    }

    /// <summary>
    /// Cảnh báo về muộn (R-08-09-36): phòng-đơn thuê NGÀY, giờ rời thực muộn hơn giờ chuẩn trả phòng (<c>StdCheckOutTime</c>, trống thì giờ chuẩn khách sạn) quá <c>MinutesBlock</c> phút, chưa có <c>EAL_OUT</c> hiệu lực VÀ khách sạn đã gán <c>EAL_OUT</c>.
    /// Chưa tới ngày trả (rời sớm, 0 đêm, trả trước một ngày) ⇒ không nhắc: <c>EAL_OUT</c> chỉ ghi được khi ngày trả = ngày hệ thống (R-08-06-8), nhắc là đòi khoản không thu được (dev 2026-12-31).
    /// Không có giờ rời thực trong ngữ cảnh ⇒ bỏ kiểm (chủ cổng chưa truyền).
    /// </summary>
    private async Task<FolioGateIssue?> LateFeeIssueAsync(ReservationRoom room, FolioCheckoutGateRequest request, FolioRoomFacts? facts, CancellationToken ct)
    {
        if (request.ActualCheckoutTime is not { } actual || room.RentalType != ERentalType.Day || facts is null || facts.HasEalOut)
            return null;
        if (room.CheckOutTime.Date > (request.SystemDate ?? actual).Date)
            return null;
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == room.HotelId, cancellationToken: ct);
        var standard = room.StdCheckOutTime ?? (TimeOnly.TryParse(hotel?.SettingCheckOutTime, out var parsed) ? parsed : (TimeOnly?)null);
        if (standard is not { } std || hotel is null)
            return null;
        var late = (actual - (actual.Date + std.ToTimeSpan())).TotalMinutes;
        if (late <= hotel.MinutesBlock || !(await _bindings.GetAllAsync(x => x.BindingCode == "EAL_OUT", ct)).Any())
            return null;
        var lateMinutes = (int)late;
        return new FolioGateIssue(CodeLateFee, $"Giờ trả thực {actual:HH:mm} muộn hơn giờ chuẩn {std:HH:mm} {lateMinutes} phút, chưa có phụ phí về muộn", FolioGateLevel.Warn);
    }
}
