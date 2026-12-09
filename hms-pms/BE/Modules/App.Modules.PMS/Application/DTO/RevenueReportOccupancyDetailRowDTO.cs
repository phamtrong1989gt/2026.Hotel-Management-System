using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn của hộp chi tiết Phòng bán (F-15-01 M2; R-15-01-28, 31) — KHÔNG số giấy tờ / liên hệ.</summary>
public class RevenueReportOccupancyDetailRowDTO
{
    /// <summary>Mã phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Loại phòng.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Ngày nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày trả.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Trạng thái (Checkin «Đã nhận phòng», Checkout «Đã trả phòng»).</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Người đặt (đã ẩn danh ⇒ giá trị ẩn danh).</summary>
    public string OrdererFullName { get; set; } = string.Empty;
}
