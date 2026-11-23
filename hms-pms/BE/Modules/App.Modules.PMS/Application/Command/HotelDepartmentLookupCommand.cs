using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số tìm ĐƠN VỊ cho ô «Đơn vị / Mã» (GET SearchDepartments, query string — PRD Hotel 5.8, R-02-01-4): chỉ đơn vị mã khác rỗng, Status true, CHƯA gắn khách sạn nào — trừ đơn vị đang gắn chính khách sạn <see cref="HotelId"/> (khi sửa).
/// </summary>
public class HotelDepartmentLookupCommand
{
    /// <summary>Chuỗi tìm theo mã hoặc tên đơn vị (chứa, không phân biệt hoa thường); trống ⇒ trả đầu danh sách theo Code.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Khách sạn đang sửa — đơn vị của CHÍNH nó vẫn được liệt kê; trống khi thêm.</summary>
    public int? HotelId { get; set; }
}
