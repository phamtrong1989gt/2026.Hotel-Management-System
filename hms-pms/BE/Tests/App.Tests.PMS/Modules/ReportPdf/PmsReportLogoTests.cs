using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// Logo của khách sạn ĐANG CHỌN trên đầu trang báo cáo (F-02-01 R-02-01-9, decisions #29): MỘT chỗ chung — <see cref="PmsReportLogo"/> + cửa in <see cref="PmsReportPrinter"/> (PDF lẫn bản xem).
/// Không logo / sai định dạng / lỗi đọc ⇒ đầu trang NHƯ CŨ, KHÔNG ném lỗi; chỉ đọc logo của khách sạn đang chọn (không rò sang khách sạn khác).
/// </summary>
public sealed class PmsReportLogoTests
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01, 0x02, 0x03];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    private readonly Mock<IHotelRepository> _hotels = new();
    private readonly Mock<IReportRenderer> _renderer = new();
    private readonly Mock<IReportViewer> _viewer = new();
    private readonly Mock<IExcelExportService> _excel = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<IReportPrintService> _print = new(MockBehavior.Strict);   // đường KHÔNG vị trí không được đụng tới

    private static Mock<IHotelContext> Context(int? hotelId)
    {
        var context = new Mock<IHotelContext>();
        context.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(hotelId));
        return context;
    }

    private void Stored(int hotelId, string? image)
        => _hotels.Setup(x => x.GetLogoImageAsync(hotelId, It.IsAny<CancellationToken>())).ReturnsAsync(image);

    private PmsReportLogo Logo(int? currentHotel) => new(Context(currentHotel).Object, _hotels.Object, NullLogger<PmsReportLogo>.Instance);

    private PmsReportPrinter Printer(int? currentHotel)
        => new(_renderer.Object, _viewer.Object, _user.Object, _excel.Object, Header(currentHotel), _print.Object, NullLogger<PmsReportPrinter>.Instance);

    /// <summary>Cửa đầu trang THẬT: kho khách sạn giả không trả khách sạn nào (FirstOrDefault ⇒ null) nên đi đường «chưa xác định khách sạn» — giữ đầu trang bộ dựng và chỉ gắn logo như trước nay.</summary>
    private PmsReportHeaderProvider Header(int? currentHotel) => new(Context(currentHotel).Object, _hotels.Object, Logo(currentHotel));

    private static ReportDocument Document(byte[]? logo = null) => new(new ReportDocumentHeader("Khách sạn Sen", "1 Lê Lợi", Logo: logo), "BÁO CÁO");

    private ReportDocument? _rendered;
    private ReportDocument? _viewed;

    private void CaptureService()
    {
        _renderer.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .Callback<string, object, ReportFormat, CancellationToken>((_, data, _, _) => _rendered = (ReportDocument)data)
            .ReturnsAsync(new ReportFile([37, 80, 68, 70], "application/pdf", "pdf"));
        _viewer.Setup(x => x.CreateSessionAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, string, bool, CancellationToken>((_, data, _, _, _) => _viewed = (ReportDocument)data)
            .ReturnsAsync(new ReportViewSession("ma-phien", DateTimeOffset.UnixEpoch));
    }

    // ---------------------------------------------------------------- Cửa gắn logo

    [Fact]
    public async Task Attach_GanLogoCuaKhachSanDangChon_GiuNguyenPhanConLai()
    {
        Stored(2, "data:image/png;base64," + Convert.ToBase64String(PngBytes));

        var result = await Logo(2).AttachAsync(Document());

        result.Header.Logo.Should().Equal(PngBytes);
        result.Header.Name.Should().Be("Khách sạn Sen");
        result.Header.Address.Should().Be("1 Lê Lợi");
        result.Title.Should().Be("BÁO CÁO");
    }

    [Fact]
    public async Task Attach_Jpeg_CungDuocGan()
    {
        Stored(2, "data:image/jpeg;base64," + Convert.ToBase64String(JpegBytes));

        (await Logo(2).AttachAsync(Document())).Header.Logo.Should().Equal(JpegBytes);
    }

    [Fact]
    public async Task Attach_ChiDocKhachSanDangChon_KhongDocKhachSanKhac()
    {
        Stored(1, "data:image/png;base64," + Convert.ToBase64String(PngBytes));
        Stored(2, "data:image/jpeg;base64," + Convert.ToBase64String(JpegBytes));

        var result = await Logo(2).AttachAsync(Document());

        result.Header.Logo.Should().Equal(JpegBytes);
        _hotels.Verify(x => x.GetLogoImageAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        _hotels.Verify(x => x.GetLogoImageAsync(1, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Attach_KhachSanKhongCoLogo_DauTrangNhuCu()
    {
        Stored(2, null);
        var document = Document();

        (await Logo(2).AttachAsync(document)).Should().BeSameAs(document);
    }

    [Theory]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAAAAACw=")]
    [InlineData("data:image/png;base64,!!!!")]
    [InlineData("duong-dan/logo-cu.png")]
    public async Task Attach_LogoSaiDinhDang_DauTrangNhuCu_KhongNemLoi(string stored)
    {
        Stored(2, stored);
        var document = Document();

        var result = await Logo(2).AttachAsync(document);

        result.Should().BeSameAs(document);
        result.Header.Logo.Should().BeNull();
    }

    [Fact]
    public async Task Attach_LoiDocCsdl_DauTrangNhuCu_KhongNemLoi()
    {
        _hotels.Setup(x => x.GetLogoImageAsync(2, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("mất kết nối"));
        var document = Document();

        var result = await Logo(2).AttachAsync(document);

        result.Should().BeSameAs(document);
    }

    [Fact]
    public async Task Attach_HuyYeuCau_NemLaiChoNguoiGoi_KhongNuotThanhKhongLogo()
    {
        _hotels.Setup(x => x.GetLogoImageAsync(2, It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());

        var act = () => Logo(2).AttachAsync(Document());

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Attach_ChuaXacDinhKhachSan_KhongDocLogo(int? hotelId)
    {
        Stored(1, "data:image/png;base64," + Convert.ToBase64String(PngBytes));
        var document = Document();

        (await Logo(hotelId).AttachAsync(document)).Should().BeSameAs(document);
        _hotels.Verify(x => x.GetLogoImageAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Attach_LoiXacDinhKhachSan_DauTrangNhuCu_KhongNemLoi()
    {
        var context = new Mock<IHotelContext>();
        context.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Throws(new InvalidOperationException("không có ngữ cảnh"));
        var document = Document();

        var result = await new PmsReportLogo(context.Object, _hotels.Object, NullLogger<PmsReportLogo>.Instance).AttachAsync(document);

        result.Should().BeSameAs(document);
    }

    [Fact]
    public async Task Attach_DauTrangDaCoLogo_GiuLogoCuaNguoiGoi_KhongDocKho()
    {
        Stored(2, "data:image/png;base64," + Convert.ToBase64String(PngBytes));
        var document = Document([9, 9, 9]);

        var result = await Logo(2).AttachAsync(document);

        result.Header.Logo.Should().Equal(9, 9, 9);
        _hotels.Verify(x => x.GetLogoImageAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Read_TrongHoacSai_LaNull_HopLe_LaByte()
    {
        Stored(1, null);
        Stored(2, "data:image/png;base64," + Convert.ToBase64String(PngBytes));
        Stored(3, "data:image/webp;base64,UklGRiQAAABXRUJQ");

        (await Logo(1).ReadAsync(1)).Should().BeNull();
        (await Logo(1).ReadAsync(2)).Should().Equal(PngBytes);
        (await Logo(1).ReadAsync(3)).Should().BeNull();
    }

    // ---------------------------------------------------------------- Cửa in: bản PDF lẫn bản xem đều gắn logo

    [Fact]
    public async Task InPdf_GanLogoVaoTaiLieuGuiDichVu()
    {
        CaptureService();
        Stored(2, "data:image/png;base64," + Convert.ToBase64String(PngBytes));

        var result = await Printer(2).RenderAsync(() => Document(), "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        _rendered!.Header.Logo.Should().Equal(PngBytes);
        _rendered.Header.Name.Should().Be("Khách sạn Sen");
    }

    [Fact]
    public async Task Xem_GanLogoVaoTaiLieuGuiDichVu()
    {
        CaptureService();
        _user.SetupGet(x => x.UserId).Returns(42);
        Stored(2, "data:image/jpeg;base64," + Convert.ToBase64String(JpegBytes));

        var result = await Printer(2).ViewAsync(() => Document(), "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        _viewed!.Header.Logo.Should().Equal(JpegBytes);
    }

    [Fact]
    public async Task InPdf_LogoHong_VanInDuoc_DauTrangNhuCu()
    {
        CaptureService();
        Stored(2, "data:image/gif;base64,R0lGODlhAQABAAAAACw=");

        var result = await Printer(2).RenderAsync(() => Document(), "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        _rendered!.Header.Logo.Should().BeNull();
        _rendered.Header.Name.Should().Be("Khách sạn Sen");
    }

    [Fact]
    public async Task Xem_LoiDocLogo_VanMoDuoc_DauTrangNhuCu()
    {
        CaptureService();
        _user.SetupGet(x => x.UserId).Returns(42);
        _hotels.Setup(x => x.GetLogoImageAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("lỗi đọc"));

        var result = await Printer(2).ViewAsync(() => Document(), "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        _viewed!.Header.Logo.Should().BeNull();
    }

    [Fact]
    public async Task InPdf_KhongRoSangKhachSanKhac()
    {
        CaptureService();
        Stored(1, "data:image/png;base64," + Convert.ToBase64String(PngBytes));

        var result = await Printer(2).RenderAsync(() => Document(), "BaoCaoKhach");

        result.Status.Should().BeTrue(result.Message);
        _rendered!.Header.Logo.Should().BeNull("khách sạn đang chọn (2) không có logo — không lấy logo của khách sạn 1");
    }

    // ---------------------------------------------------------------- Cửa in dùng ĐÚNG tài liệu do cửa đầu trang trả (cửa đầu trang giả)

    [Fact]
    public async Task Printer_DungTaiLieuCuaCuaDauTrang_KhongBoQua()
    {
        var header = new Mock<IPmsReportHeader>();
        var attached = Document([1, 2, 3]);
        header.Setup(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>())).ReturnsAsync(attached);
        CaptureService();
        _user.SetupGet(x => x.UserId).Returns(42);
        var printer = new PmsReportPrinter(_renderer.Object, _viewer.Object, _user.Object, _excel.Object, header.Object, _print.Object, NullLogger<PmsReportPrinter>.Instance);

        await printer.RenderAsync(() => Document(), "BaoCaoKhach");
        await printer.ViewAsync(() => Document(), "BaoCaoKhach");

        _rendered.Should().BeSameAs(attached);
        _viewed.Should().BeSameAs(attached);
    }
}
