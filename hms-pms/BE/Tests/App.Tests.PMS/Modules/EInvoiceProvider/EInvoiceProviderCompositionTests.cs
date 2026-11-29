using App.Api.PMS.Persistence;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PTCore.Application;
using PTCore.Host;
using PTCore.Host.Composition;
using PTCore.Modules.Platform.Application.Encryption;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Nối dây: host PMS đăng ký bộ mã hoá cột của lõi (qua <c>AddCoreModules</c> trong <c>CoreStartup</c>) và module đăng ký đủ repository / dịch vụ.</summary>
public sealed class EInvoiceProviderCompositionTests
{
    [Fact]
    public void HostPms_DangKyBoMaHoaCot_VaKhoiTaoLucChay()
    {
        typeof(App.Api.PMS.Startup).BaseType.Should().Be(typeof(CoreStartup<ApplicationContext>), "host PMS đi qua ống dẫn đăng ký của lõi");

        var services = new ServiceCollection().AddCoreModules();

        services.Should().Contain(x => x.ServiceType == typeof(IColumnEncryptor) && x.ImplementationType == typeof(ColumnEncryptor));
        services.Should().Contain(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(ColumnEncryptionInitializer),
            "khởi tạo ColumnEncryptorAccessor trước khi nhận request");
    }

    [Theory]
    [InlineData(typeof(IEInvoiceProviderConfigRepository))]
    [InlineData(typeof(IEInvoiceProviderConfigValueRepository))]
    [InlineData(typeof(IEInvoiceSettingRepository))]
    [InlineData(typeof(IEInvoiceTaxRateMapRepository))]
    [InlineData(typeof(IEInvoiceRepository))]
    [InlineData(typeof(IEInvoiceProviderService))]
    [InlineData(typeof(IEInvoiceTaxRateMapService))]
    public void ModulePms_DangKy(Type service)
        => new ServiceCollection().AddPmsModule().Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);
}
