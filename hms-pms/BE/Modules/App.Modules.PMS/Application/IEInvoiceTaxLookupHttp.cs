namespace App.Modules.PMS.Application;

/// <summary>Cổng gọi ra ngoài của tra cứu mã số thuế (tách để kiểm thử không chạm mạng).</summary>
public interface IEInvoiceTaxLookupHttp
{
    /// <summary>Gọi nguồn. Không ném vì lỗi mạng / HTTP — trả trong <see cref="EInvoiceTaxLookupHttpResult.Error"/>.</summary>
    Task<EInvoiceTaxLookupHttpResult> SendAsync(EInvoiceTaxLookupHttpRequest request, CancellationToken ct);
}
