using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Ngữ cảnh một lần Tìm kiếm giá theo ngày (R-04-01-14/19): khoảng ngày, danh sách loại phòng, đúng MỘT nhóm nguồn khách. KHÔNG có <c>HotelId</c> — khách sạn suy từ vai trò (A-83, R-04-01-1).
/// Dùng trực tiếp cho tải lưới; lệnh Áp dụng và Xoá giá kế thừa để mang theo ngữ cảnh. Giới hạn 92 ngày và thứ tự hai ngày kiểm ở dịch vụ (R-04-01-15).
/// </summary>
public class DayPriceContextCommand
{
    /// <summary>Từ ngày (chỉ dùng phần ngày).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn khoảng ngày")]
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (tính cả ngày này).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn khoảng ngày")]
    public DateTime? ToDate { get; set; }

    /// <summary>Các loại phòng đã chọn (ít nhất một).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn loại phòng nào")]
    [MinLength(1, ErrorMessage = "Bạn chưa chọn loại phòng nào")]
    public List<int> RoomTypeIds { get; set; } = [];

    /// <summary>Nhóm nguồn khách (đúng một — không có lựa chọn Tất cả).</summary>
    [Required(ErrorMessage = "Bạn chưa chọn nhóm nguồn khách")]
    [Range(1, int.MaxValue, ErrorMessage = "Bạn chưa chọn nhóm nguồn khách")]
    public int? PartnerGroupId { get; set; }
}
