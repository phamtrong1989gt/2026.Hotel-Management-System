namespace App.Modules.PMS.Application.DTO;

/// <summary>Thông tin người mua tìm được theo mã số thuế.</summary>
public class EInvoiceTaxLookupResultDTO
{
    public string TaxCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Status { get; set; }
    public string? Email { get; set; }
    public string SourceName { get; set; } = string.Empty;
}
