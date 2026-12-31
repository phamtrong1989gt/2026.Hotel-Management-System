using System.Diagnostics;
using System.Globalization;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Job <c>pms.channel.push</c> (F-16-04): nhịp 1 phút; khách sạn đang bật Hotel Link tới hạn «đẩy mỗi n phút» thì chạy <see cref="IChannelAutoPush"/> trong ngữ cảnh của khách sạn đó.
/// Mỗi ngày một lần dọn hàng đợi và nhật ký cũ (mọi khách sạn đang Sử dụng).
/// </summary>
public sealed class ChannelPushScheduler : BackgroundService
{
    public const string JobKey = "pms.channel.push";

    private const string MsgNotConfigured = "Chưa cấu hình tài khoản chạy job (Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode)";

    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly IServiceProvider _services;
    private readonly ChannelHotelScope _hotelScope;
    private readonly ChannelPushOptions _options;
    private readonly ILogger<ChannelPushScheduler> _logger;
    private readonly Dictionary<int, DateTime> _pullFailingSince = [];
    private readonly Dictionary<int, DateTime> _cleanedOn = [];
    private readonly HashSet<int> _unreachable = [];
    private bool _warnedNotConfigured;

    public ChannelPushScheduler(IServiceScopeFactory scopes, IServiceProvider services, ChannelHotelScope hotelScope, IOptions<ChannelPushOptions> options,
        ILogger<ChannelPushScheduler> logger)
    {
        _scopes = scopes;
        _services = services;
        _hotelScope = hotelScope;
        _options = options?.Value ?? new ChannelPushOptions();
        _logger = logger;
    }

    /// <summary>Một nhịp; trả số ô đã đẩy.</summary>
    public async Task<int> TickOnceAsync(DateTime now, CancellationToken ct)
    {
        var registry = _services.GetService<IBackgroundJobRegistry>();
        var pushed = 0;
        var failed = 0;
        var watch = Stopwatch.StartNew();
        try
        {
            List<(int Id, int DepartmentId, bool Channel)> hotels;
            using (var root = _scopes.CreateScope())
            {
                hotels = (await root.ServiceProvider.GetRequiredService<IHotelRepository>()
                        .SearchAsync(predicate: x => x.Status, select: x => new { x.Id, x.DepartmentMappingId, x.ChannelSyncEnabled }, cancellationToken: ct))
                    .Select(x => (x.Id, x.DepartmentMappingId, x.ChannelSyncEnabled == true)).ToList();
            }

            var channelHotels = hotels.Count(x => x.Channel);
            if (!_hotelScope.IsConfigured)
            {
                if (channelHotels > 0)
                {
                    registry?.ReportResult(JobKey, false, MsgNotConfigured, now.Add(Tick));
                    if (!_warnedNotConfigured)
                    {
                        _warnedNotConfigured = true;
                        _logger.LogWarning("Job đẩy phòng trống KHÔNG chạy: {Reason}", MsgNotConfigured);
                    }
                }

                return 0;
            }

            foreach (var hotel in hotels)
            {
                var clean = !_cleanedOn.TryGetValue(hotel.Id, out var day) || day != now.Date;
                if (!hotel.Channel && !clean)
                    continue;
                try
                {
                    // Giờ lấy riêng cho từng khách sạn: khách sạn trước đẩy lâu không làm lệch mốc của khách sạn sau.
                    var hotelNow = now + watch.Elapsed;
                    var reached = await _hotelScope.RunAsync(hotel.Id, hotel.DepartmentId, async (services, token) =>
                    {
                        if (hotel.Channel)
                        {
                            DateTime? since = _pullFailingSince.TryGetValue(hotel.Id, out var at) ? at : null;
                            var result = await services.GetRequiredService<IChannelAutoPush>().RunAsync(hotelNow, since, token);
                            pushed += result.Cells;
                            if (result.PullFailing)
                                _pullFailingSince[hotel.Id] = since ?? hotelNow;
                            else if (result.Ran)
                                _pullFailingSince.Remove(hotel.Id);
                            if (!result.Ok)
                                failed++;
                        }

                        if (clean)
                        {
                            await services.GetRequiredService<IChannelSyncCleaner>().CleanAsync(hotelNow, token);
                            _cleanedOn[hotel.Id] = now.Date;
                        }
                    }, ct);
                    if (!hotel.Channel)
                        continue;
                    if (reached)
                    {
                        if (_unreachable.Remove(hotel.Id))
                            _logger.LogInformation("Job đẩy phòng trống: đã chạy lại được cho khách sạn #{HotelId}", hotel.Id);
                        continue;
                    }

                    failed++;
                    if (_unreachable.Add(hotel.Id))
                        _logger.LogWarning("Job đẩy phòng trống: tài khoản chạy job không giữ vai trò ở đơn vị của khách sạn #{HotelId} — không đẩy", hotel.Id);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed++;
                    _logger.LogError(ex, "Job đẩy phòng trống: khách sạn #{HotelId} lỗi — thử lại ở nhịp sau", hotel.Id);
                }
            }

            if (channelHotels > 0)
                registry?.ReportResult(JobKey, failed == 0,
                    string.Format(CultureInfo.InvariantCulture, "{0} khách sạn bật kênh bán, {1} ô đã đẩy, {2} lỗi", channelHotels, pushed, failed), now.Add(Tick));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Job đẩy phòng trống lỗi — thử lại ở nhịp sau");
            registry?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(Tick));
        }

        return pushed;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _services.GetService<IBackgroundJobRegistry>()?.Register(JobKey, "Đẩy phòng trống lên kênh bán", Tick, _options.Enabled);
        if (!_options.Enabled)
            return;
        using var timer = new PeriodicTimer(Tick);
        do
        {
            await TickOnceAsync(AppClock.Now, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
