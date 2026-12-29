using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-04 <c>GIU_PHONG_QUA_HAN</c> (Cảnh báo) — kiểm MOD-06 đăng ký vào GATE-05 (F-06-07 R-06-07-43; F-11-02 R-11-02-22; A-114 mục 2). Lớp MỚI, CHỈ ĐỌC.
/// Đơn tạm giữ (<c>IsHold</c> true) còn phòng-đơn <c>Booked</c> mà <c>HoldUntil</c> đã qua so với GIỜ NGHIỆP VỤ của ngày đang đóng (ĐỔI 2026-12-04 theo dev, Reservation decisions #102 mục 5 — trước: đồng hồ UTC+7;
/// <see cref="ReservationActualTimeRules.BusinessNow"/>: đồng hồ đã qua ngày D ⇒ cuối ngày D, còn lại ⇒ ngày D + giờ hiện tại); đơn <c>IsHold</c> false không xét; <c>HoldUntil</c> chỉ để nhắc, không tự nhả phòng. Mỗi đơn một vướng.
/// </summary>
public sealed class ReservationHoldExpiredNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "GIU_PHONG_QUA_HAN";

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    public ReservationHoldExpiredNightAuditCheck(IReservationRoomRepository rooms, IReservationRepository reservations)
    {
        _rooms = rooms;
        _reservations = reservations;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-04", "MOD-06", NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var businessNow = ReservationActualTimeRules.BusinessNow(context.Now, context.BusinessDate);   // giờ NGHIỆP VỤ của ngày D (#102 mục 5), không phải ngày đồng hồ
        var orders = await _reservations.SearchAsync(
            predicate: ReservationDayWorkRules.HoldExpired(businessNow),   // cùng điều kiện với «Việc hôm nay» của đơn
            orderBy: q => q.OrderBy(x => x.HoldUntil).ThenBy(x => x.Id),
            select: x => new { x.Id, x.BookingReference, x.HoldUntil, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        if (orders.Count == 0)
            return NightAuditCheckResult.Pass();

        var ids = orders.Select(x => x.Id).ToList();
        var withBooked = (await _rooms.SearchAsync(predicate: x => ids.Contains(x.ReservationId) && x.Status == EReservationRoomStatus.Booked, select: x => x.ReservationId, cancellationToken: ct)).ToHashSet();
        var issues = orders.Where(x => withBooked.Contains(x.Id))
            .Select(x => new NightAuditIssue(IssueCode, $"Đơn {x.BookingReference} quá hạn giữ phòng {NightAuditRules.Time(x.HoldUntil!.Value)}", NightAuditIssueLevel.Warning,
                $"Đơn {x.BookingReference}", x.CreatedUser, x.CreatedDate, $"/main/reservation?reservationId={x.Id}"));
        return NightAuditCheckResult.From(issues);
    }
}
