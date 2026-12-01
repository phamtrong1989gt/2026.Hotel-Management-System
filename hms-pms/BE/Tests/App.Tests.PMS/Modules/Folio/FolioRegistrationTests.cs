using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Nối dây DI của module Folio qua đăng ký THẬT của <c>AddPmsModule</c> (bài học #3 — có ĐỘT BIẾN): dịch vụ và hai repository mới có mặt; khoá hàng TX-05 / TX-07 là CÙNG thể hiện <c>TransactionRepository</c> (cùng DbContext / giao dịch của dịch vụ) — KHÔNG phải một đối tượng khác;
/// KHÔNG đăng ký cache danh mục cho entity theo khách sạn (gate HotelScopeArchitectureTests).
/// </summary>
public sealed class FolioRegistrationTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData(typeof(IFolioService))]
    [InlineData(typeof(IFolioRowLock))]
    [InlineData(typeof(IFolioSettingRepository))]
    [InlineData(typeof(IFolioPageInfoRepository))]
    [InlineData(typeof(IFolioBalanceView))]       // ĐỢT 2: VW-06 / VW-22 công bố cho module khác
    [InlineData(typeof(IFolioCheckoutGate))]      // ĐỢT 2: kiểm GATE-03 / GATE-04
    public void DichVuVaRepository_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);

    [Fact]
    public void KhoaHang_LaCungTheHienVoiTransactionRepository_QuaFactory()
    {
        var descriptor = Services.Single(x => x.ServiceType == typeof(IFolioRowLock) && !x.IsKeyedService);

        descriptor.ImplementationFactory.Should().NotBeNull("khoá hàng PHẢI lấy từ ITransactionRepository đã đăng ký (cùng DbContext), không dựng đối tượng riêng");
        typeof(IFolioRowLock).IsAssignableFrom(typeof(TransactionRepository)).Should().BeTrue();
        descriptor.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void FolioService_CaiDatIFolioService_VaKhongCoRepositoryDanhMucCache()
    {
        typeof(IFolioService).IsAssignableFrom(typeof(FolioService)).Should().BeTrue();
        Services.Where(x => x.ServiceType.IsGenericType && x.ServiceType.GetGenericArguments().Any(a => a.Name is "FolioSetting" or "FolioPageInfo") && x.ServiceType.Name.Contains("Cache", StringComparison.Ordinal))
            .Should().BeEmpty("entity theo khách sạn KHÔNG được ICategoryCacheService (cache lõi theo tên kiểu dùng chung mọi khách sạn)");
    }

    [Fact]
    public void ViewVaCong_DatDungThanh_ChiDoc_KhongNhanGhiNhatKyHayGiaoDich()
    {
        Services.Single(x => x.ServiceType == typeof(IFolioBalanceView)).ImplementationType.Should().Be(typeof(FolioBalanceView));
        Services.Single(x => x.ServiceType == typeof(IFolioCheckoutGate)).ImplementationType.Should().Be(typeof(FolioCheckoutGate));
        foreach (var type in new[] { typeof(FolioBalanceView), typeof(FolioCheckoutGate) })
        {
            type.GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).Should().NotContain(["ILogService", "ITransactionExecutor", "IFolioRowLock"], $"{type.Name} CHỈ ĐỌC (R-08-09-2): không nhật ký, không giao dịch, không khoá ghi");
            type.GetMethods().Where(m => m.DeclaringType == type).Select(m => m.Name).Should().NotContain(n => n.StartsWith("Save") || n.StartsWith("Post") || n.StartsWith("Update") || n.StartsWith("Delete"));
        }
    }
}
