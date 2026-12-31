using System.Globalization;
using System.Security.Claims;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chạy một việc nền của kênh bán TRONG PHẠM VI một khách sạn bằng tài khoản chạy job (<c>Pms:NotificationScheduler:RunAs*</c>), như <see cref="ChannelReconcileScheduler"/>.
/// Luôn chạy trên luồng ngữ cảnh RIÊNG (không kế thừa AsyncLocal) nên không đụng <c>HttpContext</c> của request gọi nó (webhook).
/// </summary>
public sealed class ChannelHotelScope
{
    private readonly IServiceScopeFactory _scopes;
    private readonly NotificationSchedulerOptions _account;

    public ChannelHotelScope(IServiceScopeFactory scopes, IOptions<NotificationSchedulerOptions> account)
    {
        _scopes = scopes;
        _account = account?.Value ?? new NotificationSchedulerOptions();
    }

    public bool IsConfigured => _account.RunAsUserId > 0 && !string.IsNullOrWhiteSpace(_account.RunAsRoleCode);

    /// <summary><c>false</c> = chưa cấu hình tài khoản, hoặc tài khoản không giữ vai trò ở đơn vị của khách sạn này (việc KHÔNG chạy).</summary>
    public Task<bool> RunAsync(int hotelId, int departmentId, Func<IServiceProvider, CancellationToken, Task> action, CancellationToken ct)
    {
        if (!IsConfigured)
            return Task.FromResult(false);
        if (ExecutionContext.IsFlowSuppressed())
            return Task.Run(() => RunCoreAsync(hotelId, departmentId, action, ct), ct);
        using (ExecutionContext.SuppressFlow())
            return Task.Run(() => RunCoreAsync(hotelId, departmentId, action, ct), ct);
    }

    private async Task<bool> RunCoreAsync(int hotelId, int departmentId, Func<IServiceProvider, CancellationToken, Task> action, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", _account.RunAsUserId.ToString(CultureInfo.InvariantCulture))], "pms-channel-job"));
        context.Request.Headers["RoleCode"] = _account.RunAsRoleCode!.Trim() + "-" + departmentId.ToString(CultureInfo.InvariantCulture);
        accessor.HttpContext = context;
        try
        {
            var hotelContext = scope.ServiceProvider.GetRequiredService<IHotelContext>();
            await hotelContext.PrefetchAsync(ct);
            if (await hotelContext.GetHotelIdAsync(ct) != hotelId)
                return false;
            await action(scope.ServiceProvider, ct);
            return true;
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }
}
