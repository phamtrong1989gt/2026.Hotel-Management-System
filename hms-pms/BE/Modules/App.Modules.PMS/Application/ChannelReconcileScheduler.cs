using System.Globalization;
using System.Security.Claims;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Job đối soát kênh bán chạy TRONG API (A-212, mẫu <see cref="NotificationScheduler"/>): mỗi phút một nhịp; khách sạn đang Sử dụng VÀ đang bật «Kết nối kênh bán» có mức nào tới hạn
/// (<see cref="ChannelReconcileRules"/>) thì <see cref="IChannelReconcileRunner"/> xếp khoảng ngày của mức đó vào hàng đợi. KHÔNG gọi kênh.
/// <para>[Rule] Mốc đã chạy chỉ nhớ trong bộ nhớ: API khởi động lại, hoặc khách sạn vừa bật công tắc ⇒ soát TOÀN cửa sổ ở nhịp kế (thay đổi lúc tắt không được ghi).</para>
/// <para>Ngữ cảnh khách sạn chỉ phân giải từ vai trò của request (GAP H1) nên mỗi khách sạn chạy trong scope có HttpContext dựng tay, dùng CHUNG tài khoản chạy job của thông báo
/// (<c>Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode</c>). Chưa cấu hình ⇒ không chạy, báo «chưa cấu hình».</para>
/// </summary>
public sealed class ChannelReconcileScheduler : BackgroundService
{
    public const string JobKey = "pms.channel.reconcile";

    private const string MsgNotConfigured = "Chưa cấu hình tài khoản chạy job (Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode)";

    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly IServiceProvider _services;
    private readonly ChannelReconcileOptions _options;
    private readonly NotificationSchedulerOptions _account;
    private readonly ILogger<ChannelReconcileScheduler> _logger;
    private readonly Dictionary<(int HotelId, ChannelReconcileTier Tier), DateTime> _lastRuns = [];
    private bool _warnedNotConfigured;

    public ChannelReconcileScheduler(IServiceScopeFactory scopes, IServiceProvider services, IOptions<ChannelReconcileOptions> options,
        IOptions<NotificationSchedulerOptions> account, ILogger<ChannelReconcileScheduler> logger)
    {
        _scopes = scopes;
        _services = services;
        _options = options?.Value ?? new ChannelReconcileOptions();
        _account = account?.Value ?? new NotificationSchedulerOptions();
        _logger = logger;
    }

    /// <summary>MỘT nhịp. KHÔNG ném (trừ huỷ).</summary>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số dòng đã xếp vào hàng đợi.</returns>
    public async Task<int> TickOnceAsync(DateTime now, CancellationToken ct)
    {
        var registry = _services.GetService<IBackgroundJobRegistry>();
        var queued = 0;
        var failed = 0;
        try
        {
            List<(int Id, int DepartmentId)> hotels;
            using (var root = _scopes.CreateScope())
            {
                hotels = (await root.ServiceProvider.GetRequiredService<IHotelRepository>()
                        .SearchAsync(predicate: x => x.Status && x.ChannelSyncEnabled == true, select: x => new { x.Id, x.DepartmentMappingId }, cancellationToken: ct))
                    .Select(x => (x.Id, x.DepartmentMappingId)).ToList();
            }

            // Khách sạn vừa tắt ⇒ quên mốc, để lần bật lại soát toàn cửa sổ ngay.
            foreach (var key in _lastRuns.Keys.Where(k => hotels.TrueForAll(h => h.Id != k.HotelId)).ToList())
                _lastRuns.Remove(key);

            if (hotels.Count > 0 && (_account.RunAsUserId <= 0 || string.IsNullOrWhiteSpace(_account.RunAsRoleCode)))
            {
                registry?.ReportResult(JobKey, false, MsgNotConfigured, now.Add(Tick));
                if (!_warnedNotConfigured)
                {
                    _warnedNotConfigured = true;
                    _logger.LogWarning("Job đối soát kênh bán KHÔNG chạy: {Reason}", MsgNotConfigured);
                }
                return 0;
            }

            foreach (var hotel in hotels)
            {
                var due = ChannelReconcileRules.Tiers
                    .Where(t => ChannelReconcileRules.IsDue(t, _lastRuns.TryGetValue((hotel.Id, t), out var last) ? last : null, now))
                    .ToList();
                if (due.Count == 0)
                    continue;
                try
                {
                    if (await RunHotelAsync(hotel.Id, hotel.DepartmentId, due, ct) is not { } written)
                        continue;
                    queued += written;
                    due.ForEach(t => _lastRuns[(hotel.Id, t)] = now);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed++;
                    _logger.LogError(ex, "Job đối soát kênh bán: khách sạn #{HotelId} lỗi — thử lại ở nhịp sau", hotel.Id);
                }
            }

            registry?.ReportResult(JobKey, failed == 0,
                string.Format(CultureInfo.InvariantCulture, "{0} khách sạn bật kênh bán, {1} dòng đã xếp, {2} lỗi", hotels.Count, queued, failed), now.Add(Tick));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Job đối soát kênh bán lỗi — thử lại ở nhịp sau");
            registry?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(Tick));
        }

        return queued;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _services.GetService<IBackgroundJobRegistry>()?.Register(JobKey, "Đối soát phòng trống với kênh bán", Tick, _options.Enabled);
        if (!_options.Enabled)
            return;
        using var timer = new PeriodicTimer(Tick);
        do
        {
            await TickOnceAsync(AppClock.Now, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Chạy trong ngữ cảnh của MỘT khách sạn. Tài khoản chạy job không giữ vai trò ở đơn vị đó, hoặc khách sạn chưa Chạy thật ⇒ <c>null</c> (không ghi mốc).</summary>
    private async Task<int?> RunHotelAsync(int hotelId, int departmentId, IReadOnlyList<ChannelReconcileTier> due, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var previous = accessor.HttpContext;
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", _account.RunAsUserId.ToString(CultureInfo.InvariantCulture))], "pms-channel-job"));
        context.Request.Headers["RoleCode"] = _account.RunAsRoleCode!.Trim() + "-" + departmentId.ToString(CultureInfo.InvariantCulture);
        accessor.HttpContext = context;
        try
        {
            var hotelContext = scope.ServiceProvider.GetRequiredService<IHotelContext>();
            await hotelContext.PrefetchAsync(ct);
            if (await hotelContext.GetHotelIdAsync(ct) != hotelId)
            {
                _logger.LogWarning("Job đối soát kênh bán: tài khoản chạy job không giữ vai trò ở đơn vị của khách sạn #{HotelId} — bỏ qua", hotelId);
                return null;
            }

            // R-16-04-10: chưa Chạy thật thì không xếp (không ghi mốc, chuyển Chạy thật xong là soát ngay); khoảng theo «Số ngày đẩy trước» của khách sạn.
            var connection = await scope.ServiceProvider.GetRequiredService<IChannelConnectionRepository>().GetRowAsync(ct);
            if (connection is null || connection.Mode != EChannelMode.Live)
                return null;

            return await scope.ServiceProvider.GetRequiredService<IChannelReconcileRunner>().EnqueueAsync(due, connection.PushDays, ct);
        }
        finally
        {
            accessor.HttpContext = previous;
        }
    }
}
