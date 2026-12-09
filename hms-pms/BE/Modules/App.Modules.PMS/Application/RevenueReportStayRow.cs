using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng phòng-đơn CHIẾU CỘT mà báo cáo đọc từ <c>ReservationRoom</c> (VW-03 — lọc khách sạn, RentalType, Status, khoảng ngày giao ở CSDL; R-15-01-19). Không lưu, không trả ra API.
/// </summary>
public sealed class RevenueReportStayRow
{
    public int Id { get; init; }
    public int ReservationId { get; init; }
    public int RoomTypeId { get; init; }
    public int? RoomId { get; init; }
    public EReservationRoomStatus Status { get; init; }
    public ERentalType RentalType { get; init; }
    public DateTime CheckInTime { get; init; }
    public DateTime CheckOutTime { get; init; }
    public DateOnly? StatusDateSystem { get; init; }
}
