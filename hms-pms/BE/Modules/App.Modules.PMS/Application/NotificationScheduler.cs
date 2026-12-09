using System.Globalization;
using System.Security.Claims;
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
/// Job quét lịch MOD-14 chạy TRONG API (DEV CHỐT 1, 5; mẫu <see cref="DeclarationFileSweeper"/>): bật theo <c>Pms:NotificationScheduler:Enabled</c> (mặc định bật); mỗi nhịp một scope DI; mỗi khách sạn đang Sử dụng
/// tới hạn <c>ScanIntervalMinutes</c> thì chạy <see cref="INotificationScheduleRunner.RunAsync"/> (quét + thử lại + dọn đệm + che hết hạn); lỗi một khách sạn không dừng khách sạn khác; báo <see cref="IBackgroundJobRegistry"/> nếu có.
/// <para><b>GAP khung (H1):</b> ngữ cảnh khách sạn chỉ phân giải từ vai trò của request ⇒ mỗi khách sạn chạy trong scope có HttpContext DỰNG TAY mang tài khoản dịch vụ
/// <c>RunAsUserId</c> + header <c>RoleCode</c> = <c>{RunAsRoleCode}-{Hotel.DepartmentMappingId}</c>; <see cref="IHotelContext"/> vẫn kiểm tài khoản giữ vai trò đó ở đơn vị đó (không vượt H1). Chưa cấu hình ⇒ không quét, báo «chưa cấu hình».</para>
/// </summary>
public sealed class NotificationScheduler : BackgroundService
{
    /// <summary>Khoá job ở bảng job nền của lõi.</summary>
    public const string JobKey = "pms.notification.scheduler";

    private readonly IServiceScopeFactory _scopes;
    private readonly IServiceProvider _services;
    private readonly NotificationSchedulerOptions _options;
    private readonly ILogger<NotificationScheduler> _logger;
    private readonly TimeSpan _tick;
    private bool _warnedNotConfigured;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: nhà máy scope, service provider gốc, cấu hình, log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scopes">Nhà máy scope DI.</param>
    /// <param name="services">Service provider gốc (đọc registry job nếu có).</param>
    /// <param name="options">Cấu hình Pms:NotificationScheduler.</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationScheduler(IServiceScopeFactory scopes, IServiceProvider services, IOptions<NotificationSchedulerOptions> options, ILogger<NotificationScheduler> logger)
    {
        _scopes = scopes;
        _services = services;
        _options = options?.Value ?? new NotificationSchedulerOptions();
        _logger = logger;
        _tick = TimeSpan.FromSeconds(Math.Max(30, _options.TickSeconds));
    }

    /// <summary>
    /// Hàm làm gì: MỘT nhịp — duyệt khách sạn đang Sử dụng, chạy lượt của khách sạn tới hạn. Tham số: bây giờ, token huỷ. Trả về: số khách sạn đã chạy. Tác dụng phụ: theo lượt chạy; báo registry. KHÔNG ném (trừ huỷ).
    /// </summary>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Số khách sạn đã chạy.</returns>
    public async Task<int> TickOnceAsync(DateTime now, CancellationToken ct)
    {
        var registry = _services.GetService<IBackgroundJobRegistry>();
        if (_options.RunAsUserId <= 0 || string.IsNullOrWhiteSpace(_options.RunAsRoleCode))
        {
            registry?.ReportResult(JobKey, false, NotificationLogRules.MsgJobNotConfigured + " (Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode)", now.Add(_tick));
            if (!_warnedNotConfigured)
            {
                _warnedNotConfigured = true;
                _logger.LogWarning("Job thông báo: chưa cấu hình tài khoản chạy job — quét tự động, tự thử lại, che hết hạn KHÔNG chạy (GAP H1)");
            }
            return 0;
        }

        var ran = 0;
        var failed = 0;
        try
        {
            List<(int Id, int DepartmentId)> hotels;
            using (var root = _scopes.CreateScope())
            {
                hotels = (await root.ServiceProvider.GetRequiredService<IHotelRepository>().SearchAsync(predicate: x => x.Status, select: x => new { x.Id, x.DepartmentMappingId }, cancellationToken: ct))
                    .Select(x => (x.Id, x.DepartmentMappingId)).ToList();
            }

            foreach (var hotel in hotels)
            {
                try
                {
                    if (await RunHotelAsync(hotel.Id, hotel.DepartmentId, now, ct))
                        ran++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed++;
                    _logger.LogError(ex, "Job thông báo: khách sạn #{HotelId} lỗi — khách sạn khác vẫn chạy", hotel.Id);
                }
            }

            registry?.ReportResult(JobKey, failed == 0, string.Format(CultureInfo.InvariantCulture, "{0} khách sạn đã quét, {1} lỗi", ran, failed), now.Add(_tick));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Job thông báo lỗi — thử lại ở nhịp sau");
            registry?.ReportResult(JobKey, false, ex.GetType().Name, now.Add(_tick));
        }

        return ran;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var registry = _services.GetService<IBackgroundJobRegistry>();
        registry?.Register(JobKey, "Quét nhắc, thử lại và che địa chỉ thông báo", _tick, _options.Enabled);
        if (!_options.Enabled)
            return;
        using var timer = new PeriodicTimer(_tick);
        do
        {
            await TickOnceAsync(AppClock.Now, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>
    /// Hàm làm gì: chạy lượt của MỘT khách sạn trong scope riêng có HttpContext dựng tay (tài khoản dịch vụ, header RoleCode theo đơn vị khách sạn — GAP G1); tài khoản không giữ vai trò ở đơn vị đó ⇒ bỏ qua.
    /// Tham số: khách sạn, đơn vị, bây giờ, token huỷ. Trả về: đã chạy. Tác dụng phụ: theo lượt chạy; trả lại HttpContext cũ.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="departmentId">Đơn vị của khách sạn.</param>
    /// <param name="now">Bây giờ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đã chạy lượt hay không.</returns>
    private async Task<bool> RunHotelAsync(int hotelId, int departmentId, DateTime now, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var previous = accessor.HttpContext;
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", _options.RunAsUserId.ToString(CultureInfo.InvariantCulture))], "pms-notification-job"));
        context.Request.Headers["RoleCode"] = _options.RunAsRoleCode!.Trim() + "-" + departmentId.ToString(CultureInfo.InvariantCulture);
        context.Items[NotificationLogRules.JobContextKey] = true;   // RunIsolatedAsync đổi người thực hiện sang Hệ thống chỉ trong HttpContext dựng tay này
        accessor.HttpContext = context;
        try
        {
            var hotelContext = scope.ServiceProvider.GetRequiredService<IHotelContext>();
            await hotelContext.PrefetchAsync(ct);
            if (await hotelContext.GetHotelIdAsync(ct) != hotelId)
            {
                _logger.LogWarning("Job thông báo: tài khoản dịch vụ không giữ vai trò ở đơn vị của khách sạn #{HotelId} — bỏ qua", hotelId);
                return false;
            }

            var runner = scope.ServiceProvider.GetRequiredService<INotificationScheduleRunner>();
            if (!await runner.IsDueAsync(now, ct))
                return false;
            await runner.RunAsync(maintenance: true, ct);
            return true;
        }
        finally
        {
            accessor.HttpContext = previous;
        }
    }
}
