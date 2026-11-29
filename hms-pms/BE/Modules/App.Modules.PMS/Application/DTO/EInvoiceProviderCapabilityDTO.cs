namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ô bảng khả năng (R-09-04-26).</summary>
public class EInvoiceProviderCapabilityDTO
{
    /// <summary>Số khả năng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên khả năng.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Có / không; null khi khả năng là mô tả.</summary>
    public bool? IsSupported { get; set; }

    /// <summary>Mô tả.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Mức bằng chứng của nguồn (CT · VC · TL · KC).</summary>
    public string? Evidence { get; set; }
}
