using App.Modules.PMS.Application;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Cửa gọi Report Service của PMS: đúng mẫu chung, lỗi đổi thành câu cho người dùng (không lộ chi tiết dịch vụ).</summary>
public sealed class PmsReportPrinterTests
{
    private readonly Mock<IReportRenderer> _renderer = new(MockBehavior.Strict);
    private readonly Mock<IExcelExportService> _excel = new(MockBehavior.Strict);

    private readonly Mock<IReportViewer> _viewer = new(MockBehavior.Strict);
    private readonly Mock<ICurrentUserService> _user = new();

    // Cửa đầu trang: ở các ca không bàn về đầu trang thì trả NGUYÊN tài liệu; ca logo ở PmsReportLogoTests, ca đầu trang chung ở PmsReportSharedHeaderTests.
    private readonly Mock<IPmsReportHeader> _header = new();

    // Đường KHÔNG vị trí không được đụng tới dịch vụ in của lõi (Strict: gọi là đỏ); ca theo vị trí ở PmsReportPrintSlotsTests.
    private readonly Mock<IReportPrintService> _print = new(MockBehavior.Strict);

    private PmsReportPrinter Printer()
    {
        _header.Setup(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>())).ReturnsAsync((ReportDocument d, CancellationToken _) => d);
        return new(_renderer.Object, _viewer.Object, _user.Object, _excel.Object, _header.Object, _print.Object, NullLogger<PmsReportPrinter>.Instance);
    }

    private static ReportDocument Document() => new(new ReportDocumentHeader("Khách sạn", string.Empty), "BÁO CÁO");

    private void Renders() => _renderer.Setup(x => x.RenderAsync("chung-tu", It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
        .ReturnsAsync(new ReportFile([37, 80, 68, 70], "application/pdf", "pdf"));

    [Fact]
    public async Task DungDuoc_TraTepPdf_TenCoNgayGio()
    {
        Renders();

        var result = await Printer().RenderAsync(Document, "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        result.Data!.FileName.Should().MatchRegex(@"^BaoCaoKhach_\d{14}\.pdf$");
        result.Data.Content.Should().Equal(37, 80, 68, 70);
    }

    [Theory]
    [InlineData("not_configured", "Chưa cấu hình dịch vụ báo cáo.")]
    [InlineData("unreachable", "Không kết nối được dịch vụ báo cáo.")]
    [InlineData("timeout", "Dựng báo cáo quá thời gian. Hãy thu hẹp điều kiện lọc.")]
    [InlineData("busy", "Dịch vụ báo cáo đang bận, thử lại sau.")]
    [InlineData("too_many_rows", "Báo cáo quá lớn. Hãy thu hẹp điều kiện lọc.")]
    [InlineData("data_too_large", "Báo cáo quá lớn. Hãy thu hẹp điều kiện lọc.")]
    [InlineData("chi_tiet_noi_bo", "Không dựng được tệp PDF.")]
    public async Task DichVuTuChoi_CauChoNguoiDung(string reason, string message)
    {
        _renderer.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ReportRenderException(reason, 500));

        var result = await Printer().RenderAsync(Document, "BaoCaoKhach");

        result.Status.Should().BeFalse();
        result.Message.Should().Be(message);
        result.Data.Should().BeNull();
    }

    [Fact]
    public async Task Xem_ChuPhienLaNguoiDangNhap()
    {
        _user.SetupGet(x => x.UserId).Returns(42);
        _viewer.Setup(x => x.CreateSessionAsync("chung-tu", It.IsAny<object>(), "42", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportViewSession("ma-phien", DateTimeOffset.UnixEpoch));

        var result = await Printer().ViewAsync(Document, "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        result.Data!.SessionId.Should().Be("ma-phien");
    }

    [Fact]
    public async Task Xem_CoQuyenXuat_PhienDuocTaiExcel()
    {
        _user.SetupGet(x => x.UserId).Returns(42);
        _viewer.Setup(x => x.CreateSessionAsync("chung-tu", It.IsAny<object>(), "42", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportViewSession("ma-phien", DateTimeOffset.UnixEpoch, OfficeDownload: true));

        var result = await Printer().ViewAsync(Document, "BaoCaoKhach", officeDownload: true);

        result.Data!.OfficeDownload.Should().BeTrue(result.Message);
    }

    [Theory]
    [InlineData("unreachable", "Không kết nối được dịch vụ báo cáo.")]
    [InlineData("busy", "Dịch vụ báo cáo đang bận, thử lại sau.")]
    [InlineData("http_404", "Không mở được bản xem.")]
    public async Task Xem_DichVuTuChoi_CauChoNguoiDung(string reason, string message)
    {
        _viewer.Setup(x => x.CreateSessionAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ReportRenderException(reason, 500));

        var result = await Printer().ViewAsync(Document, "BaoCaoKhach");

        result.Status.Should().BeFalse();
        result.Message.Should().Be(message);
        result.Data.Should().BeNull();
    }

    [Fact]
    public void Cot_TieuDeRongTrongCauHinh_GiuRong_KhongInTenThuocTinh()
    {
        _excel.Setup(x => x.GetExportConfig("OperationsReport/GuestLedger", "export")).Returns(new AutoExportConfig
        {
            Columns = [new ColumnSettingExportExcelSettings { PropertyName = "Label", Header = string.Empty }, new ColumnSettingExportExcelSettings { PropertyName = "Debit", Header = "Dư nợ", Format = "#,0" }],
        });

        Printer().Fields("OperationsReport/GuestLedger").Should().Equal(new ReportField(string.Empty, "Label"), new ReportField("Dư nợ", "Debit", "#,0"));
    }

    [Fact]
    public async Task ThieuDuLieu_HoacThieuCauHinhCot_KhongNemRaNgoai_KhongGoiDichVu()
    {
        _excel.Setup(x => x.GetExportConfig("GuestReport/Khong", "export")).Returns((AutoExportConfig)null!);
        var printer = Printer();

        var result = await printer.RenderAsync(() => { _ = printer.Fields("GuestReport/Khong"); return Document(); }, "BaoCaoKhach");

        result.Status.Should().BeFalse();
        result.Message.Should().Be("Không dựng được tệp PDF.");
        _renderer.VerifyNoOtherCalls();
    }
}
