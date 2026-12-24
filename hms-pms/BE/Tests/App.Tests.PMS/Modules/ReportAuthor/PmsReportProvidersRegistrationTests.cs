using App.Api.PMS.Composition;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.ReportCenter.Application.Query;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// Hai nhà cung cấp của PMS phải là bản ĐƯỢC DÙNG khi host dựng DI: lõi đăng ký bản mặc định bằng <c>TryAdd</c> (phạm vi mặc định lấy từ người dùng — KHÔNG phải khách sạn; đầu trang mặc định không có địa chỉ / mã số thuế),
/// nên nếu ai đó xoá hoặc dời dòng đăng ký của PMS lên TRƯỚC <c>AddReportCenterModule</c>, báo cáo tự tạo sẽ lặng lẽ chạy sai phạm vi. Ở đây khoá lại: bản đăng ký CUỐI CÙNG phải là của PMS.
/// </summary>
public sealed class PmsReportProvidersRegistrationTests
{
    [Fact]
    public void Pham_vi_bao_cao_la_ban_cua_PMS()
    {
        var services = Build();

        services.Last(d => d.ServiceType == typeof(IReportScopeProvider)).ImplementationType.Should().Be<PmsReportScopeProvider>("bản đăng ký sau cùng thắng; bản mặc định của lõi không biết khách sạn");
        services.Single(d => d.ServiceType == typeof(IReportScopeProvider) && d.ImplementationType == typeof(PmsReportScopeProvider)).Lifetime.Should().Be(ServiceLifetime.Scoped, "phụ thuộc IHotelContext (theo request)");
    }

    [Fact]
    public void Dau_trang_bao_cao_la_ban_cua_PMS()
    {
        var services = Build();

        services.Last(d => d.ServiceType == typeof(IReportHeaderProvider)).ImplementationType.Should().Be<PmsReportHeaderProvider>();
        services.Single(d => d.ServiceType == typeof(IReportHeaderProvider) && d.ImplementationType == typeof(PmsReportHeaderProvider)).Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    private static ServiceCollection Build()
    {
        var services = new ServiceCollection();
        services.AddAppModules(isDevelopment: false);
        return services;
    }
}
