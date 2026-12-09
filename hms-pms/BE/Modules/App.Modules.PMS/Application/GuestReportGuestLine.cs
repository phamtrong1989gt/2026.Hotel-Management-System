namespace App.Modules.PMS.Application;

/// <summary>Phép chiếu cột dòng khách của phòng-đơn (VW-21): mã phòng-đơn, mã khách, giờ vào / rời riêng.</summary>
public class GuestReportGuestLine
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Giờ vào riêng.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Giờ rời riêng (trống = còn ở / chưa gỡ).</summary>
    public DateTime? CheckOutTime { get; set; }
}
