using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xem các ghi chú nâng cao đã gắn cho MỘT phòng (GET GetByRoom; F-02-08 M8). Phòng khách sạn khác ⇒ 403.</summary>
public class RoomAdvancedNoteListCommand
{
    /// <summary>Phòng đang mở trong hộp Sửa phòng — bắt buộc.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }
}
