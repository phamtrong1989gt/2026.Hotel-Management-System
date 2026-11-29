using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh gán khách có sẵn vào phòng-đơn (POST AddGuest; M06-F09-ADD, R-06-09-3…8, -38).</summary>
public class AddGuestCommand
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách (cùng khách sạn với đơn, chưa ẩn danh hoá).</summary>
    public int CustomerId { get; set; }

    /// <summary>Giờ vào; trống = mặc định (Booked: giờ nhận dự kiến; Checkin: giờ hiện tại UTC+7).</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (Booked = 1 hoặc Checkin = 3).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
