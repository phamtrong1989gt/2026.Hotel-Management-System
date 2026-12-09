using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Sửa tay MỘT dòng nháp — chỉ Mô tả / Mã hàng / Đơn vị tính (R-09-01-38).</summary>
public class EInvoiceLineInput
{
    /// <summary>Số dòng.</summary>
    [Required(ErrorMessage = "Số dòng không được để trống")]
    public int? LineNo { get; set; }

    /// <summary>Mô tả (≤ 500).</summary>
    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    public string? Description { get; set; }

    /// <summary>Mã hàng (≤ 50).</summary>
    [MaxLength(50, ErrorMessage = "Mã hàng tối đa 50 ký tự")]
    public string? ItemCode { get; set; }

    /// <summary>Đơn vị tính (≤ 50).</summary>
    [MaxLength(50, ErrorMessage = "Đơn vị tính tối đa 50 ký tự")]
    public string? Unit { get; set; }
}
