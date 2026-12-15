using System.Text.Json.Serialization;

namespace App.Modules.PMS.Application;

/// <summary>Một header gửi kèm khi gọi nguồn tra cứu (chỉ sống trong máy chủ; <see cref="Value"/> không trả về client, không ghi log).</summary>
public sealed record EInvoiceTaxLookupHeader(
    [property: JsonPropertyName("n")] string Name,
    [property: JsonPropertyName("v")] string Value)
{
    /// <summary>Không để giá trị lọt ra log khi in bản ghi.</summary>
    public override string ToString() => Name;
}
