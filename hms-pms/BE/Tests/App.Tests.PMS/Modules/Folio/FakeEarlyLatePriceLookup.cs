using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>VW-08 phụ phí GIẢ (ĐỢT 3): ghi lại lời tra (loại 0 đến sớm / 1 về muộn, số phút) và trả kết quả do test quyết định.</summary>
public sealed class FakeEarlyLatePriceLookup : IEarlyLatePriceLookup
{
    /// <summary>Các lời tra đã nhận.</summary>
    public List<EarlyLatePriceRequest> Calls { get; } = [];

    /// <summary>Kết quả trả (mặc định: 50 000, cơ sở EAL).</summary>
    public Func<EarlyLatePriceRequest, EarlyLatePriceResult> Reply { get; set; } = _ => new EarlyLatePriceResult { Price = 50_000m, PriceBasis = EarlyLatePriceResult.EalPriceBasis, ChargedHours = 1 };

    /// <summary>Số LƯỢT gọi: một lượt mang được nhiều lời tra (kiểm «tra một lượt cho cả tập»).</summary>
    public int Rounds { get; private set; }

    /// <inheritdoc />
    public async Task<EarlyLatePriceResult> LookupAsync(EarlyLatePriceRequest request, CancellationToken ct = default) => (await LookupManyAsync([request], ct))[0];

    /// <inheritdoc />
    public Task<IReadOnlyList<EarlyLatePriceResult>> LookupManyAsync(IReadOnlyList<EarlyLatePriceRequest> requests, CancellationToken ct = default)
    {
        Rounds++;
        Calls.AddRange(requests);
        return Task.FromResult<IReadOnlyList<EarlyLatePriceResult>>(requests.Select(Reply).ToList());
    }
}
