using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>
/// Xuất / In của Báo cáo khách (LF-M15-02): nhật ký adm.Log ghi TRƯỚC khi dựng tệp (lỗi ⇒ không tệp), KHÔNG dữ liệu cá nhân / giá trị ô tìm trong nhật ký, KHÔNG Ghi chú ở tệp / bản in (OQ-M15-043),
/// dòng con sản phẩm + hàng Tổng trong tệp F-15-17, ba khối F-15-18 trong một trang tính, Report bắt buộc.
/// </summary>
public sealed class GuestReportOutputTests : IDisposable
{
    private readonly GuestReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static GuestReportOutputCommand Command(EGuestReportKind? kind) => new() { Report = kind, FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today };

    [Fact]
    public async Task Xuat_DichVu_GhiNhatKyTruoc_DongCon_HangTong_KhongGhiChu_NhatKyKhongCoGiaTriTim()
    {
        var req = _rig.Request();
        var command = Command(EGuestReportKind.ServiceUsage);
        command.Keyword = "BK-1";
        var r = await req.Service.Export(command);
        r.Status.Should().BeTrue(r.Message);
        req.Journal.Should().HaveCount(2);
        req.Journal[0].Should().StartWith("log:Xuất Danh sách dịch vụ sử dụng (M15-F17-EXPORT)").And.Contain("Tìm kiếm: có nhập").And.NotContain("BK-1").And.NotContain("Nguyễn");
        req.Journal[1].Should().Be("export:GuestReport/ServiceUsage");
        var rows = req.Exported.Cast<GuestReportServiceUsageRowDTO>().ToList();
        rows.Select(x => x.ServiceName).Should().Equal("DV " + _rig.SvcRoom, "DV " + _rig.SvcMinibar, "  · Coca", "  · Nước suối", GuestReportRules.LabelTotal);
        rows.Should().OnlyContain(x => x.Note == null);
        rows.Where(x => x.ServiceName!.StartsWith("  · ")).Should().OnlyContain(x => x.Discount == null && x.NetAmount == null && x.ServiceCharge == null && x.Tax == null && x.Total == null, "dòng con sản phẩm để trống các ô tiền, không ghi số 0");
        rows[^1].Should().Match<GuestReportServiceUsageRowDTO>(x => x.Count == 2 && x.Total == 530_000m && x.Mismatch == 1m);
        _rig.Logs().Should().Be(1);
    }

    [Fact]
    public async Task Xuat_KhongGhiDuocNhatKy_KhongTaoTep()
    {
        var req = _rig.Request(failLog: true);
        var r = await req.Service.Export(Command(EGuestReportKind.StayLength));
        (r.Status, r.Message).Should().Be((false, GuestReportRules.MsgLogFailed));
        req.Export.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task Xuat_ThieuReport_ThamSoKhongHopLe_KhongNhatKy()
    {
        var req = _rig.Request();
        (await req.Service.Export(Command(null))).Message.Should().Be(GuestReportRules.MsgParamInvalid);
        req.Journal.Should().BeEmpty();
    }

    [Fact]
    public async Task Xuat_ThanhToan_BaKhoiMotTrangTinh_SoTienSoDoi()
    {
        var req = _rig.Request();
        (await req.Service.Export(Command(EGuestReportKind.GuestPayments))).Status.Should().BeTrue();
        var rows = req.Exported.Cast<GuestReportPaymentExportRowDTO>().ToList();
        rows.Select(x => x.Section).Distinct().Should().Equal("Theo hình thức thanh toán", "Tiền mặt theo ca", "Giao dịch");
        rows.Where(x => x.Section == "Giao dịch").Select(x => x.Amount).Should().Equal(1_000_000m, 300_000m, 400_000m, -100_000m);
        req.Journal[0].Should().Contain("M15-F18-EXPORT").And.Contain("4 dòng");
    }

    [Fact]
    public async Task Xuat_KhachTheoQuocTich_KhoiTongHopSauHangTong_NhatKyChiMa()
    {
        var req = _rig.Request();
        (await req.Service.Export(Command(EGuestReportKind.GuestsByNationality))).Status.Should().BeTrue();
        var rows = req.Exported.Cast<GuestReportGuestRowDTO>().ToList();
        rows.Select(x => x.Label).Should().ContainInOrder(GuestReportRules.LabelTotal, "Khách trong nước", "Khách nước ngoài", GuestReportRules.LabelAnonymized, "Tổng số khách", "Phòng-đơn lưu trú chưa gán khách");
        req.Journal[0].Should().Contain("M15-F14-EXPORT").And.NotContain("Mỹ").And.NotContain("Nguyễn");
    }

    [Fact]
    public async Task In_DichVu_KhongGhiChu_GhiNhatKyIn_BaoCaoTheoDon_ChuThichLuyKe()
    {
        var req = _rig.Request();
        var usage = await req.Service.Print(Command(EGuestReportKind.ServiceUsage));
        usage.Status.Should().BeTrue(usage.Message);
        usage.Data!.ServiceUsage!.Rows.Should().HaveCount(6).And.OnlyContain(x => x.Note == null);
        req.Journal.Should().ContainSingle(x => x.Contains("M15-F17-PRINT", StringComparison.Ordinal));
        var orders = await req.Service.Print(Command(EGuestReportKind.Orders));
        orders.Data!.Orders!.Rows.Should().HaveCount(2);
        orders.Data.Header.Notes.Should().Contain(x => x.Contains("luỹ kế", StringComparison.Ordinal));
        req.Export.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task VuotTranXuatIn_KhongTep_KhongNhatKy_DungCau_TheoDonKiemTruocKhiTinhTien()
    {
        var req = _rig.Request();
        req.Service.ExportRowLimit = 1;
        req.Service.PrintRowLimit = 1;
        var usage = await req.Service.Export(Command(EGuestReportKind.ServiceUsage));
        (usage.Status, usage.Message).Should().Be((false, "Kết quả vượt 1 dòng, hãy thu hẹp bộ lọc"));
        _rig.BillCalls.Clear();
        var orders = await req.Service.Export(Command(EGuestReportKind.Orders));
        orders.Message.Should().Be(GuestReportRules.MsgLimit(1));
        _rig.BillCalls.Should().BeEmpty("vượt trần ⇒ dừng NGAY sau khi thu mã đơn, không tính tiền (rowCap)");
        var print = await req.Service.Print(Command(EGuestReportKind.Orders));
        (print.Status, print.Message).Should().Be((false, GuestReportRules.MsgLimit(1)));
        (await req.Service.Print(Command(EGuestReportKind.GuestPayments))).Message.Should().Be(GuestReportRules.MsgLimit(1));
        (await req.Service.Export(Command(EGuestReportKind.StayLength))).Message.Should().Be(GuestReportRules.MsgLimit(1));
        (await req.Service.Print(Command(EGuestReportKind.StayLength))).Message.Should().Be(GuestReportRules.MsgLimit(1));   // báo cáo không có trần đọc riêng ⇒ trần In cuối
        req.Journal.Should().BeEmpty("vượt trần ⇒ không gọi AddLogAsync, không gọi xuất tệp");
        req.Log.Invocations.Should().BeEmpty();
        req.Export.Invocations.Should().BeEmpty();
        _rig.Logs().Should().Be(0);
    }

    [Fact]
    public async Task Xuat_KhachTheoQuocTich_CoChuThichTamTinh()
    {
        var req = _rig.Request();
        (await req.Service.Export(Command(EGuestReportKind.GuestsByNationality))).Status.Should().BeTrue();
        req.Exported.Cast<GuestReportGuestRowDTO>().Should().Contain(x => x.Label.Contains("Tạm tính", StringComparison.Ordinal));
    }

    [Fact]
    public void ThongDiepVuotTran_DauChamNghin_ViVn() => GuestReportRules.MsgLimit(GuestReportRules.ExportLimit).Should().Be("Kết quả vượt 50.000 dòng, hãy thu hẹp bộ lọc");
}
