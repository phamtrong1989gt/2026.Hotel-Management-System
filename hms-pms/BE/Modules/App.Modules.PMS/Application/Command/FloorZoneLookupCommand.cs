using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số tìm KHU VỰC cho ô lọc / ô chọn Khu vực (GET SearchZones · SearchActiveZones, query string — PRD 5.5 / 5.6): chỉ khu vực CỦA KHÁCH SẠN đang làm việc (repository có phạm vi). Khung chỉ gửi <c>key</c> nên «chỉ Sử dụng» là hàm riêng (<c>SearchActiveZones</c>).
/// </summary>
public class FloorZoneLookupCommand
{
    /// <summary>Chuỗi tìm theo mã hoặc tên khu vực (chứa, không phân biệt hoa thường); trống ⇒ trả đầu danh sách theo Mã.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
