using System.Collections.Concurrent;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Giãn cách hai lần gọi liên tiếp của MỘT khách sạn (R-16-01-19): người sau chờ, không bị từ chối. Đăng ký singleton.</summary>
public sealed class HotelLinkPacer
{
    private readonly IHotelLinkClock _clock;
    private readonly ConcurrentDictionary<int, HotelLinkPacerSlot> _slots = new();

    public HotelLinkPacer(IHotelLinkClock clock)
    {
        _clock = clock;
    }

    /// <summary>Đợi tới lượt của khách sạn; huỷ (dispose) lượt khi lần gọi xong — khoảng cách tính từ lúc đó.</summary>
    public async Task<IDisposable> EnterAsync(int hotelId, TimeSpan gap, CancellationToken ct)
    {
        var slot = _slots.GetOrAdd(hotelId, _ => new HotelLinkPacerSlot(_clock));
        await slot.Gate.WaitAsync(ct);
        try
        {
            if (slot.LastEnd is { } last && last + gap - _clock.Now is var wait && wait > TimeSpan.Zero)
                await _clock.DelayAsync(wait, ct);
            return slot;
        }
        catch
        {
            slot.Gate.Release();
            throw;
        }
    }
}
