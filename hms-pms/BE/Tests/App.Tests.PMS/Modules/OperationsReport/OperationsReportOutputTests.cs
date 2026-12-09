using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Xuất / In (LF-M15-02; R-15-05-44…47, R-15-12-34…37): nhật ký lõi ghi TRƯỚC tệp, không ghi được ⇒ không tệp; vượt trần In ⇒ không bản in, không nhật ký; nhật ký KHÔNG chép nội dung ô Tìm kiếm;
/// Kiểm soát nội bộ không có In; Xuất Khách đến và đi theo chế độ đang chọn.
/// </summary>
public sealed class OperationsReportOutputTests : IDisposable
{
    private readonly OperationsReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xuat_GhiNhatKyTruoc_RoiDungTep_KhongChepTuKhoa()
    {
        var request = _rig.Request();
        var before = _rig.Logs();
        var result = await request.Service.Export(new OperationsReportOutputCommand { Report = EOperationsReportKind.GuestLedger, Keyword = "Bình" });

        result.Status.Should().BeTrue(result.Message);
        request.Journal.Should().Equal("log", "export");
        _rig.Logs().Should().Be(before + 1, "MỘT dòng adm.Log mỗi lần Xuất (R-15-05-46)");
        request.Log.Verify(x => x.AddLogAsync("OperationsReport", 0,
            It.Is<string>(a => a.Contains("M15-F05-EXPORT", StringComparison.Ordinal) && a.Contains("Tìm kiếm: có nhập", StringComparison.Ordinal) && !a.Contains("Bình", StringComparison.Ordinal) && a.EndsWith("3 dòng", StringComparison.Ordinal)),
            It.IsAny<PTCore.Application.LogType>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public async Task Xuat_KhongGhiDuocNhatKy_KhongTaoTep()
    {
        var request = _rig.Request(failLog: true);
        var result = await request.Service.Export(new OperationsReportOutputCommand { Report = EOperationsReportKind.Stock, FromDate = new DateTime(2026, 11, 1), ToDate = OperationsReportRig.Today });

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Không ghi được nhật ký thao tác, vui lòng thử lại.");
        request.Journal.Should().Equal("log");
    }

    [Fact]
    public async Task In_VuotTran2000Dong_KhongBanIn_KhongNhatKy()
    {
        _rig.Clone("Product", _rig.ProductBia, 2_000, ("Code", "'P' || printf('%05d', i)"), ("Name", "'SP ' || i"), ("UseWarehouse", "1"));
        var request = _rig.Request();
        var before = _rig.Logs();
        var result = await request.Service.Print(new OperationsReportOutputCommand { Report = EOperationsReportKind.Stock, FromDate = new DateTime(2026, 11, 1), ToDate = OperationsReportRig.Today });

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Kết quả vượt 2.000 dòng, hãy thu hẹp bộ lọc");
        request.Journal.Should().BeEmpty();
        _rig.Logs().Should().Be(before);
    }

    [Fact]
    public async Task In_TraDauBaoCao_VaMoiDong_KiemSoatNoiBoKhongCoIn()
    {
        var request = _rig.Request();
        var print = await request.Service.Print(new OperationsReportOutputCommand { Report = EOperationsReportKind.DailyFlash, Date = OperationsReportRig.Yesterday });
        print.Status.Should().BeTrue(print.Message);
        print.Data.Header.HotelName.Should().Be("Khách sạn 1");
        print.Data.Header.CompanyReportTitle1.Should().Be("Công ty 1");
        print.Data.DailyFlash!.TotalRevenue.Should().Be(1_440_000m);
        request.Journal.Should().Equal("log");

        var control = await request.Service.Print(new OperationsReportOutputCommand { Report = EOperationsReportKind.InternalControl, FromDate = new DateTime(2026, 10, 1), ToDate = new DateTime(2026, 10, 31) });
        control.Message.Should().Be("Tham số không hợp lệ", "F-15-12 chỉ có Xuất (R-15-12-34)");
    }

    [Fact]
    public async Task Xuat_KhachDenVaDi_TheoCheDo_VaKiemSoatNoiBo()
    {
        var request = _rig.Request();
        (await request.Service.Export(new OperationsReportOutputCommand { Report = EOperationsReportKind.ArrivalDeparture, GroupByReservation = true })).Status.Should().BeTrue();
        request.Export.Verify(x => x.ExportRowsAsync(It.Is<IReadOnlyList<App.Modules.PMS.Application.DTO.OperationsReportArrivalGroupRowDTO>>(r => r.Count == 3), "OperationsReport/ArrivalDepartureGroup", "export", It.IsAny<CancellationToken>()), Times.Once);

        (await request.Service.Export(new OperationsReportOutputCommand { Report = EOperationsReportKind.InternalControl, FromDate = new DateTime(2026, 10, 1), ToDate = new DateTime(2026, 10, 31) })).Status.Should().BeTrue();
        request.Export.Verify(x => x.ExportRowsAsync(It.Is<IReadOnlyList<App.Modules.PMS.Application.DTO.OperationsReportInternalControlRowDTO>>(r => r.Count == 3 && r[2].Label == "Tổng"), "OperationsReport/InternalControl", "export", It.IsAny<CancellationToken>()), Times.Once);
        request.Journal.Should().Equal("log", "export", "log", "export");
    }
}
