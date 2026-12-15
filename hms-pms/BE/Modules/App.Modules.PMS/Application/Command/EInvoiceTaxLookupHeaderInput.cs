using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Một khoá gửi kèm do màn cấu hình gửi lên. <see cref="Value"/> trống = giữ khoá đã lưu cùng tên.</summary>
public class EInvoiceTaxLookupHeaderInput
{
    [MaxLength(100, ErrorMessage = "Tên khoá tối đa 100 ký tự")]
    public string? Name { get; set; }

    [MaxLength(500, ErrorMessage = "Giá trị khoá tối đa 500 ký tự")]
    public string? Value { get; set; }

    /// <summary>Không để giá trị lọt ra log khi in lệnh.</summary>
    public override string ToString() => Name ?? string.Empty;
}
