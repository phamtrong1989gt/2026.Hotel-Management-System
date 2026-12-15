using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Thêm một nguồn tra cứu mã số thuế (quyết định EInvoice #41).</summary>
public class CreateEInvoiceTaxLookupSourceCommand
{
    [Range(0, 9999, ErrorMessage = "Thứ tự từ 0 đến 9999")]
    public int SortOrder { get; set; }

    [Required(ErrorMessage = "Nhập tên nguồn")]
    [MaxLength(100, ErrorMessage = "Tên nguồn tối đa 100 ký tự")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [EnumDataType(typeof(EInvoiceTaxLookupMethod), ErrorMessage = "Cách gọi không hợp lệ")]
    public EInvoiceTaxLookupMethod Method { get; set; }

    [Required(ErrorMessage = "Nhập địa chỉ gọi")]
    [MaxLength(500, ErrorMessage = "Địa chỉ gọi tối đa 500 ký tự")]
    public string Url { get; set; } = string.Empty;

    [MaxLength(4000, ErrorMessage = "Nội dung gửi tối đa 4000 ký tự")]
    public string? Body { get; set; }

    [Range(1, 30, ErrorMessage = "Thời gian chờ từ 1 đến 30 giây")]
    public int TimeoutSeconds { get; set; } = 10;

    public List<EInvoiceTaxLookupHeaderInput> Headers { get; set; } = [];

    [Required(ErrorMessage = "Chọn trường báo thành công")]
    [MaxLength(200, ErrorMessage = "Đường dẫn tối đa 200 ký tự")]
    public string SuccessPath { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nhập giá trị báo thành công")]
    [MaxLength(200, ErrorMessage = "Giá trị tối đa 200 ký tự")]
    public string SuccessValue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Chọn trường lấy tên")]
    [MaxLength(200, ErrorMessage = "Đường dẫn tối đa 200 ký tự")]
    public string NamePath { get; set; } = string.Empty;

    [Required(ErrorMessage = "Chọn trường lấy địa chỉ")]
    [MaxLength(200, ErrorMessage = "Đường dẫn tối đa 200 ký tự")]
    public string AddressPath { get; set; } = string.Empty;

    [MaxLength(200, ErrorMessage = "Đường dẫn tối đa 200 ký tự")]
    public string? StatusPath { get; set; }

    [MaxLength(200, ErrorMessage = "Đường dẫn tối đa 200 ký tự")]
    public string? EmailPath { get; set; }
}
