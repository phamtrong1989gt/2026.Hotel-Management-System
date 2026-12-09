using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn quyết định trạng thái trong bảng chi tiết phòng (R-05-02-25 (c), 26, 27).</summary>
public class RoomPlanDetailReservationDTO
{
    /// <summary>Phòng-đơn (nút Mở đơn).</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Đối tác.</summary>
    public string? PartnerName { get; set; }

    /// <summary>Người đặt.</summary>
    public string? OrdererFullName { get; set; }

    /// <summary>Trạng thái.</summary>
    public EReservationRoomStatus Status { get; set; }

    /// <summary>Loại thuê.</summary>
    public ERentalType RentalType { get; set; }

    /// <summary>Ngày đến.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày đi.</summary>
    public DateTime CheckOutTime { get; set; }

    // R88-OK: danh sách TÍNH TOÁN (chỉ họ tên), không phải bản ghi con.
    /// <summary>Họ tên khách CHƯA rời (VW-21; rỗng ⇒ «Chưa có khách trong phòng»; KHÔNG số giấy tờ).</summary>
    public List<string> GuestNames { get; set; } = [];

    /// <summary>Cần xếp lại.</summary>
    public bool NeedsReassign { get; set; }
}
