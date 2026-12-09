using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Phép chiếu cột phòng-đơn (VW-03) mà báo cáo khách cần — không tải thực thể đầy đủ.</summary>
public class GuestReportStayRow
{
    /// <summary>Mã phòng-đơn.</summary>
    public int Id { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Loại phòng hiện tại.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Phòng.</summary>
    public int? RoomId { get; set; }

    /// <summary>Trạng thái.</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Thuê ngày / giờ.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả (dự kiến khi Checkin).</summary>
    public DateTime CheckOutTime { get; set; }
}
