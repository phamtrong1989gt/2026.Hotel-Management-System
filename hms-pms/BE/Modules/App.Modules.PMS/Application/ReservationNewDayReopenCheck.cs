using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm MOD-06 đăng ký vào GATE-06 (Mở lại ngày — F-11-03 R-11-03-16; A-114 mục 2). Lớp MỚI, CHỈ ĐỌC. Chặn khi đã có Check-in, Check-out, Huỷ hay NoShow ghi ngày từ <c>FromDate</c> (đọc <c>StatusDateSystem</c>
/// của phòng-đơn); hoàn tác khôi phục <c>StatusDateSystem</c> nên không tính; Đổi phòng không tính. Mã vướng <c>TRANG_THAI_NGAY_MOI</c> [AI-PROPOSED — đặc tả để MOD-06 đặt mã].
/// </summary>
public sealed class ReservationNewDayReopenCheck : INightAuditCheck
{
    /// <summary>Mã vướng (cũng là mã kiểm ở GATE-06).</summary>
    public const string IssueCode = "TRANG_THAI_NGAY_MOI";

    /// <summary>Mã vướng THÊM ở đợt 3 (Sửa ngày hệ thống, R-11-05-14): còn phòng-đơn đang ở (Check-in) mà ngày mới N lớn hơn ngày hệ thống [AI-PROPOSED — MOD-06 đặt mã].</summary>
    public const string IssueInHouse = "PHONG_DANG_O";

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _catalog;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="catalog">Repository phòng (mã phòng cho thông điệp).</param>
    public ReservationNewDayReopenCheck(IReservationRoomRepository rooms, IReservationRepository reservations, IRoomRepository catalog)
    {
        _rooms = rooms;
        _reservations = reservations;
        _catalog = catalog;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(IssueCode, "MOD-06", NightAuditGate.Reopen);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var from = DateOnly.FromDateTime(context.BusinessDate.Date);
        var rows = await _rooms.SearchAsync(
            predicate: x => x.Status != EReservationRoomStatus.Booked && x.StatusDateSystem != null && x.StatusDateSystem >= from,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId, x.RoomId, x.Status, x.StatusDateSystem, x.UpdatedUser, x.UpdatedDate },
            cancellationToken: ct);
        // [Rule] R-11-05-14 (đợt 3, A-135): Sửa ngày hệ thống với N > ngày hệ thống (NewDate > FromDate) ⇒ thêm vướng cho MỌI phòng-đơn đang Check-in (không nhảy qua đêm của phòng đang ở).
        var inHouse = context.Operation == ENightAuditAction.SetDate && context.NewDate is { } newDate && newDate.Date > context.BusinessDate.Date
            ? await _rooms.SearchAsync(
                predicate: x => x.Status == EReservationRoomStatus.Checkin,
                orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
                select: x => new { x.Id, x.ReservationId, x.RoomId, x.Status, x.StatusDateSystem, x.UpdatedUser, x.UpdatedDate },
                cancellationToken: ct)
            : [];
        if (rows.Count == 0 && inHouse.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, rows.Concat(inHouse).Select(x => x.ReservationId), ct);
        var codes = await ReservationNightAuditText.RoomCodesAsync(_catalog, rows.Concat(inHouse).Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var action = context.Operation == ENightAuditAction.SetDate ? "sửa ngày hệ thống" : "mở lại ngày";
        var issues = rows.Select(x =>
        {
            var booking = bookings.GetValueOrDefault(x.ReservationId, x.ReservationId.ToString(CultureInfo.InvariantCulture));
            var day = NightAuditRules.Day(x.StatusDateSystem!.Value.ToDateTime(TimeOnly.MinValue));
            return new NightAuditIssue(IssueCode, $"{ReservationNightAuditText.RoomLabel(x.RoomId, codes)} của đơn {booking} đã {ReservationNightAuditText.StatusText(x.Status)} ngày {day}: hoàn tác thao tác đó trước khi {action}",
                NightAuditIssueLevel.Block, $"Đơn {booking}", x.UpdatedUser, x.UpdatedDate, $"/main/reservation?reservationId={x.ReservationId}");
        });
        var counted = rows.Select(x => x.Id).ToHashSet();
        var stays = inHouse.Where(x => !counted.Contains(x.Id)).Select(x =>
        {
            var booking = bookings.GetValueOrDefault(x.ReservationId, x.ReservationId.ToString(CultureInfo.InvariantCulture));
            return new NightAuditIssue(IssueInHouse, $"{ReservationNightAuditText.RoomLabel(x.RoomId, codes)} của đơn {booking} đang ở (Check-in): không sửa ngày hệ thống vượt qua đêm của phòng đang ở",
                NightAuditIssueLevel.Block, $"Đơn {booking}", x.UpdatedUser, x.UpdatedDate, $"/main/reservation?reservationId={x.ReservationId}");
        });
        return NightAuditCheckResult.From(issues.Concat(stays));
    }
}
