using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng tổng hợp thuế (R-09-01-17).</summary>
public class EInvoiceTaxSummaryDTO
{
    /// <summary>Loại thuế suất.</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Tổng trước thuế.</summary>
    public decimal TotalAmountBeforeTax { get; set; }

    /// <summary>Tổng thuế.</summary>
    public decimal TotalTaxAmount { get; set; }
}
