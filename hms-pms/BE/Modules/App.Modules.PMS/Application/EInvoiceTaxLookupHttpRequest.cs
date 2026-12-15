using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Một lời gọi tới nguồn tra cứu (địa chỉ và thân đã điền mã số thuế).</summary>
public sealed record EInvoiceTaxLookupHttpRequest(
    EInvoiceTaxLookupMethod Method,
    string Url,
    string? Body,
    IReadOnlyList<EInvoiceTaxLookupHeader> Headers,
    int TimeoutSeconds);
