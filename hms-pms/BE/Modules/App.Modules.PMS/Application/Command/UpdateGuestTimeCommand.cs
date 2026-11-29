using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh sửa giờ vào / giờ rời của một dòng khách (POST UpdateGuestTime; M06-F09-EDIT, R-06-09-17/19). Gửi ĐỦ cả hai giờ giao diện đang giữ; trống giờ rời = chưa rời.</summary>
public class UpdateGuestTimeCommand
{
    /// <summary>Dòng khách trong phòng.</summary>
    public int ReservationRoomCustomerId { get; set; }

    /// <summary>Giờ vào mới.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Giờ rời mới (trống = chưa rời).</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (Booked = 1 hoặc Checkin = 3).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
