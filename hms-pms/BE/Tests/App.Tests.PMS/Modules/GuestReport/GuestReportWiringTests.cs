using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>Nối dây của Báo cáo khách: đăng ký DI theo vai trò Operational, KHÔNG tiêm DbContext (chỉ repository + khung nhìn), đủ cấu hình Xuất và KHÔNG cột Ghi chú (OQ-M15-043, DEV CHỐT 4).</summary>
public sealed class GuestReportWiringTests
{
    private static readonly IServiceCollection Module = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DichVu_DangKyTheoVaiTroOperational()
        => Module.Where(d => d.ServiceType == typeof(RoleServiceRegistration) && d.ImplementationInstance is RoleServiceRegistration)
            .Select(d => (RoleServiceRegistration)d.ImplementationInstance!)
            .Should().ContainSingle(r => r.ServiceType == typeof(IGuestReportService) && r.ImplementationType == typeof(GuestReportService) && r.Role == RepositoryRole.Operational);

    [Fact]
    public void DichVu_KhongTiemDbContext_ChiRepositoryVaKhungNhin()
    {
        var parameters = typeof(GuestReportService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();
        parameters.Should().NotContain(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t) || t.Name.Contains("DbContext", StringComparison.Ordinal));
        parameters.Should().Contain(typeof(ITimeSystemView)).And.Contain(typeof(ICustomerDirectory)).And.Contain(typeof(IFolioBalanceView)).And.Contain(typeof(IFolioReceivableView));
    }

    [Theory]
    [InlineData("GuestsByNationality")]
    [InlineData("GuestsByClass")]
    [InlineData("CancelNoShow")]
    [InlineData("StayLength")]
    [InlineData("ServiceUsage")]
    [InlineData("GuestPayments")]
    [InlineData("Orders")]
    public void CauHinhXuat_CoDu_VaKhongCotGhiChu(string folder)
    {
        var path = Path.Combine(RepoPaths.Api, "Export", "GuestReport", folder, "export.json");
        File.Exists(path).Should().BeTrue(path);
        File.ReadAllText(path).Should().NotContain("\"Note\"", "Ghi chú KHÔNG xuất (OQ-M15-043)").And.NotContain("FullName").And.NotContain("Phone");
    }
}
