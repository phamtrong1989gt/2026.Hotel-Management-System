using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Job <c>pms.channel.pull</c> (F-16-06): nhịp 1 phút, mỗi khách sạn đang bật Hotel Link tới hạn thì chạy một lượt <see cref="IChannelPullRunner"/>
/// (webhook đã xin ⇒ kéo ngay ở nhịp này); tắt «Kéo đơn» thì chỉ áp đơn đang chờ. Mỗi ngày một lần xoá dữ liệu khách quá 30 ngày (mọi khách sạn đang Sử dụng).
/// </summary>
public sealed class ChannelPullScheduler : BackgroundService
{
    public const string JobKey = "pms.channel.pull";

    private const string MsgNotConfigured = "Chưa cấu hình tài khoản chạy job (Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode)";

    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);

    // Nhịp hẹn giờ lệch vài giây ⇒ «mỗi 1 phút» không được thành 2 phút.
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopes;
    private readonly IServiceProvider _services;
    private readonly ChannelHotelScope _hotelScope;
    private readonly ChannelPullOptions _options;
    private readonly ILogger<ChannelPullScheduler> _logger;
    private readonly Dictionary<int, DateTime> _cleanedOn = [];
    private readonly HashSet<int> _noRole = [];
    private bool _warnedNotConfigured;

    public ChannelPullScheduler(IServiceScopeFactory scopes, IServiceProvider services, ChannelHotelScope hotelScope, IOptions<ChannelPullOptions> options,
        ILogger<ChannelPullScheduler> logger)
    {
        _scopes = scopes;
        _services = services;
        _hotelScope = hotelScope;
        _options = options?.Value ?? new ChannelPullOptions();
        _logger = logger;
    }

    /// <summary>Một nhịp; trả số đơn mới đã nhận.</summary>
    public async Task<int> TickOnceAsync(DateTime now, CancellationToken ct)
    {
        var registry = _services.GetService<IBackgroundJobRegistry>();
        var received = 0;
        var failed = 0;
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
                        _logger.LogWarning("Job nhận đơn kênh bán KHÔNG chạy: {Reason}", MsgNotConfigured);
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
                    var ran = await _hotelScope.RunAsync(hotel.Id, hotel.DepartmentId, async (services, token) =>
                    {
                        if (hotel.Channel)
                        {
                            var result = await PullHotelAsync(services, now, token);
                            received += result?.NewOrders ?? 0;
                            if (result?.Outcome == ChannelPullOutcome.Failed)
                                failed++;
                        }

                        if (clean)
                        {
                            await services.GetRequiredService<IChannelOrderCleaner>().ClearExpiredAsync(token);
                            _cleanedOn[hotel.Id] = now.Date;
                        }
                    }, ct);
                    if (ran)
                        _noRole.Remove(hotel.Id);
                    else if (hotel.Channel)
                    {
                        failed++;
                        if (_noRole.Add(hotel.Id))   // chỉ ghi khi đổi tình trạng, không mỗi phút
                            _logger.LogWarning("Job nhận đơn kênh bán: tài khoản chạy job không giữ vai trò ở khách sạn #{HotelId} — bỏ qua", hotel.Id);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed++;
                    // Chỉ ghi loại lỗi: lỗi ghi CSDL có thể mang giá trị của cột chứa dữ liệu khách (R-16-06-14).
                    _logger.LogError("Job nhận đơn kênh bán: khách sạn #{HotelId} lỗi ({Error}) — thử lại ở nhịp sau", hotel.Id, ex.GetType().Name);
                }
            }

            if (channelHotels > 0)
                registry?.ReportResult(JobKey, failed == 0,
                    string.Format(CultureInfo.InvariantCulture, "{0} khách sạn bật kênh bán, {1} đơn mới, {2} lỗi", channelHotels, received, failed), now.Add(Tick));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning("Job nhận đơn kênh bán lỗi ({Error}) — thử lại ở nhịp sau", ex.GetType().Name);
            registry?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(Tick));
        }

        return received;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _services.GetService<IBackgroundJobRegistry>()?.Register(JobKey, "Nhận đơn từ kênh bán", Tick, _options.Enabled);
        if (!_options.Enabled)
            return;
        using var timer = new PeriodicTimer(Tick);
        do
        {
            await TickOnceAsync(AppClock.Now, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private static async Task<ChannelPullResult?> PullHotelAsync(IServiceProvider services, DateTime now, CancellationToken ct)
    {
        var row = await services.GetRequiredService<IChannelConnectionRepository>().GetRowAsync(ct);
        if (row is null)
            return null;
        if (!row.PullEnabled)
        {
            // Tắt kéo đơn (kể cả webhook): đơn đã nhận vẫn được thử áp lại.
            await services.GetRequiredService<IChannelOrderApplier>().ApplyDueAsync(null, ct);
            return null;
        }

        var state = await services.GetRequiredService<IChannelConnectionStateStore>().GetAsync(ct);
        EChannelReceivedVia via;
        if (state?.PullRequestedAt is not null)
            via = EChannelReceivedVia.Webhook;
        else if (state?.LastPullAt is not { } last || now - last >= TimeSpan.FromMinutes(Math.Max(1, row.PullIntervalMinutes)) - Slack)
            via = EChannelReceivedVia.Schedule;
        else
            return null;

        return await services.GetRequiredService<IChannelPullRunner>().RunAsync(via, ct);
    }
}
