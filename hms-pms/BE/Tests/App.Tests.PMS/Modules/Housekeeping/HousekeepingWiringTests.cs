using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.Housekeeping;

/// <summary>
/// Nối dây DI của module Buồng phòng (PmsModule): ba bên nhận K66 ĐĂNG KÝ đúng kiểu sự kiện bằng <c>AddRoleService</c> (nhật ký cùng database Operational — gate L1), dịch vụ + khoá hàng + hai repository lô.
/// Đột biến (A-117 mục 6, lessons #3): bỏ một dòng đăng ký / đổi kiểu sự kiện ⇒ test này đỏ (bên nhận không còn được <c>InProcessEventPublisher</c> gọi).
/// </summary>
public sealed class HousekeepingWiringTests
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    private static List<RoleServiceRegistration> Roles => Module
        .Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
        .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
        .ToList();

    [Theory]
    [InlineData(typeof(IEventHandler<ReservationRoomCheckedOutEvent>), typeof(HousekeepingCheckedOutHandler))]
    [InlineData(typeof(IEventHandler<ReservationRoomMovedEvent>), typeof(HousekeepingRoomMovedHandler))]
    [InlineData(typeof(IEventHandler<NightAuditClosedEvent>), typeof(HousekeepingDayClosedHandler))]
    [InlineData(typeof(IEventHandler<ReservationRoomCheckOutUndoneEvent>), typeof(HousekeepingCheckOutUndoneHandler))]   // K67 (A-146)
    [InlineData(typeof(IHousekeepingService), typeof(HousekeepingService))]
    public void DangKyTheoVaiTroOperational(Type service, Type implementation)
    {
        Roles.Should().ContainSingle(r => r.ServiceType == service && r.ImplementationType == implementation && r.Role == RepositoryRole.Operational);
        Module.Should().Contain(d => d.ServiceType == service && d.Lifetime == ServiceLifetime.Scoped, "bên nhận dùng chung DbContext / giao dịch của nơi phát");
    }

    [Fact]
    public void KhoaHang_VaHaiRepositoryLo_DaDangKy()
    {
        Module.Should().Contain(d => d.ServiceType == typeof(IHousekeepingRowLock));
        Module.Should().Contain(d => d.ServiceType == typeof(IBatchOperationRepository));
        Module.Should().Contain(d => d.ServiceType == typeof(IBatchOperationItemRepository));
    }
}
