using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Tests.PMS.Modules.ChannelOrder;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Sources;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>Đăng ký DI thật của module và job <c>pms.channel.push</c>.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelSyncWiringTests
{
    [Fact]
    public void DangKyDu_KeCaPhuThuocVaJob()
    {
        var module = new ServiceCollection().AddPmsModule();
        Type[] scoped =
        [
            typeof(ChannelRoomNumbers), typeof(ChannelLinkSettingsReader), typeof(ChannelInventoryReader), typeof(ChannelPushRunner), typeof(ChannelAutoPush), typeof(ChannelSyncCleaner),
        ];
        foreach (var type in scoped)
            module.Should().Contain(d => d.ImplementationType == type && d.Lifetime == ServiceLifetime.Scoped, type.Name);
        module.Select(d => d.ImplementationInstance).OfType<RoleServiceRegistration>()
            .Should().ContainSingle(r => r.ServiceType == typeof(IChannelSyncService) && r.ImplementationType == typeof(ChannelSyncService) && r.Role == RepositoryRole.Operational);
        module.Should().Contain(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(ChannelPushScheduler));
    }

    [Fact]
    public async Task Job_ChayTrongNguCanhKhachSan_NhoMocKeoLoi()
    {
        using var rig = new ChannelSyncRig();
        rig.Base.Link.FetchError = App.Modules.PMS.Application.HotelLink.HotelLinkErrorKind.TamThoi;
        rig.Enqueue(rig.Type, 0, 0);
        rig.Hold("DLX", 5, 0);
        using var provider = Host(rig, out var scope);
        var scheduler = new ChannelPushScheduler(provider.GetRequiredService<IServiceScopeFactory>(), provider, scope,
            Options.Create(new ChannelPushOptions()), NullLogger<ChannelPushScheduler>.Instance);
        var start = ChannelSyncClock.Now.AddSeconds(5);

        (await scheduler.TickOnceAsync(start, default)).Should().Be(0);
        rig.DueAgain();
        (await scheduler.TickOnceAsync(start.AddMinutes(31), default)).Should().Be(1, "mốc kéo lỗi được giữ giữa hai nhịp ⇒ quá 30 phút thì đẩy ô giảm");

        rig.Link.Inventory[("DLX", ChannelSyncRig.Night(0))].Should().Be(2);
    }

    [Fact]
    public async Task Job_ChuaCauHinhTaiKhoan_KhongChay()
    {
        using var rig = new ChannelSyncRig();
        rig.Enqueue(rig.Type, 0, 0);
        using var provider = Host(rig, out _);
        var scope = new ChannelHotelScope(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(new NotificationSchedulerOptions()));

        await new ChannelPushScheduler(provider.GetRequiredService<IServiceScopeFactory>(), provider, scope, Options.Create(new ChannelPushOptions()),
            NullLogger<ChannelPushScheduler>.Instance).TickOnceAsync(ChannelSyncClock.Now, default);

        rig.Queue("Status = 0").Should().Be(1);
        rig.Link.Gets.Should().BeEmpty();
    }

    private static ServiceProvider Host(ChannelSyncRig rig, out ChannelHotelScope scope)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped(sp => rig.Side(Department(sp.GetRequiredService<IHttpContextAccessor>())));
        services.AddScoped<IHotelContext>(sp => sp.GetRequiredService<SyncSide>().Orders.Reservation.Hotel);
        services.AddScoped<IChannelAutoPush>(sp => sp.GetRequiredService<SyncSide>().Auto);
        services.AddScoped<IChannelSyncCleaner>(sp => sp.GetRequiredService<SyncSide>().Cleaner);
        services.AddScoped<IHotelRepository>(sp => rig.Base.Hotels(ReservationRig.Dept1));
        var provider = services.BuildServiceProvider();
        scope = new ChannelHotelScope(provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new NotificationSchedulerOptions { RunAsUserId = ReservationRig.ActorId, RunAsRoleCode = "JOB" }));
        return provider;
    }

    private static int Department(IHttpContextAccessor accessor)
    {
        var header = accessor.HttpContext?.Request.Headers["RoleCode"].ToString() ?? string.Empty;
        return int.TryParse(header[(header.LastIndexOf('-') + 1)..], out var id) ? id : ReservationRig.Dept1;
    }
}
