namespace App.Modules.PMS.Application.DTO;

/// <summary>Toàn bộ màn Ánh xạ mức thuế (R-09-05-9, -16, -17).</summary>
public class EInvoiceTaxRateMapOverviewDTO
{
    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Ánh xạ, mức tăng dần, đủ dòng.</summary>
    public List<EInvoiceTaxRateMapDTO> Items { get; set; } = [];

    /// <summary>Mức chưa ánh xạ, tăng dần.</summary>
    public List<EInvoiceUnmappedTaxRateDTO> Unmapped { get; set; } = [];

    /// <summary>Còn thiếu ít nhất một trong ba mức 5, 8, 10.</summary>
    public bool CanSeedDefault { get; set; }
}
