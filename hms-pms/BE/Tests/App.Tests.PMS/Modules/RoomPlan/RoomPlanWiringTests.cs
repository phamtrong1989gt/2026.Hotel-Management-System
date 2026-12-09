using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// Nối dây DI của Sơ đồ phòng (PmsModule): dịch vụ đăng ký bằng <c>AddRoleService</c> (database Operational — gate L1); điểm nối CMD-01 theo phòng TRỎ VỀ CHÍNH thể hiện <see cref="IReservationService"/>
/// (cùng DbContext / giao dịch / RequestId của #28 — không dựng ReservationService thứ hai); kiểm NA-35 đăng ký INightAuditCheck (thiếu ⇒ Đóng ngày bị chặn KIEM_TRA_KHONG_DANG_KY).
/// Đột biến (lessons #3): bỏ một dòng đăng ký / đổi kiểu ⇒ test này đỏ.
/// </summary>
public sealed class RoomPlanWiringTests
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DichVu_DangKyTheoVaiTroOperational()
    {
        Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == typeof(IRoomPlanService) && r.ImplementationType == typeof(RoomPlanService) && r.Role == RepositoryRole.Operational);
    }

    [Fact]
    public void Cmd01TheoPhong_ChuyenTiepVeDichVuDatPhong()
    {
        var registration = Module.Should().ContainSingle(d => d.ServiceType == typeof(IReservationByRoomCreator)).Subject;
        registration.Lifetime.Should().Be(ServiceLifetime.Scoped);
        registration.ImplementationFactory.Should().NotBeNull("chuyển tiếp về IReservationService đã đăng ký, không tạo thể hiện riêng");
        typeof(ReservationService).Should().Implement<IReservationByRoomCreator>();
    }

    [Fact]
    public void KiemNa35_DaDangKy()
        => Module.Should().Contain(d => d.ServiceType == typeof(INightAuditCheck) && d.ImplementationType == typeof(RoomPlanBlockOverdueNightAuditCheck));
}
