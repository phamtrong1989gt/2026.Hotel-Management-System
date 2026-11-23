using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xem các phòng thông nhau của MỘT phòng (GET GetByRoom; R-02-07-9): đọc CẢ HAI chiều của cặp. Phòng khách sạn khác ⇒ 403.</summary>
public class RoomConnectionListCommand
{
    /// <summary>Phòng đang mở trong hộp Sửa phòng — bắt buộc.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }
}
