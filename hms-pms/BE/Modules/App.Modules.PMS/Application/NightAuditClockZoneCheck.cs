using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm đồng hồ MỘT lần lúc khởi động (R-11-01-14, A-233): múi giờ máy chủ khác UTC+7 hoặc <c>Clock:Kind</c> = Utc ⇒ ghi log mức Warning. KHÔNG chặn khởi động.
/// </summary>
public sealed class NightAuditClockZoneCheck : IHostedService
{
    private readonly ILogger<NightAuditClockZoneCheck> _logger;
    private readonly IClock? _clock;

    /// <summary>Nhận kênh log và đồng hồ của lõi (chưa đăng ký ⇒ đọc <see cref="AppClock.Kind"/>).</summary>
    public NightAuditClockZoneCheck(ILogger<NightAuditClockZoneCheck> logger, IClock? clock = null)
    {
        _logger = logger;
        _clock = clock;
    }

    /// <summary>Múi giờ của máy chủ — test đổi được.</summary>
    internal Func<TimeSpan> Offset { get; set; } = () => TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (NightAuditDateRules.ClockZoneWarning(Offset(), _clock?.Kind ?? AppClock.Kind) is { } warning)
            _logger.LogWarning("{Warning}", warning);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
