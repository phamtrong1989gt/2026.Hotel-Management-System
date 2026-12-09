using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một thanh đơn trên Lịch phòng (phòng-đơn Booked / Checkin / Checkout có RoomId giao khoảng xem — R-05-01-19, 20, 28…30, 33). KHÔNG số giấy tờ (R-05-01-16).</summary>
public class RoomPlanBarDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái phòng-đơn.</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Loại thuê.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Mã trực tuyến.</summary>
    public string? OnlineCode { get; set; }

    /// <summary>Tên đoàn.</summary>
    public string? BookingName { get; set; }

    /// <summary>Người đặt.</summary>
    public string? OrdererFullName { get; set; }

    /// <summary>Điện thoại người đặt.</summary>
    public string? OrdererPhone { get; set; }

    /// <summary>Nguồn khách hàng (tên đối tác — VW-09 nhóm (a), R-05-01-42).</summary>
    public string? PartnerName { get; set; }

    /// <summary>Màu #RRGGBB hợp lệ hoặc null (⇒ màu đen — R-05-01-28).</summary>
    public string? ColorVisitors { get; set; }

    /// <summary>Chỉ báo «Cần xếp lại» (Booked giao khoá — R-05-01-33).</summary>
    public bool NeedsReassign { get; set; }
}
