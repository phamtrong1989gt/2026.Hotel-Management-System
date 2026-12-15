namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trường lá của phản hồi «Gọi thử»: đường dẫn và giá trị.</summary>
public class EInvoiceTaxLookupPathDTO
{
    public string Path { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
