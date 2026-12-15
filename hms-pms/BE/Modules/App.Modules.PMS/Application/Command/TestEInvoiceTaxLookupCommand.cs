using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>«Gọi thử» một lời khai nguồn chưa cần lưu.</summary>
public class TestEInvoiceTaxLookupCommand
{
    /// <summary>Nguồn đang sửa — để dùng lại khoá đã lưu (chỉ khi cách gọi, địa chỉ và nội dung gửi KHÔNG đổi so với bản đã lưu) và để máy chủ ghi kết quả gọi thử.</summary>
    public int? Id { get; set; }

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

    [Required(ErrorMessage = "Nhập mã số thuế để gọi thử")]
    [MaxLength(20, ErrorMessage = "Mã số thuế tối đa 20 ký tự")]
    public string TaxCode { get; set; } = string.Empty;
}
