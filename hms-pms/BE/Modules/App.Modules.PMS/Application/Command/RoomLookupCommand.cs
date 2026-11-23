using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra ô chọn rút gọn của màn Phòng (GET SearchZones · SearchRoomTypes · SearchAdvancedNotes): từ khoá chứa trong Mã / Tên; trống = tất cả (tối đa 20 mục — [AI-PROPOSED] theo <c>SearchZones</c> của Floor).</summary>
public class RoomLookupCommand
{
    /// <summary>Từ khoá tìm trong Mã / Tên.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
