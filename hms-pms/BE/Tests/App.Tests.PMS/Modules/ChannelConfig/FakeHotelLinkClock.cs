using App.Modules.PMS.Application.HotelLink;

namespace App.Tests.PMS.Modules.ChannelConfig;

/// <summary>Đồng hồ giả: «chờ» chỉ ghi lại khoảng chờ và đẩy giờ, test không đợi thật.</summary>
public sealed class FakeHotelLinkClock : IHotelLinkClock
{
    public DateTime Now { get; set; } = new(2026, 1, 1, 8, 0, 0);

    public List<TimeSpan> Waits { get; } = [];

    public Task DelayAsync(TimeSpan delay, CancellationToken ct = default)
    {
        Waits.Add(delay);
        Now += delay;
        return Task.CompletedTask;
    }
}
