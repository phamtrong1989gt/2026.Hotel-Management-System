using System.Collections.Concurrent;
using App.Modules.PMS.Application.HotelLink;

namespace App.Modules.PMS.Application;

/// <summary>Chặn bấm dồn: mỗi việc tối đa một lần trong một khoảng cho mỗi khách sạn (R-16-01-10, R-16-02-10). Đăng ký singleton.</summary>
public sealed class ChannelActionThrottle
{
    public static readonly TimeSpan Gap = TimeSpan.FromSeconds(5);

    private readonly IHotelLinkClock _clock;
    private readonly ConcurrentDictionary<(int HotelId, string Action), DateTime> _last = new();

    public ChannelActionThrottle(IHotelLinkClock clock)
    {
        _clock = clock;
    }

    public bool TryEnter(int hotelId, string action)
    {
        var now = _clock.Now;
        var key = (hotelId, action);
        while (true)
        {
            if (!_last.TryGetValue(key, out var last))
            {
                if (_last.TryAdd(key, now))
                    return true;
                continue;
            }

            if (now - last < Gap)
                return false;
            if (_last.TryUpdate(key, now, last))
                return true;
        }
    }
}
