using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm phòng thông nhau (POST Create; R-02-07-1…5). Hai Id khai kiểu «chưa chọn» (<c>int?</c> + <c>[Required]</c>). Máy chủ tự SẮP thứ tự cặp (<c>RoomId</c> nhỏ hơn đứng trước — R-02-07-1) nên thứ tự client gửi không quan trọng.
/// </summary>
public class CreateRoomConnectionCommand
{
    /// <summary>Phòng đang mở trong hộp Sửa phòng.</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Phòng được chọn để thông nhau — đang Sử dụng, cùng khách sạn, khác <see cref="RoomId"/>.</summary>
    [Required(ErrorMessage = "Phòng thông nhau không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng thông nhau không hợp lệ")]
    public int? ConnectedRoomId { get; set; }
}
