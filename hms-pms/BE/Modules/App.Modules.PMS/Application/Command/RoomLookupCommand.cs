using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra ô chọn rút gọn của màn Phòng (GET SearchZones · SearchRoomTypes · SearchAdvancedNotes): từ khoá chứa trong Mã / Tên; trống = tất cả (tối đa 20 mục — [AI-PROPOSED] theo <c>SearchZones</c> của Floor).</summary>
public class RoomLookupCommand
{
    /// <summary>Từ khoá tìm trong Mã / Tên.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Chỉ mục đang Sử dụng (hộp Thêm / Sửa — mặc định <c>true</c>) hay MỌI mục kể cả đã Ngừng sử dụng (ô LỌC của lưới, như <c>SearchFloors</c>; review Room 2026-12-02). Chỉ <c>SearchZones</c> / <c>SearchRoomTypes</c> đọc;
    /// <c>SearchAdvancedNotes</c> luôn chỉ ghi chú đang Sử dụng (gán ghi chú mới). Khu vực vẫn CHỈ loại <c>Hotel</c> (R-02-05-5).
    /// </summary>
    public bool ActiveOnly { get; set; } = true;
}
