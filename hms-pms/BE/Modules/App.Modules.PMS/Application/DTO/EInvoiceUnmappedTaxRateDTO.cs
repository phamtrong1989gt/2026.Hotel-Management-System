using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mức thuế của giao dịch doanh thu chưa có ánh xạ (R-09-05-16).</summary>
public class EInvoiceUnmappedTaxRateDTO
{
    /// <summary>Mức thuế (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Số giao dịch.</summary>
    public int TransactionCount { get; set; }

    /// <summary>Ánh xạ được (0, 5, 8, 10); false = «sửa tay trên hoá đơn», không nút Thêm ánh xạ.</summary>
    public bool CanMap { get; set; }

    /// <summary>Loại gán được cho mức này.</summary>
    public List<ETaxRateType> AllowedTypes { get; set; } = [];
}
