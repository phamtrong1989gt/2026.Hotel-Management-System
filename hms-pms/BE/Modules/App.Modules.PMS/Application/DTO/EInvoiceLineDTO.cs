using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng hoá đơn (dựng thử hoặc đã lưu).</summary>
public class EInvoiceLineDTO
{
    /// <summary>Số dòng.</summary>
    public int LineNo { get; set; }

    /// <summary>Mô tả.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Mã hàng.</summary>
    public string? ItemCode { get; set; }

    /// <summary>Đơn vị tính.</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Trước thuế.</summary>
    public decimal AmountBeforeTax { get; set; }

    /// <summary>Loại thuế suất.</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Thuế.</summary>
    public decimal TaxAmount { get; set; }

    /// <summary>Giao dịch nguồn.</summary>
    public int? TransactionId { get; set; }

    /// <summary>Dòng giảm giá.</summary>
    public bool IsDiscountLine { get; set; }

    /// <summary>Số giao dịch nguồn (dòng gộp).</summary>
    public int SourceCount { get; set; }

    /// <summary>Mã giao dịch nguồn của dòng (gửi lại khi điều chỉnh tay).</summary>
    public List<int> SourceTransactionIds { get; set; } = [];

    /// <summary>Loại thuế suất của dòng gốc (nháp điều chỉnh — R-09-03-9).</summary>
    public ETaxRateType? OriginalTaxRateType { get; set; }
}
