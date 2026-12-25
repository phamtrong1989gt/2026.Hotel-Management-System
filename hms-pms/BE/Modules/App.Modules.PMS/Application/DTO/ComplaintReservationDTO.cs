using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Đơn đã chọn ở hộp ghi / sửa (VW-04 + phòng-đơn VW-03).</summary>
public class ComplaintReservationDTO
{
    /// <summary>Mã đơn.</summary>
    public int Id { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Tên đặt phòng.</summary>
    public string? BookingName { get; set; }

    /// <summary>Họ tên người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Trạng thái đơn.</summary>
    public EReservationRoomStatus Status { get; set; }

    // R88-OK: phòng-đơn của MỘT đơn (số phòng của đơn có trần nghiệp vụ)
    /// <summary>Phòng-đơn của đơn (mọi trạng thái).</summary>
    public List<ComplaintRoomDTO> Rooms { get; set; } = [];

    /// <summary>Nhãn của đơn ở ô «Phòng / đơn» (cùng cách dựng với ReservationOptions — hộp Sửa hiện đúng đơn đang chọn).</summary>
    public string Label { get; set; } = string.Empty;
}
