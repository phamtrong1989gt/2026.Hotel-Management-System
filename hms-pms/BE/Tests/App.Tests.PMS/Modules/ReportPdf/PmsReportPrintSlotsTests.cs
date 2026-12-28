using App.Api.PMS.Composition;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// Vị trí in «Phiếu thanh toán Folio» cho màn «Thiết kế mẫu» của lõi (D-CORE-205 đợt 4 · 4.2): khai báo hợp lệ, dữ liệu mẫu cùng hình với phiếu thật, và cửa in theo vị trí
/// gắn logo TRƯỚC khi đưa cho dịch vụ in của lõi (bản riêng / mẫu gốc là việc của lõi, đã có test riêng). Đường in KHÔNG vị trí (các báo cáo khác) không được đụng tới dịch vụ này.
/// </summary>
public sealed class PmsReportPrintSlotsTests
{
    private readonly Mock<IReportPrintService> _print = new(MockBehavior.Strict);
    private readonly Mock<IReportRenderer> _renderer = new(MockBehavior.Strict);
    private readonly Mock<IReportViewer> _viewer = new(MockBehavior.Strict);
    private readonly Mock<IPmsReportHeader> _header = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<IExcelExportService> _excel = new();
    private ReportDocument _attached = new(new ReportDocumentHeader("Khách sạn Sen", "1 Lê Lợi"), "PHIẾU");

    private PmsReportPrinter Printer()
    {
        _header.Setup(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _attached);
        _user.SetupGet(x => x.UserId).Returns(42);
        return new PmsReportPrinter(_renderer.Object, _viewer.Object, _user.Object, _excel.Object, _header.Object, _print.Object, NullLogger<PmsReportPrinter>.Instance);
    }

    private static ReportDocument Build() => new(new ReportDocumentHeader("Khách sạn Sen"), "PHIẾU");

    private static IReadOnlyList<ServiceDescriptor> Declared(Type type) => [.. Services().Where(x => x.ServiceType == type)];

    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddPmsReportPrintSlots();
        return services;
    }

    // ---------------------------------------------------------------- Khai báo

    [Fact]
    public void Khai_bao_hop_le_vi_tri_phieu_thanh_toan_co_mau_mac_dinh_la_mau_cho_phep_thiet_ke()
    {
        var catalog = new ReportPrintCatalog(
            [.. Declared(typeof(ReportTemplateDefinition)).Select(x => (ReportTemplateDefinition)x.ImplementationInstance!)],
            [.. Declared(typeof(ReportPrintSlotDefinition)).Select(x => (ReportPrintSlotDefinition)x.ImplementationInstance!)]);

        var slot = catalog.FindSlot(PmsReportPrintSlots.ReceiptSlot);
        slot.Should().NotBeNull("nút in phiếu thanh toán ở hộp Folio phải có vị trí in");
        slot!.TemplateCodes.Should().Equal([PmsReportPrintSlots.ReceiptTemplate], "chỉ một mẫu ⇒ cũng là mẫu mặc định");
        var template = catalog.FindTemplate(PmsReportPrintSlots.ReceiptTemplate);
        template.Should().NotBeNull();
        template!.Editable.Should().BeTrue();
        template.Engine.Should().Be(ReportDocument.TemplateCode, "bản in là mẫu chung chứng từ nên bản riêng cũng dựng trên bộ dữ liệu chứng từ");
        catalog.ShapeHash(template).Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Du_lieu_mau_cung_hinh_voi_phieu_that_nhan_thong_tin_cot_bang_va_dong_cong()
    {
        var document = PmsReportDocuments.Receipt(PmsReportPrintSlots.SampleReceipt());

        ReportPdfFields.AssertWellFormed(document);
        document.Info.Select(x => x.Label).Should().Equal(["Khách hàng", "Mã đặt phòng", "Phòng", "In lúc", "Nhận phòng", "Trả phòng"]);
        document.Tables.Select(x => x.Title).Should().Equal(["Dịch vụ đã sử dụng", "Thanh toán"]);
        document.Tables[0].Columns.Select(x => x.Title).Should().Equal(["Ngày", "Dịch vụ", "SL", "Đơn giá", "Chiết khấu", "Thành tiền"]);
        document.Tables[1].Columns.Select(x => x.Title).Should().Equal(["Ngày", "Hình thức thanh toán", "Số tiền"]);
        document.Totals.Select(x => x.Label).Should().Equal(["Tiền dịch vụ", "Phải thanh toán", "Khách đã trả", "Còn phải trả"]);
        document.Notes.Should().ContainSingle();
        document.Signatures.Should().Equal(["Khách hàng", "Thu ngân"]);
        PmsReportPrintSlots.FitsOwnLayout(PmsReportPrintSlots.ReceiptSlot, document).Should().BeTrue("phiếu thường khớp chính mẫu của nó");
    }

    [Fact]
    public void Host_dang_ky_mau_va_vi_tri_in_cua_PMS()
    {
        var services = new ServiceCollection();
        services.AddAppModules(isDevelopment: false);

        services.Where(x => x.ServiceType == typeof(ReportPrintSlotDefinition) && x.ImplementationInstance is ReportPrintSlotDefinition { Code: PmsReportPrintSlots.ReceiptSlot })
            .Should().ContainSingle("module PMS khai vị trí in đúng một lần");
        services.Where(x => x.ServiceType == typeof(ReportTemplateDefinition) && x.ImplementationInstance is ReportTemplateDefinition { Code: PmsReportPrintSlots.ReceiptTemplate })
            .Should().ContainSingle("module PMS khai mẫu đúng một lần");
        services.Where(x => x.ServiceType == typeof(ReportPrintSlotDefinition) && x.ImplementationInstance is ReportPrintSlotDefinition { Code: PmsReportPrintSlots.AdrSlot })
            .Should().ContainSingle("vị trí in của báo cáo ADR khai đúng một lần");
        services.Where(x => x.ServiceType == typeof(ReportTemplateDefinition) && x.ImplementationInstance is ReportTemplateDefinition { Code: PmsReportPrintSlots.AdrTemplate })
            .Should().ContainSingle("mẫu của báo cáo ADR khai đúng một lần");
    }

    // ---------------------------------------------------------------- Báo cáo ADR ở trung tâm báo cáo (thí điểm sửa mẫu, A-220)

    [Fact]
    public void Khai_bao_hop_le_vi_tri_bao_cao_ADR_co_mau_cho_phep_thiet_ke_dung_bo_du_lieu_chung_tu()
    {
        var catalog = new ReportPrintCatalog(
            [.. Declared(typeof(ReportTemplateDefinition)).Select(x => (ReportTemplateDefinition)x.ImplementationInstance!)],
            [.. Declared(typeof(ReportPrintSlotDefinition)).Select(x => (ReportPrintSlotDefinition)x.ImplementationInstance!)]);

        catalog.FindSlot(PmsReportPrintSlots.AdrSlot)!.TemplateCodes.Should().Equal([PmsReportPrintSlots.AdrTemplate], "một mẫu duy nhất ⇒ cũng là mẫu mặc định");
        var template = catalog.FindTemplate(PmsReportPrintSlots.AdrTemplate);
        template.Should().NotBeNull();
        template!.Editable.Should().BeTrue();
        template.Engine.Should().Be(ReportDocument.TemplateCode);
        catalog.ShapeHash(template).Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData("RevenueReport/Adr")]
    [InlineData("OperationsReport/DailyFlash")]
    [InlineData("GuestReport/GuestsByClass")]
    public void Cot_cua_du_lieu_mau_doc_cung_tep_export_json_voi_ban_PDF_va_Excel(string folder)
    {
        PmsReportSampleData.Fields(folder).Select(x => (x.Title, x.Property, x.Format)).Should().Equal(ReportPdfFields.Load(folder).Select(x => (x.Title, x.Property, x.Format)),
            "mẫu thiết kế dựng cột từ cùng tệp với báo cáo thật; đọc khác cách (bỏ Format, đổi tiêu đề rỗng…) thì bố cục lệch báo cáo thật");
    }

    [Fact]
    public void Du_lieu_mau_ADR_cung_hinh_voi_bao_cao_that_mot_bang_du_cot_dong_tong_in_dam()
    {
        var document = PmsReportPrintSlots.SampleAdr();

        ReportPdfFields.AssertWellFormed(document);
        document.Title.Should().Be("GIÁ PHÒNG BÌNH QUÂN (ADR)");
        document.Info.Select(x => x.Label).Should().Equal(["Điều kiện lọc", "Số liệu lúc", "Người thực hiện"]);
        var table = document.Tables.Should().ContainSingle().Subject;
        table.Columns.Select(x => x.Title).Should().Equal(ReportPdfFields.Load("RevenueReport/Adr").Select(x => x.Title));
        table.Rows.Should().HaveCount(4, "ba dòng ngày và dòng Tổng");
        table.Rows[^1].Bold.Should().BeTrue();
        table.Rows[^1].Cells[0].Should().Be("Tổng");
        table.Rows[2].Cells[^1].Should().Be("Tạm tính", "mẫu có một ngày tạm tính để cột «Số liệu» có mặt trong bố cục");
        document.Notes.Should().HaveCount(4, "mẫu có đủ bốn ghi chú có thể có: bố cục riêng chỉ chừa đúng số dòng ghi chú của mẫu, thiếu thì cảnh báo thật mất lặng lẽ");
        document.Notes[0].Should().Contain("Tạm tính");
    }

    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 11)]
    public void Bao_cao_ADR_that_chi_co_the_ngan_hon_mau_o_cot_cuoi_khong_lech_cot_nao(bool provisional, int columns)
    {
        // Bố cục riêng gắn tiêu đề với VỊ TRÍ cột (C1…Cn): bộ dựng bảng bỏ cột trống ở mọi dòng, nên cột giữa bị bỏ là số liệu trôi sang tiêu đề khác mà không báo lỗi.
        // Cột cuối («Số liệu») bỏ được mà các cột trước không lùi ⇒ VẪN khớp mẫu; cột giữa bỏ thì cổng PmsReportLayoutFit chặn (bài kiểm bên dưới).
        var row = new RevenueReportAdrRowDTO { Label = "01/01/2026", RoomDay = 1_000_000m, RoomRevenue = 1_000_000m, SoldNights = 1, Adr = 1_000_000m, Provisional = provisional };
        var header = new RevenueReportHeaderDTO { HotelName = "Khách sạn Sen", ReportName = "Giá phòng bình quân (ADR)", FilterText = "Từ 01/01/2026 đến 01/01/2026", UserId = 1 };
        var print = new RevenueReportPrintDTO { Header = header, Adr = new RevenueReportPageDTO<RevenueReportAdrRowDTO> { Header = header, Rows = [row], Total = new RevenueReportAdrRowDTO { Label = "Tổng", RoomRevenue = 1_000_000m, SoldNights = 1 } } };

        var real = PmsReportDocuments.Revenue(print, new RevenueReportOutputCommand { Report = ERevenueReportKind.Adr }, ReportPdfFields.Load);

        var realTitles = real.Tables.Single().Columns.Select(x => x.Title).ToList();
        realTitles.Should().HaveCount(columns);
        PmsReportPrintSlots.SampleAdr().Tables.Single().Columns.Select(x => x.Title).Take(realTitles.Count).Should().Equal(realTitles, "tiêu đề của báo cáo thật phải là đầu danh sách tiêu đề của mẫu");
        PmsReportLayoutFit.Mismatch(PmsReportPrintSlots.SampleAdr(), real).Should().BeNull("báo cáo thật chỉ ngắn hơn mẫu ở cột cuối thì xem được bằng bản riêng");
    }

    [Fact]
    public void Bao_cao_ADR_ky_khong_ban_phong_nao_mat_cot_ADR_o_giua_nhung_van_khop_mau_vi_cot_sau_giu_vi_tri_goc()
    {
        // Kỳ không bán phòng nào: Adr = null ở MỌI dòng kể cả Tổng ⇒ bộ dựng bảng bỏ cột «ADR» (cột thứ 8 trên 11) khỏi bảng thật.
        // Trước khi có vị trí gốc (Slot) các cột sau lùi một ô và «Doanh thu thuê giờ» hiện dưới tiêu đề «ADR»; nay cột giữ lại mang Slot nên xem được bằng bản riêng, cột «ADR» chỉ là ô trắng.
        var row = new RevenueReportAdrRowDTO { Label = "01/01/2026", RoomDay = 1m, HourRevenue = 5m, SoldNights = 0, Adr = null };
        var header = new RevenueReportHeaderDTO { HotelName = "Khách sạn Sen", ReportName = "Giá phòng bình quân (ADR)", FilterText = "Từ 01/01/2026 đến 01/01/2026", UserId = 1 };
        var print = new RevenueReportPrintDTO { Header = header, Adr = new RevenueReportPageDTO<RevenueReportAdrRowDTO> { Header = header, Rows = [row], Total = new RevenueReportAdrRowDTO { Label = "Tổng", HourRevenue = 5m, SoldNights = 0, Adr = null } } };

        var real = PmsReportDocuments.Revenue(print, new RevenueReportOutputCommand { Report = ERevenueReportKind.Adr }, ReportPdfFields.Load);

        var sample = PmsReportPrintSlots.SampleAdr().Tables.Single().Columns;
        var columns = real.Tables.Single().Columns;
        columns.Select(x => x.Title).Should().NotContain("ADR", "cột «ADR» trống ở mọi dòng nên bị bỏ khỏi bảng thật");
        columns.Select(x => (x.Slot, x.Title)).Should().OnlyContain(x => x.Slot != null && sample[x.Slot.Value].Title == x.Title, "mỗi cột thật còn lại phải mang đúng vị trí gốc của nó trong mẫu");
        columns.Single(x => x.Title == "Doanh thu thuê giờ").Slot.Should().Be(8, "cột thứ 9 của mẫu, dù «ADR» đứng trước nó đã bị bỏ");
        PmsReportLayoutFit.Mismatch(PmsReportPrintSlots.SampleAdr(), real).Should().BeNull();
    }

    [Fact]
    public void Bao_cao_ADR_khong_loc_van_giu_dong_Dieu_kien_loc_nen_khop_mau()
    {
        // Nhãn thông tin là chữ cố định của bố cục, giá trị theo thứ tự: bỏ dòng đầu thì «Số liệu lúc» nằm dưới nhãn «Điều kiện lọc». Nay dòng này luôn có («Tất cả» khi không lọc).
        var row = new RevenueReportAdrRowDTO { Label = "01/01/2026", RoomDay = 1m, RoomRevenue = 1m, SoldNights = 1, Adr = 1m };
        var header = new RevenueReportHeaderDTO { HotelName = "Khách sạn Sen", ReportName = "Giá phòng bình quân (ADR)", FilterText = string.Empty, UserId = 1 };
        var print = new RevenueReportPrintDTO { Header = header, Adr = new RevenueReportPageDTO<RevenueReportAdrRowDTO> { Header = header, Rows = [row], Total = new RevenueReportAdrRowDTO { Label = "Tổng", RoomRevenue = 1m, SoldNights = 1 } } };

        var real = PmsReportDocuments.Revenue(print, new RevenueReportOutputCommand { Report = ERevenueReportKind.Adr }, ReportPdfFields.Load);

        real.Info.Select(x => x.Label).Should().Equal("Điều kiện lọc", "Số liệu lúc", "Người thực hiện");
        real.Info[0].Value.Should().Be("Tất cả");
        PmsReportLayoutFit.Mismatch(PmsReportPrintSlots.SampleAdr(), real).Should().BeNull();
    }

    [Fact]
    public void Du_lieu_mau_ADR_khop_chinh_no()
    {
        PmsReportLayoutFit.Mismatch(PmsReportPrintSlots.SampleAdr(), PmsReportPrintSlots.SampleAdr()).Should().BeNull();
    }

    // ---------------------------------------------------------------- Cửa in theo vị trí

    [Fact]
    public async Task In_theo_vi_tri_ap_dau_trang_truoc_roi_giao_cho_dich_vu_in_cua_loi_khong_chon_mau()
    {
        // Phiếu khớp mẫu ⇒ dùng bản riêng của khách sạn (v3), không in lại.
        _attached = PmsReportDocuments.Receipt(PmsReportPrintSlots.SampleReceipt());
        var file = new ReportFile([37, 80, 68, 70], "application/pdf", "pdf");
        _print.Setup(x => x.RenderAsync(PmsReportPrintSlots.ReceiptSlot, null, It.Is<object>(data => ReferenceEquals(data, _attached)), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportPrintOutcome<ReportFile>(file, PmsReportPrintSlots.ReceiptTemplate, 3, null));

        var result = await Printer().RenderAsync(PmsReportPrintSlots.ReceiptSlot, Build, "PhieuThanhToan");

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Content.Should().Equal(file.Content);
        result.Data.FileName.Should().StartWith("PhieuThanhToan_").And.EndWith(".pdf");
        _print.VerifyAll();
        _renderer.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(null, false)]
    public async Task Phieu_khac_hinh_mau_ma_khach_san_dung_ban_rieng_thi_in_lai_bang_mau_goc(int? layoutVersion, bool reprint)
    {
        // Phiếu có dòng «Giảm giá»: bố cục riêng ghi cứng nhãn theo mẫu nên số «Giảm giá» sẽ nằm dưới nhãn «Phải thanh toán».
        var body = PmsReportPrintSlots.SampleReceipt();
        body.Totals.Insert(1, new FolioReceiptTotalDTO { Key = FolioReceiptTotalKeys.Discount, Amount = 50_000m });
        _attached = PmsReportDocuments.Receipt(body);
        var own = new ReportFile([1], "application/pdf", "pdf");
        var original = new ReportFile([2], "application/pdf", "pdf");
        _print.Setup(x => x.RenderAsync(PmsReportPrintSlots.ReceiptSlot, null, It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportPrintOutcome<ReportFile>(own, PmsReportPrintSlots.ReceiptTemplate, layoutVersion, null));
        _renderer.Setup(x => x.RenderAsync(ReportDocument.TemplateCode, It.Is<object>(data => ReferenceEquals(data, _attached)), ReportFormat.Pdf, It.IsAny<CancellationToken>())).ReturnsAsync(original);

        var result = await Printer().RenderAsync(PmsReportPrintSlots.ReceiptSlot, Build, "PhieuThanhToan");

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Content.Should().Equal(reprint ? original.Content : own.Content);
        _renderer.Verify(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<ReportFormat>(), It.IsAny<CancellationToken>()), Times.Exactly(reprint ? 1 : 0));
    }

    [Fact]
    public async Task Xem_theo_vi_tri_dung_chu_phien_la_nguoi_dang_nhap()
    {
        var session = new ReportViewSession("ma-phien", DateTimeOffset.UnixEpoch);
        _print.Setup(x => x.ViewAsync(PmsReportPrintSlots.ReceiptSlot, null, It.Is<object>(data => ReferenceEquals(data, _attached)), "42", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportPrintOutcome<ReportViewSession>(session, PmsReportPrintSlots.ReceiptTemplate, null, null));

        var result = await Printer().ViewAsync(PmsReportPrintSlots.ReceiptSlot, Build, "PhieuThanhToan", officeDownload: true);

        result.Status.Should().BeTrue(result.Message);
        result.Data.Should().Be(session);
        _print.VerifyAll();
        _viewer.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("template_not_allowed", "Mẫu in này không còn được dùng")]
    [InlineData("unreachable", "Không kết nối được dịch vụ báo cáo.")]
    [InlineData("timeout", "quá thời gian")]
    public async Task Loi_cua_dich_vu_in_thanh_cau_cho_nguoi_dung_khong_lo_chi_tiet(string reason, string expected)
    {
        _print.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object>(), It.IsAny<ReportFormat>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ReportRenderException(reason));

        var result = await Printer().RenderAsync(PmsReportPrintSlots.ReceiptSlot, Build, "PhieuThanhToan");

        result.Status.Should().BeFalse();
        result.Message.Should().Contain(expected).And.NotContain("Report Service");
        result.Data.Should().BeNull();
    }

    [Fact]
    public async Task In_khong_vi_tri_van_di_thang_bo_dung_khong_dung_dich_vu_in_cua_loi()
    {
        _renderer.Setup(x => x.RenderAsync(ReportDocument.TemplateCode, It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportFile([37, 80], "application/pdf", "pdf"));

        var result = await Printer().RenderAsync(Build, "BaoCaoKhac");

        result.Status.Should().BeTrue(result.Message);
        _print.VerifyNoOtherCalls();
    }
}
