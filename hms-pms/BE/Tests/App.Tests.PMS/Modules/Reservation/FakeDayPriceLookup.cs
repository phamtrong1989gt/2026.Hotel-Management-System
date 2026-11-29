using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>VW-08 GIẢ (giá ngày): mọi đêm có giá <see cref="Price"/> trừ các ngày trong <see cref="Missing"/> (THIEU_GIA); đếm số lần gọi để kiểm «MỘT lần mỗi (loại phòng, nhóm, đêm)».</summary>
public sealed class FakeDayPriceLookup : IDayPriceLookup
{
    public decimal Price { get; set; } = 500_000m;

    public HashSet<DateTime> Missing { get; } = [];

    public int Calls { get; private set; }

    public Task<DayPriceLookupResult> GetDayPriceAsync(DayPriceQuery query, CancellationToken ct = default)
    {
        Calls++;
        var missing = query.Date is { } date && Missing.Contains(date.Date);
        return Task.FromResult(missing
            ? new DayPriceLookupResult { IsAccepted = false, ErrorCode = DayPriceLookupCodes.MissingPrice }
            : new DayPriceLookupResult { IsAccepted = true, Price = Price, IsNET = false });
    }

    public Task<DayPriceRangeResult> GetDayPriceRangeAsync(DayPriceRangeQuery query, CancellationToken ct = default)
        => Task.FromResult(new DayPriceRangeResult { IsAccepted = true });
}
