using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đơn trong kết quả ô tìm đơn (VW-04; R-13-01-5 / 6).</summary>
public class ComplaintReservationOptionDTO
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
}
