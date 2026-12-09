using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Dòng hoá đơn đã dựng (THUẦN — chưa là entity). <see cref="Sources"/> chỉ có ở dòng gộp (R-09-01-32).</summary>
public sealed class EInvoiceBuiltLine
{
    /// <summary>Số dòng.</summary>
    public int LineNo { get; set; }

    /// <summary>Mô tả.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Mã hàng.</summary>
    public string? ItemCode { get; set; }

    /// <summary>Đơn vị tính.</summary>
    public string Unit { get; set; } = EInvoiceRules.DefaultUnit;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn giá hiển thị.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Trước thuế.</summary>
    public decimal AmountBeforeTax { get; set; }

    /// <summary>Loại thuế suất.</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Thuế.</summary>
    public decimal TaxAmount { get; set; }

    /// <summary>Giao dịch nguồn (dòng không gộp).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Dòng giảm giá toàn đơn.</summary>
    public bool IsDiscountLine { get; set; }

    /// <summary>Bill của giao dịch nguồn đầu tiên.</summary>
    public EInvoiceBillKey Bill { get; set; }

    /// <summary>Nguồn của dòng gộp.</summary>
    public List<EInvoiceBuiltSource> Sources { get; set; } = [];
}
