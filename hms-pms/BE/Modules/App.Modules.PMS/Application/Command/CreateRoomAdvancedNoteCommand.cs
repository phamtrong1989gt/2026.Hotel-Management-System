using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh gắn ghi chú nâng cao cho phòng (POST Create; F-02-08 M9). Hai Id khai kiểu «chưa chọn» (<c>int?</c> + <c>[Required]</c>) — nút Lưu khoá khi chưa chọn nhãn.</summary>
public class CreateRoomAdvancedNoteCommand
{
    /// <summary>Phòng đang mở.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Nhãn cần gắn — đang Sử dụng, chưa gắn cho phòng.</summary>
    [Required(ErrorMessage = "Ghi chú không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Ghi chú không hợp lệ")]
    public int? AdvancedNoteId { get; set; }
}
