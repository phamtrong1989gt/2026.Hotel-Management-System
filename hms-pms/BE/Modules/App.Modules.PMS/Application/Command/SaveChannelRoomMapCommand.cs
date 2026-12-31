using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lưu bảng «Ghép loại phòng»; loại không có trong danh sách thì giữ nguyên.</summary>
public class SaveChannelRoomMapCommand
{
    [Required(ErrorMessage = "Chưa có dòng ghép nào")]
    [MaxLength(500, ErrorMessage = "Quá nhiều dòng ghép")]
    public List<ChannelRoomMapLineCommand>? Lines { get; set; }

    /// <summary>Mốc khoá lạc quan nhận từ <c>Get</c> (<c>updatedDate</c>); chưa có dòng cấu hình thì null (A-142).</summary>
    public DateTime? ExpectedUpdatedDate { get; set; }
}
