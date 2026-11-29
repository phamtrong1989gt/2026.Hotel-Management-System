using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Một khoá riêng gửi lên cùng lệnh Thêm / Sửa cấu hình. <see cref="Value"/> CHỈ đi vào: <c>null</c> = giữ · <c>""</c> = xoá · khác = thay (R-09-04-9). Lớp KHÔNG ghi đè <c>ToString</c> nên không in giá trị.
/// </summary>
public class EInvoiceProviderKeyInput
{
    /// <summary>Tên khoá thuộc danh sách của bộ chuyển đổi.</summary>
    [MaxLength(EInvoiceProviderConfigValue.KeyNameMaxLength, ErrorMessage = "Tên khoá tối đa 50 ký tự")]
    public string? KeyName { get; set; }

    /// <summary>Giá trị khoá (bí mật).</summary>
    [MaxLength(EInvoiceProviderConfigValue.ValueMaxLength, ErrorMessage = "Giá trị khoá tối đa 2000 ký tự")]
    public string? Value { get; set; }
}
