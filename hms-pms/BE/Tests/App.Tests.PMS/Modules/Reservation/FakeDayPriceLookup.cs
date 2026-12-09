using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// VW-08 GIẢ (giá ngày): mọi đêm có giá <see cref="Price"/> trừ các ngày trong <see cref="Missing"/> (THIEU_GIA). <see cref="Calls"/> đếm MỌI lời gọi (một ngày hoặc một khoảng);
/// <see cref="RangeCalls"/> đếm riêng lời gọi theo khoảng — để kiểm «MỘT lần mỗi khoảng», không N+1 theo đêm (review #28 đợt 2). Dạng khoảng trả đủ mọi cặp (loại phòng, ngày) như VW-08 thật (R-04-01-44).
/// </summary>
public sealed class FakeDayPriceLookup : IDayPriceLookup
{
    public decimal Price { get; set; } = 500_000m;

    public HashSet<DateTime> Missing { get; } = [];

    public int Calls { get; private set; }

    public int RangeCalls { get; private set; }

    public Task<DayPriceLookupResult> GetDayPriceAsync(DayPriceQuery query, CancellationToken ct = default)
    {
        Calls++;
        var missing = query.Date is { } date && Missing.Contains(date.Date);
        return Task.FromResult(missing
            ? new DayPriceLookupResult { IsAccepted = false, ErrorCode = DayPriceLookupCodes.MissingPrice }
            : new DayPriceLookupResult { IsAccepted = true, Price = Price, IsNET = false });
    }

    public Task<DayPriceRangeResult> GetDayPriceRangeAsync(DayPriceRangeQuery query, CancellationToken ct = default)
    {
        Calls++;
        RangeCalls++;
        if (query.FromDate is not { } from || query.ToDate is not { } to || query.RoomTypeIds is not { Count: > 0 } types || from.Date > to.Date)
            return Task.FromResult(new DayPriceRangeResult { ErrorCode = DayPriceLookupCodes.InputInvalid });
        var rows = new List<DayPriceRangeRow>();
        foreach (var type in types.Distinct().OrderBy(x => x))
            for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
                rows.Add(Missing.Contains(day) ? new DayPriceRangeRow(type, day, null, null, DayPriceLookupCodes.MissingPrice) : new DayPriceRangeRow(type, day, Price, false, null));
        return Task.FromResult(new DayPriceRangeResult { IsAccepted = true, Rows = rows });
    }
}
