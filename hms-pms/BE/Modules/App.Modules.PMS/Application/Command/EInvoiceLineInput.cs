using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// MỘT dòng nháp do người dùng gửi. Sửa thường: chỉ Mô tả / Mã hàng / Đơn vị tính của dòng <see cref="LineNo"/> (R-09-01-38).
/// Điều chỉnh tay (quyết định #39): gửi ĐỦ mọi dòng sau sửa, kèm số lượng, đơn giá, trước thuế, loại thuế, thuế và giao dịch nguồn của dòng.
/// </summary>
public class EInvoiceLineInput
{
    /// <summary>Số dòng đang hiện (trống = dòng mới thêm khi điều chỉnh tay).</summary>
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

    /// <summary>Số lượng (điều chỉnh tay).</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Đơn giá (điều chỉnh tay).</summary>
    public decimal? UnitPrice { get; set; }

    /// <summary>Tiền trước thuế, đồng nguyên (điều chỉnh tay).</summary>
    public decimal? AmountBeforeTax { get; set; }

    /// <summary>Loại thuế suất (điều chỉnh tay).</summary>
    public ETaxRateType? TaxRateType { get; set; }

    /// <summary>Tiền thuế, đồng nguyên (điều chỉnh tay).</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Trần số giao dịch nguồn gắn với MỘT dòng (đủ cho 100 đơn × 100 giao dịch; chặn gói tin khổng lồ).</summary>
    public const int MaxSourceTransactionIds = 10_000;

    /// <summary>Giao dịch nguồn gắn với dòng (điều chỉnh tay) — máy chủ chỉ nhận mã thuộc các bill đang chọn.</summary>
    [MaxLength(MaxSourceTransactionIds, ErrorMessage = "Một dòng gắn tối đa 10.000 giao dịch nguồn")]
    public List<int>? SourceTransactionIds { get; set; }
}
