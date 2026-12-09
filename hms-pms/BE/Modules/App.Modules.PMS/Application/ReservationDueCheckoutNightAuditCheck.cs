using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-02 <c>PHONG_DEN_HAN_TRA</c> (Chặn) — kiểm MOD-06 đăng ký vào GATE-05 (F-06-07 R-06-07-41, 42; F-11-02 R-11-02-21; A-114 mục 2). Lớp MỚI của module Đặt phòng, KHÔNG đổi logic đặt phòng. CHỈ ĐỌC.
/// Còn phòng-đơn <c>Checkin</c> có ngày trả (phần ngày của <c>CheckOutTime</c>) KHÔNG sau D — kể cả thuê giờ; người thực hiện = <c>UpdatedUser</c> / <c>UpdatedDate</c> của phòng-đơn.
/// </summary>
public sealed class ReservationDueCheckoutNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "PHONG_DEN_HAN_TRA";

    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IRoomRepository _physicalRooms;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository phòng-đơn, đơn, phòng (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Repository phòng-đơn.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="physicalRooms">Repository phòng.</param>
    public ReservationDueCheckoutNightAuditCheck(IReservationRoomRepository rooms, IReservationRepository reservations, IRoomRepository physicalRooms)
    {
        _rooms = rooms;
        _reservations = reservations;
        _physicalRooms = physicalRooms;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-02", "MOD-06", NightAuditGate.Close);

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var dayAfter = context.BusinessDate.Date.AddDays(1);
        var rows = await _rooms.SearchAsync(
            predicate: x => x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < dayAfter,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId, x.RoomId, x.UpdatedUser, x.UpdatedDate, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, rows.Select(x => x.ReservationId), ct);
        var codes = await ReservationNightAuditText.RoomCodesAsync(_physicalRooms, rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var issues = rows.Select(x =>
        {
            var room = x.RoomId is { } roomId ? codes.GetValueOrDefault(roomId, roomId.ToString(CultureInfo.InvariantCulture)) : "?";
            var booking = bookings.GetValueOrDefault(x.ReservationId, x.ReservationId.ToString(CultureInfo.InvariantCulture));
            return new NightAuditIssue(IssueCode, $"Phòng {room} (đơn {booking}) đến hạn trả, chưa Check-out", NightAuditIssueLevel.Block, $"Đơn {booking}",
                x.UpdatedUser ?? x.CreatedUser, x.UpdatedDate ?? x.CreatedDate, $"/main/reservation?reservationId={x.ReservationId}");
        });
        return NightAuditCheckResult.From(issues);
    }
}
