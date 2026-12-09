using App.Modules.PMS;
using App.Modules.PMS.Application;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.EInvoiceLog;

/// <summary>
/// Gate nối dây của module #35 (F-09-06; DEV CHỐT 2, A-147): dịch vụ tra cứu, NA-30 trong GATE-05, VW-12, GATE-07 / GATE-09 phần hoá đơn (bản thật của MOD-09 đè bản mặc định «không vướng» của Folio),
/// Folio nhận cổng qua tham số TUỲ CHỌN. Mỗi test bắt đột biến: bỏ dòng đăng ký / đổi kiểu cài đặt / đổi thứ tự (bản mặc định đứng sau) / đổi mã kiểm ⇒ đỏ.
/// </summary>
public sealed class EInvoiceLogRegistrationTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData(typeof(IEInvoiceLogService))]
    [InlineData(typeof(EInvoiceNightCheckQuery))]
    [InlineData(typeof(IEInvoiceReportView))]
    public void DichVu_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);

    [Fact]
    public void VW12_CaiDatCuaMod09()
        => Services.Single(x => x.ServiceType == typeof(IEInvoiceReportView) && !x.IsKeyedService).ImplementationType.Should().Be(typeof(EInvoiceReportView));

    [Fact]
    public void NA30_DaDangKyVaoGate05_DungMa()
    {
        Services.Should().Contain(x => x.ServiceType == typeof(INightAuditCheck) && x.ImplementationType == typeof(EInvoiceNightAuditCheck) && x.Lifetime == ServiceLifetime.Scoped);
        var check = new EInvoiceNightAuditCheck(null!);
        check.Descriptor.Should().Be(new NightAuditCheckDescriptor("NA-30", "MOD-09", NightAuditGate.Close));
        check.SupportsScan.Should().BeTrue("R-09-06-53: Rà soát chạy phần (a)");
    }

    [Fact]
    public void Gate0709_BanThatCuaMod09_DangKySauCung_DeBanMacDinh()
    {
        var gates = Services.Where(x => x.ServiceType == typeof(IFolioInvoiceLockGate) && !x.IsKeyedService).ToList();
        gates.Select(x => x.ImplementationType).Should().Equal([typeof(NoFolioInvoiceLockGate), typeof(EInvoiceFolioLockGateCheck)],
            "bản mặc định (TryAdd, khối Folio) đứng trước; bản thật của MOD-09 đăng ký SAU nên được dùng");
        gates.Should().OnlyContain(x => x.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void Gate0709_ResolveRaBanThat()
    {
        var resolved = Services.Last(x => x.ServiceType == typeof(IFolioInvoiceLockGate) && !x.IsKeyedService);
        resolved.ImplementationType.Should().Be(typeof(EInvoiceFolioLockGateCheck));
    }

    [Fact]
    public void Folio_NhanCongHoaDon_QuaThamSoTuyChon()
    {
        var parameter = typeof(FolioService).GetConstructors().Single().GetParameters().SingleOrDefault(p => p.ParameterType == typeof(IFolioInvoiceLockGate));
        parameter.Should().NotBeNull("Folio phải hỏi GATE-07 / GATE-09 phần hoá đơn (R-09-06-44, 45)");
        parameter!.HasDefaultValue.Should().BeTrue("tham số TUỲ CHỌN: nơi dựng Folio cũ (rig test) không đổi");
    }

    [Fact]
    public void DichVuTraCuu_KhongTiemDbContext()
        => typeof(EInvoiceLogService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).Should()
            .NotContain(["IPmsDbContext", "DbContext", "OperationalContext"], "A-84 mục 5: dịch vụ không tiêm DbContext");

    [Fact]
    public void MaVuong_DungTepChucNang()
    {
        EInvoiceFolioLockGateCheck.CodeTransactionInInvoice.Should().Be("GIAO_DICH_TRONG_HOA_DON");
        EInvoiceFolioLockGateCheck.CodeBillInInvoice.Should().Be("BILL_TRONG_HOA_DON");
        EInvoiceNightAuditCheck.CodeSourceMismatch.Should().Be("HOA_DON_LECH_NGUON");
        EInvoiceNightAuditCheck.CodeSignedNotIssued.Should().Be("HOA_DON_KY_CHUA_PHAT_HANH");
        EInvoiceNightAuditCheck.CodeDraftPending.Should().Be("HOA_DON_NHAP_TON");
    }
}
