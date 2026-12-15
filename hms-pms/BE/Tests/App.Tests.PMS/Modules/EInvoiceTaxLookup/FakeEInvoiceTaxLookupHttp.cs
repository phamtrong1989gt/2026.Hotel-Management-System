using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.EInvoiceTaxLookup;

/// <summary>Bộ gọi giả: ghi lại lời gọi, trả kết quả theo tên máy chủ — không chạm mạng.</summary>
public sealed class FakeEInvoiceTaxLookupHttp : IEInvoiceTaxLookupHttp
{
    public List<EInvoiceTaxLookupHttpRequest> Calls { get; } = [];

    public Dictionary<string, EInvoiceTaxLookupHttpResult> Replies { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Task<EInvoiceTaxLookupHttpResult> SendAsync(EInvoiceTaxLookupHttpRequest request, CancellationToken ct)
    {
        Calls.Add(request);
        var host = new Uri(request.Url).Host;
        return Task.FromResult(Replies.TryGetValue(host, out var reply) ? reply : new EInvoiceTaxLookupHttpResult(0, null, EInvoiceTaxLookupRules.MsgConnect));
    }
}
