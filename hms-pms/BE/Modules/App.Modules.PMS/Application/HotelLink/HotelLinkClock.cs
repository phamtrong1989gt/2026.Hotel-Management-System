using PTCore.Common;

namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Bản chạy thật của <see cref="IHotelLinkClock"/>.</summary>
public sealed class HotelLinkClock : IHotelLinkClock
{
    public DateTime Now => AppClock.UtcNow;   // [giờ-thật] đo giãn cách và hạn mã thông báo

    public Task DelayAsync(TimeSpan delay, CancellationToken ct) => Task.Delay(delay, ct);
}
