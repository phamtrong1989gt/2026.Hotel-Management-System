using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng ánh xạ mức thuế (R-09-05-17).</summary>
public class EInvoiceTaxRateMapDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mức thuế (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Loại thuế suất.</summary>
    public ETaxRateType TaxRateType { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }
}
