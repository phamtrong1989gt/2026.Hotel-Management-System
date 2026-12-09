using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>VW-08 giá giờ GIẢ (ĐỢT 3): ghi lại mọi lời tra (để kiểm số phút đã cắt giây, ngày, nhóm nguồn khách) và trả kết quả do test quyết định.</summary>
public sealed class FakeHourPriceLookup : IHourPriceLookup
{
    /// <summary>Các lời tra đã nhận.</summary>
    public List<HourPriceRequest> Calls { get; } = [];

    /// <summary>Kết quả trả cho lời tra (mặc định: giá 150 000, mốc giờ).</summary>
    public Func<HourPriceRequest, HourPriceResult> Reply { get; set; } = _ => new HourPriceResult { Price = 150_000m, PriceBasis = HourPriceResult.HourPriceBasis, ChargedHours = 3 };

    /// <inheritdoc />
    public Task<HourPriceResult> LookupAsync(HourPriceRequest request, CancellationToken ct = default)
    {
        Calls.Add(request);
        return Task.FromResult(Reply(request));
    }
}
