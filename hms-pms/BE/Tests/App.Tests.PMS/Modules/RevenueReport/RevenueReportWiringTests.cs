using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Nối dây DI và ranh giới của Báo cáo doanh thu (PmsModule; A-84): dịch vụ đăng ký bằng <c>AddRoleService</c> (database Operational); dịch vụ KHÔNG tiêm DbContext (chỉ repository có phạm vi + khung nhìn),
/// KHÔNG có repository riêng (module không sở hữu bảng); cấu hình Xuất tồn tại cho mọi báo cáo (tên tệp export.json — csproj chỉ chép tên này). Đột biến (lessons #3): bỏ dòng đăng ký / xoá tệp cấu hình ⇒ đỏ.
/// </summary>
public sealed class RevenueReportWiringTests
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DichVu_DangKyTheoVaiTroOperational()
        => Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == typeof(IRevenueReportService) && r.ImplementationType == typeof(RevenueReportService) && r.Role == RepositoryRole.Operational);

    [Fact]
    public void DichVu_KhongTiemDbContext_ChiRepositoryVaKhungNhin()
    {
        var parameters = typeof(RevenueReportService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();
        parameters.Should().NotContain(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t) || t.Name.Contains("DbContext", StringComparison.Ordinal));
        parameters.Should().Contain(typeof(ITimeSystemView)).And.Contain(typeof(IReservationAvailability)).And.Contain(typeof(IFolioBalanceView));
    }

    [Theory]
    [InlineData("Occupancy")]
    [InlineData("OccupancyByType")]
    [InlineData("Adr")]
    [InlineData("Revpar")]
    [InlineData("ServiceRevenue")]
    [InlineData("NightAudit")]
    [InlineData("RevenueBySource")]
    public void CauHinhXuat_CoDu_VaKhongCotGhiChu(string folder)
    {
        var path = Path.Combine(RepoPaths.Api, "Export", "RevenueReport", folder, "export.json");
        File.Exists(path).Should().BeTrue(path);
        File.ReadAllText(path).Should().NotContain("\"Note\"", "Ghi chú KHÔNG xuất (R-15-08-24)").And.NotContain("OrdererFullName");
    }
}
