using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>VW-01 GIẢ cho lô: ngày hệ thống theo SỐ LẦN đọc (lần 0, 1, …) — để «đóng ngày» chen giữa hai dòng của lô (ERR-DAY, R-05-03-18).</summary>
public sealed class ScriptedTimeSystemView : ITimeSystemView
{
    private readonly Func<int, DateTime?> _dateAt;

    /// <summary>Hàm làm gì: dựng bản giả. Tham số: <paramref name="dateAt"/> — ngày trả cho lần đọc thứ n (0-based). Trả về: không.</summary>
    /// <param name="dateAt">Ngày theo lần đọc.</param>
    public ScriptedTimeSystemView(Func<int, DateTime?> dateAt) => _dateAt = dateAt;

    /// <summary>Số lần đã đọc.</summary>
    public int Reads { get; private set; }

    /// <inheritdoc />
    public Task<TimeSystemViewDTO?> GetAsync(CancellationToken ct = default)
    {
        var date = _dateAt(Reads++);
        return Task.FromResult(date is null ? null : new TimeSystemViewDTO { HotelId = 1, Date = date.Value });
    }
}
