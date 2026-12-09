using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>VW-08 phụ phí GIẢ (ĐỢT 3): ghi lại lời tra (loại 0 đến sớm / 1 về muộn, số phút) và trả kết quả do test quyết định.</summary>
public sealed class FakeEarlyLatePriceLookup : IEarlyLatePriceLookup
{
    /// <summary>Các lời tra đã nhận.</summary>
    public List<EarlyLatePriceRequest> Calls { get; } = [];

    /// <summary>Kết quả trả (mặc định: 50 000, cơ sở EAL).</summary>
    public Func<EarlyLatePriceRequest, EarlyLatePriceResult> Reply { get; set; } = _ => new EarlyLatePriceResult { Price = 50_000m, PriceBasis = EarlyLatePriceResult.EalPriceBasis, ChargedHours = 1 };

    /// <inheritdoc />
    public Task<EarlyLatePriceResult> LookupAsync(EarlyLatePriceRequest request, CancellationToken ct = default)
    {
        Calls.Add(request);
        return Task.FromResult(Reply(request));
    }
}
