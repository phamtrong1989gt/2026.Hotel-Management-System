using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>VW-08 GIẢ (giá giờ): <see cref="HasTier"/> false ⇒ <c>THIEU_MOC_GIO</c>.</summary>
public sealed class FakeHourPriceLookup : IHourPriceLookup
{
    public bool HasTier { get; set; } = true;

    public Task<HourPriceResult> LookupAsync(HourPriceRequest request, CancellationToken ct = default)
        => Task.FromResult(HasTier
            ? new HourPriceResult { Price = 100_000m, IsNET = false, PriceBasis = HourPriceResult.HourPriceBasis }
            : new HourPriceResult { Reason = HourPriceResult.MissingTier, Message = "Chưa có bảng giá giờ" });

    /// <inheritdoc />
    public async Task<IReadOnlyList<HourPriceResult>> LookupManyAsync(IReadOnlyList<HourPriceRequest> requests, CancellationToken ct = default)
        => await Task.WhenAll(requests.Select(x => LookupAsync(x, ct)));
}
