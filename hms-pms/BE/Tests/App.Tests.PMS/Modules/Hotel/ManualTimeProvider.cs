namespace App.Tests.PMS.Modules.Hotel;

/// <summary>Đồng hồ giả cho <c>HotelResolverCache</c>: thời gian chỉ trôi khi test gọi <see cref="Advance"/> — để thử «hết hạn sau 5 phút» mà không phải chờ.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 11, 22, 8, 0, 0, TimeSpan.Zero);

    /// <summary>Cho đồng hồ chạy tới <paramref name="span"/>.</summary>
    /// <param name="span">Khoảng thời gian trôi qua.</param>
    public void Advance(TimeSpan span) => _now += span;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;
}
