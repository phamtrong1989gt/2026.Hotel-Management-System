using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số ô chọn dịch vụ ở hộp Gán / Đổi (SearchEligibleServices, query string, R-02-12-10).</summary>
public class HotelServiceBindingServiceLookupCommand
{
    /// <summary>Mã cấu hình đang gán / đổi — quyết định bộ lọc (CANCEL_FEE, COMPENSATION chỉ hiện dịch vụ IsNET) và dịch vụ đang gán cho chính mã này vẫn hiện.</summary>
    [Required(ErrorMessage = "Mã cấu hình không được để trống")]
    [MaxLength(20, ErrorMessage = "Mã cấu hình tối đa 20 ký tự")]
    public string BindingCode { get; set; } = string.Empty;

    /// <summary>Khách sạn đã chọn (tuỳ chọn; ngoài tập được phép ⇒ 403).</summary>
    public int? HotelId { get; set; }

    /// <summary>Từ khoá tìm theo Mã hoặc Tên dịch vụ; trống = không lọc.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
