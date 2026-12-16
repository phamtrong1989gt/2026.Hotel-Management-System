using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Nối dây DI và ranh giới của Báo cáo vận hành (PmsModule; A-84): dịch vụ đăng ký bằng <c>AddRoleService</c> (database Operational); dịch vụ KHÔNG tiêm DbContext (chỉ repository có phạm vi + khung nhìn công bố);
/// cấu hình Xuất tồn tại cho mọi báo cáo có Xuất (tên tệp export.json) và KHÔNG có cột Ghi chú / liên hệ. Đột biến (lessons #3): bỏ dòng đăng ký / đổi tên thư mục ⇒ đỏ.
/// </summary>
public sealed class OperationsReportWiringTests
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DichVu_DangKyTheoVaiTroOperational()
        => Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == typeof(IOperationsReportService) && r.ImplementationType == typeof(OperationsReportService) && r.Role == RepositoryRole.Operational);

    [Fact]
    public void DichVuGoiB_DangKyTheoVaiTroOperational_KhongTiemDbContext()
    {
        Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == typeof(IOperationsReportOverviewService) && r.ImplementationType == typeof(OperationsReportOverviewService) && r.Role == RepositoryRole.Operational);
        typeof(OperationsReportOverviewService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType)
            .Should().NotContain(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t) || t.Name.Contains("DbContext", StringComparison.Ordinal));
    }

    [Fact]
    public void DichVu_KhongTiemDbContext_ChiRepositoryVaKhungNhin()
    {
        var parameters = typeof(OperationsReportService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();
        parameters.Should().NotContain(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t) || t.Name.Contains("DbContext", StringComparison.Ordinal));
        parameters.Should().Contain(typeof(ITimeSystemView)).And.Contain(typeof(IReservationAvailability)).And.Contain(typeof(IFolioBalanceView))
            .And.Contain(typeof(IFolioReceivableView)).And.Contain(typeof(ICustomerDirectory)).And.Contain(typeof(IDeclarationService));
    }

    [Theory]
    [InlineData("GuestLedger")]
    [InlineData("Deposit")]
    [InlineData("CityLedger")]
    [InlineData("ArrivalDeparture")]
    [InlineData("ArrivalDepartureGroup")]
    [InlineData("DailyFlash")]
    [InlineData("Stock")]
    [InlineData("InternalControl")]
    public void CauHinhXuat_CoDu_VaKhongCotGhiChu(string folder)
    {
        var path = Path.Combine(RepoPaths.Api, "Export", "OperationsReport", folder, "export.json");
        File.Exists(path).Should().BeTrue(path);
        var text = File.ReadAllText(path);
        text.Should().NotContain("\"Note\"", "Ghi chú biến động kho KHÔNG xuất (R-15-09-23)").And.NotContain("Phone").And.NotContain("IdentificationCard");
    }
}
