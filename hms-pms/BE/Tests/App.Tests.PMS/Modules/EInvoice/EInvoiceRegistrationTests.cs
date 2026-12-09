using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Nối dây module Hoá đơn điện tử (#34) — gate kiến trúc, KHÔNG test hành vi (D-32): dịch vụ / repository / khoá hàng (CÙNG thể hiện EInvoiceRepository), bộ chuyển đổi CHỈ giả lập (DEV CHỐT 2),
/// điểm móc EV-12 no-op (DEV CHỐT 3), GATE-11, mọi entity mới có phạm vi khách sạn (A-84).
/// </summary>
public sealed class EInvoiceRegistrationTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData(typeof(IEInvoiceService))]
    [InlineData(typeof(IEInvoiceItemRepository))]
    [InlineData(typeof(IEInvoiceItemSourceRepository))]
    [InlineData(typeof(IEInvoiceReservationRepository))]
    [InlineData(typeof(IEInvoiceTaxSummaryRepository))]
    [InlineData(typeof(IEInvoiceProviderLogRepository))]
    [InlineData(typeof(IEInvoiceProviderRefRepository))]
    [InlineData(typeof(IEInvoiceRowLock))]
    [InlineData(typeof(IEInvoiceAdapterRegistry))]
    [InlineData(typeof(IEInvoiceIssuedPublisher))]
    [InlineData(typeof(EInvoiceBillReader))]
    public void DichVuVaDiemNoi_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);

    [Fact]
    public void KhoaHang_LaCungTheHienVoiEInvoiceRepository_QuaFactory()
    {
        var descriptor = Services.Single(x => x.ServiceType == typeof(IEInvoiceRowLock) && !x.IsKeyedService);
        descriptor.ImplementationFactory.Should().NotBeNull("khoá hàng TX-15 PHẢI lấy từ IEInvoiceRepository đã đăng ký (cùng DbContext / giao dịch)");
        typeof(IEInvoiceRowLock).IsAssignableFrom(typeof(EInvoiceRepository)).Should().BeTrue();
    }

    [Fact]
    public void BoChuyenDoi_ChiCoGiaLap_FailClosedChoMaThat()
    {
        var adapters = Services.Where(x => x.ServiceType == typeof(IEInvoiceAdapter)).Select(x => x.ImplementationType).ToList();
        adapters.Should().Equal([typeof(EInvoiceSimulatorAdapter)], "DEV CHỐT 2: chưa viết bộ thật MINVOICE / FAST / VIETTEL");
        var registry = new EInvoiceAdapterRegistry([new EInvoiceSimulatorAdapter()]);
        registry.Find(EInvoiceProviderAdapters.MInvoice).Should().BeNull();
        registry.Find(EInvoiceProviderAdapters.Fast).Should().BeNull();
        registry.Find(EInvoiceProviderAdapters.Viettel).Should().BeNull();
        new EInvoiceSimulatorAdapter().Capabilities.TestEnvironmentOnly.Should().BeTrue("bộ giả lập chỉ chạy với cấu hình nhãn Thử");
    }

    [Fact]
    public void GATE11_DaDangKyBenKiemHoaDon()
        => Services.Should().Contain(x => x.ServiceType == typeof(ICustomerGateCheck) && x.ImplementationType == typeof(EInvoiceCustomerGateCheck));

    /// <summary>A-146: GATE-12 (4) — MOD-09 đăng ký đúng MỘT bên kiểm «đơn còn bill trong hoá đơn hiệu lực» cho hoàn tác Check-out / Huỷ (scoped, cùng DbContext với ReservationService).</summary>
    [Fact]
    public void GATE12_DaDangKyBenKiemHoaDonChoHoanTac()
        => Services.Where(x => x.ServiceType == typeof(IReservationInvoiceGate) && !x.IsKeyedService).Should().ContainSingle()
            .Which.Should().Match<ServiceDescriptor>(x => x.ImplementationType == typeof(EInvoiceReservationUndoGateCheck) && x.Lifetime == ServiceLifetime.Scoped);

    [Theory]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceItem), typeof(EInvoiceItemRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceItemSource), typeof(EInvoiceItemSourceRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceReservation), typeof(EInvoiceReservationRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceTaxSummary), typeof(EInvoiceTaxSummaryRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceProviderLog), typeof(EInvoiceProviderLogRepository))]
    [InlineData(typeof(App.Modules.PMS.Domain.EInvoiceProviderRef), typeof(EInvoiceProviderRefRepository))]
    public void EntityMoi_CoPhamViKhachSan_RepositoryKeThuaHotelScoped(Type entity, Type repository)
    {
        typeof(IHotelScoped).IsAssignableFrom(entity).Should().BeTrue("A-84: entity có HotelId cài IHotelScoped");
        repository.BaseType!.GetGenericTypeDefinition().Should().Be(typeof(HotelScopedRepository<,>));
    }

    [Fact]
    public void DichVuHoaDon_KhongTiemDbContext()
        => typeof(EInvoiceService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).Should()
            .NotContain(["IPmsDbContext", "DbContext", "OperationalContext"], "A-84 mục 5: dịch vụ không tiêm DbContext");
}
