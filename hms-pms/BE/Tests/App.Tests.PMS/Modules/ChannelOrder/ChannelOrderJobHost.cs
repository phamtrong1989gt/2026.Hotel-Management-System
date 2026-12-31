using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>
/// Máy chủ thu nhỏ cho job và webhook: mỗi scope DI là một «yêu cầu» có vai trò đọc từ tiêu đề <c>RoleCode</c> do <see cref="ChannelHotelScope"/> gắn;
/// tra mã webhook bằng câu SQL thật trên cùng SQLite.
/// </summary>
public sealed class ChannelOrderJobHost : IDisposable, IDbContextFactory<HotelLookupDbContext>
{
    private readonly ChannelOrderRig _rig;

    public ChannelOrderJobHost(ChannelOrderRig rig, int runAsUserId = ReservationRig.ActorId)
    {
        _rig = rig;
        var services = new ServiceCollection();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped<JobRequest>();
        services.AddScoped<ChannelSide>(sp => _rig.Side(sp.GetRequiredService<JobRequest>().Department));
        services.AddScoped<IHotelContext>(sp => sp.GetRequiredService<ChannelSide>().Reservation.Hotel);
        services.AddScoped<IChannelConnectionStateStore>(sp => sp.GetRequiredService<ChannelSide>().States);
        services.AddScoped<IChannelPullRunner>(sp => sp.GetRequiredService<ChannelSide>().Runner);
        services.AddScoped<IChannelOrderApplier>(sp => sp.GetRequiredService<ChannelSide>().Applier);
        services.AddScoped<IChannelOrderCleaner>(sp => sp.GetRequiredService<ChannelSide>().Cleaner);
        services.AddScoped<IChannelConnectionRepository>(sp => _rig.Connections(sp.GetRequiredService<ChannelSide>()));
        services.AddScoped<IHotelRepository>(sp => _rig.Hotels(sp.GetRequiredService<JobRequest>().Department));
        Provider = services.BuildServiceProvider();
        Scope = new ChannelHotelScope(Provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(new NotificationSchedulerOptions { RunAsUserId = runAsUserId, RunAsRoleCode = "JOB" }));
    }

    public ServiceProvider Provider { get; }

    public ChannelHotelScope Scope { get; }

    public HotelLookupDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<HotelLookupDbContext>().UseSqlite(_rig.Rig.Base.Connection).Options);

    public void Dispose() => Provider.Dispose();

    /// <summary>Đơn vị của scope — đọc một lần từ tiêu đề mà phạm vi job gắn (không có thì đơn vị 1).</summary>
    private sealed class JobRequest
    {
        public JobRequest(IHttpContextAccessor accessor)
        {
            var header = accessor.HttpContext?.Request.Headers["RoleCode"].ToString() ?? string.Empty;
            var at = header.LastIndexOf('-');
            Department = at >= 0 && int.TryParse(header[(at + 1)..], out var id) ? id : ReservationRig.Dept1;
        }

        public int Department { get; }
    }
}
