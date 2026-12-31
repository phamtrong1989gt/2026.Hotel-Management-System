using PTCore.Common;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Đồng hồ ứng dụng giả: «hôm nay» của khoảng đẩy.</summary>
public sealed class FakeAppClock : IClock
{
    public DateTime Now { get; set; }

    public DateTime UtcNow => Now.ToUniversalTime();

    public DateTimeKind Kind => DateTimeKind.Local;
}
