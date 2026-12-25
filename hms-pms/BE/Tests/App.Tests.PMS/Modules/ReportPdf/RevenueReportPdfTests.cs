using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.RevenueReport;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PTCore.AspNetCore;
using PTCore.Domain.Core;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Sáu báo cáo doanh thu ra PDF: cùng số liệu với đường In, cùng cột với Xuất Excel; đường In từ chối thì KHÔNG dựng tệp.</summary>
public sealed class RevenueReportPdfTests : IDisposable
{
    private readonly RevenueReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static RevenueReportOutputCommand Command(ERevenueReportKind kind, int viewMode = 0)
        => kind == ERevenueReportKind.NightAudit
            ? new() { Report = kind, Date = RevenueReportRig.From.AddDays(2) }
            : new() { Report = kind, FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today, ViewMode = viewMode };

    [Theory]
    [InlineData(ERevenueReportKind.Occupancy, 0, "RevenueReport/Occupancy")]
    [InlineData(ERevenueReportKind.Occupancy, 1, "RevenueReport/OccupancyByType")]
    [InlineData(ERevenueReportKind.Adr, 0, "RevenueReport/Adr")]
    [InlineData(ERevenueReportKind.Revpar, 0, "RevenueReport/Revpar")]
    [InlineData(ERevenueReportKind.ServiceRevenue, 0, "RevenueReport/ServiceRevenue")]
    [InlineData(ERevenueReportKind.RevenueBySource, 0, "RevenueReport/RevenueBySource")]
    public async Task BaoCaoBang_CotTheoExportJson_DongTheoBanIn(ERevenueReportKind kind, int viewMode, string folder)
    {
        var command = Command(kind, viewMode);
        var print = await _rig.Request().Service.Print(command);
        print.Status.Should().BeTrue(print.Message);
        var expected = ReportPdfFields.Load(folder).Select(x => x.Title).ToList();

        var document = PmsReportDocuments.Revenue(print.Data, command, ReportPdfFields.Load);

        ReportPdfFields.AssertWellFormed(document);
        var table = document.Tables.Should().ContainSingle().Subject;
        table.Columns.Select(x => x.Title).Should().BeSubsetOf(expected, "PDF chỉ dùng nhãn cột của Excel");
        table.Rows.Should().NotBeEmpty();
        table.Rows[^1].Bold.Should().BeTrue("dòng cuối là hàng Tổng");
        table.Rows.Count(x => x.Bold).Should().Be(1);
        document.Title.Should().Be(print.Data.Header.ReportName.ToUpperInvariant());
        document.Header.Name.Should().Be("Công ty 1");
        document.Info.Should().Contain(x => x.Label == "Số liệu lúc").And.Contain(x => x.Label == "Người thực hiện");
    }

    [Fact]
    public async Task NightAudit_NhieuKhoi_KhongBangGiaoDich_GiayDoc()
    {
        var command = Command(ERevenueReportKind.NightAudit);
        var print = await _rig.Request().Service.Print(command);
        print.Status.Should().BeTrue(print.Message);

        var document = PmsReportDocuments.Revenue(print.Data, command, ReportPdfFields.Load);

        ReportPdfFields.AssertWellFormed(document);
        document.Tables.Count.Should().BeGreaterThanOrEqualTo(8);
        document.Tables.Select(x => x.Title).Should().Contain(["Đầu báo cáo", "Tóm tắt công suất", "Doanh thu theo loại dịch vụ", "Thanh toán", "Niêm phong"]);
        document.Tables.Should().NotContain(t => t.Columns.Any(c => c.Title == "Số chứng từ"), "R-15-08-31: bản in không có bảng giao dịch");
        document.Landscape.Should().BeFalse();
        document.FontSize.Should().Be(10);
    }

    [Fact]
    public async Task NightAudit_BangKiem_HienTenKiemVaChuCuaMuc_KhongHienMaKyThuat()
    {
        var command = Command(ERevenueReportKind.NightAudit);
        var print = await _rig.Request().Service.Print(command);

        var document = PmsReportDocuments.Revenue(print.Data, command, ReportPdfFields.Load);

        var table = document.Tables.Should().ContainSingle(t => t.Columns.Any(c => c.Title == "Nội dung kiểm")).Subject;
        table.Columns.Select(x => x.Title).Should().StartWith(["Nội dung kiểm", "Mức", "Số vướng", "Số vướng theo người"]).And.NotContain("Mã kiểm");
        var cells = table.Rows.SelectMany(r => r.Cells).ToList();
        cells.Should().Contain(["Hồ sơ khai báo lưu trú quá hạn", "Cảnh báo cao", "Ngày hệ thống so với ngày đồng hồ", "Cảnh báo"]);
        cells.Should().NotContain(x => x.StartsWith("NA-") || x == "R" || x == "W" || x == "H" || x.Contains("u3"), "bản in không hiện mã kiểm, chữ cái mức hay mã người dùng");
    }

    [Fact]
    public async Task PrintPdf_Duoc_TraTepTrongPhanHoi()
    {
        var printer = new Mock<IPmsReportPrinter>();
        ReportDocument? built = null;
        printer.Setup(x => x.Fields(It.IsAny<string>())).Returns<string>(ReportPdfFields.Load);
        printer.Setup(x => x.RenderAsync(It.IsAny<Func<ReportDocument>>(), "BaoCaoDoanhThu", It.IsAny<CancellationToken>()))
            .Callback<Func<ReportDocument>, string, CancellationToken>((build, _, _) => built = build())
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.pdf", Content = [37, 80] }));

        var result = await new RevenueReportController(_rig.Request().Service).PrintPdf(Command(ERevenueReportKind.Adr), printer.Object, default);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.FileName.Should().Be("x.pdf");
        built.Should().NotBeNull();
    }

    [Fact]
    public async Task PrintPdf_DuongInTuChoi_KhongDungTep()
    {
        var printer = new Mock<IPmsReportPrinter>(MockBehavior.Strict);

        var result = await new RevenueReportController(_rig.Request(failLog: true).Service).PrintPdf(Command(ERevenueReportKind.Adr), printer.Object, default);

        result.Status.Should().BeFalse("không ghi được nhật ký thì không có bản in");
        result.Message.Should().Be(RevenueReportRules.MsgLogFailed);
        result.Data.Should().BeNull();
        printer.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ViewPdf_Duoc_MoPhienVoiDungNoiDungCuaBanIn()
    {
        var printer = new Mock<IPmsReportPrinter>();
        ReportDocument? built = null;
        printer.Setup(x => x.Fields(It.IsAny<string>())).Returns<string>(ReportPdfFields.Load);
        printer.Setup(x => x.ViewAsync(It.IsAny<Func<ReportDocument>>(), "BaoCaoDoanhThu", false, It.IsAny<CancellationToken>()))
            .Callback<Func<ReportDocument>, string, bool, CancellationToken>((build, _, _, _) => built = build())
            .ReturnsAsync(APIResponseWith<ReportViewSession>.StatusOk(new ReportViewSession("ma-phien", DateTimeOffset.UnixEpoch)));

        // Người gọi không có phiên đăng nhập ⇒ không giữ quyền Export ⇒ phiên chỉ cho PDF.
        var controller = new RevenueReportController(_rig.Request().Service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        var result = await controller.ViewPdf(Command(ERevenueReportKind.Adr), printer.Object, Mock.Of<IAuthorizedUserResolver>(), default);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SessionId.Should().Be("ma-phien");
        built.Should().NotBeNull();
    }

    [Fact]
    public async Task ViewPdf_DuongInTuChoi_KhongMoPhien()
    {
        var printer = new Mock<IPmsReportPrinter>(MockBehavior.Strict);

        var result = await new RevenueReportController(_rig.Request(failLog: true).Service).ViewPdf(Command(ERevenueReportKind.Adr), printer.Object, Mock.Of<IAuthorizedUserResolver>(), default);

        result.Status.Should().BeFalse("không ghi được nhật ký thì không có bản xem");
        result.Message.Should().Be(RevenueReportRules.MsgLogFailed);
        result.Data.Should().BeNull();
        printer.VerifyNoOtherCalls();
    }
}
