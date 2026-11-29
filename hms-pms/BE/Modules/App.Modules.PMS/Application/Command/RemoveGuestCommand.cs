using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh gỡ khách khỏi phòng (POST RemoveGuest; M06-F09-REMOVE, R-06-09-18/19): ghi giờ rời, KHÔNG xoá dòng, KHÔNG xoá hồ sơ khách.</summary>
public class RemoveGuestCommand
{
    /// <summary>Dòng khách trong phòng.</summary>
    public int ReservationRoomCustomerId { get; set; }

    /// <summary>Giờ rời; trống = giờ hiện tại UTC+7 (phòng-đơn Booked chưa tới ngày nhận: giờ vào của dòng).</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Trạng thái phòng-đơn giao diện đã đọc (Booked = 1 hoặc Checkin = 3).</summary>
    public EReservationRoomStatus? ExpectedStatus { get; set; }

    /// <summary>Mã ý định thao tác (DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
