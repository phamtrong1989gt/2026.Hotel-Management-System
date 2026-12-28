using System.Text.RegularExpressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.RevenueReport;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Domain.Core;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Nguồn dữ liệu của module «Báo cáo»: khớp script nạp; ô lọc đổi đúng thành lệnh In và chạy qua service thật.</summary>
public sealed class PmsReportSourceTests : IDisposable
{
    private readonly RevenueReportRig _rig = new();
    private readonly Mock<IOperationsReportService> _operations = new();
    private readonly Mock<IGuestReportService> _guest = new();
    private readonly Mock<IPmsReportHeader> _header = new();
    private static readonly byte[] LogoBytes = [0x89, 0x50, 0x4E, 0x47];

    public void Dispose() => _rig.Dispose();

    private ServiceProvider Provider(IRevenueReportService? revenue = null)
    {
        _operations.Setup(x => x.GetContext(It.IsAny<CancellationToken>())).ReturnsAsync(APIResponseWith<OperationsReportContextDTO>.StatusOk(new OperationsReportContextDTO()));
        _guest.Setup(x => x.GetContext(It.IsAny<CancellationToken>())).ReturnsAsync(APIResponseWith<GuestReportContextDTO>.StatusOk(new GuestReportContextDTO()));
        var printer = new Mock<IPmsReportPrinter>();
        printer.Setup(x => x.Fields(It.IsAny<string>())).Returns<string>(ReportPdfFields.Load);

        var services = new ServiceCollection();
        services.AddSingleton(revenue ?? _rig.Request().Service);
        services.AddSingleton(_operations.Object);
        services.AddSingleton(_guest.Object);
        services.AddSingleton(printer.Object);
        _header.Setup(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReportDocument document, CancellationToken _) => document with { Header = new ReportDocumentHeader("Khách sạn Sen", "1 Lê Lợi", Phone: "0901234567", Logo: LogoBytes) });
        services.AddSingleton(_header.Object);
        services.AddPmsReportSources();
        return services.BuildServiceProvider();
    }

    private static IReportDataSource Source(ServiceProvider provider, string code)
        => provider.GetServices<IReportDataSource>().Single(x => x.Code == code);

    private static string SeedScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            // Báo cáo thêm sau lần nạp đầu nằm ở script nạp bổ sung (CSDL đã chạy script đầu không phải chạy lại): đọc MỌI script nạp.
            var folder = Path.Combine(dir.FullName, "scripts", "sql");
            var files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*_report-center-seed*.sql") : [];
            if (files.Length > 0) return string.Join('\n', files.Select(File.ReadAllText));
        }

        throw new FileNotFoundException("Không thấy script nạp báo cáo.");
    }

    [Fact]
    public void Moi_nguon_co_dong_trong_script_nap_va_nguoc_lai()
    {
        using var provider = Provider();

        var sources = provider.GetServices<IReportDataSource>().Select(x => x.Code).ToList();
        var seeded = Regex.Matches(SeedScript(), @"N'(pms\.[a-z.\-]+)'").Select(x => x.Groups[1].Value).ToList();

        sources.Should().OnlyHaveUniqueItems().And.HaveCount(20).And.BeEquivalentTo(seeded);
    }

    /// <summary>Báo cáo KHÔNG mở sửa mẫu và lý do (khai ở <c>PmsReportPrintSlots</c>): thêm vào đây thì phải có lý do viết ra.</summary>
    private static readonly string[] NotEditable = ["pms.revenue.night-audit", "pms.guest.payments"];

    [Fact]
    public void Moi_bao_cao_tru_Night_Audit_va_Thanh_toan_cua_khach_mo_cho_khach_san_sua_mau()
    {
        using var provider = Provider();

        var sources = provider.GetServices<IReportDataSource>().Cast<PmsReportSource>().ToList();

        sources.Where(x => x.Layouts is null).Select(x => x.Code).Should().BeEquivalentTo(NotEditable,
            "Night Audit có 7–9 khối vượt 4 bảng của bố cục riêng; Thanh toán của khách đổi số bảng (1–3) theo dữ liệu — hai báo cáo này luôn xem bằng mẫu gốc");
        sources.Where(x => x.Layouts is not null).Should().HaveCount(18);
    }

    [Fact]
    public void Mot_vi_tri_in_la_cua_dung_mot_hinh_cua_mot_bao_cao_khong_trung_giua_cac_bao_cao()
    {
        using var provider = Provider();

        var all = provider.GetServices<IReportDataSource>().Cast<PmsReportSource>().Where(x => x.Layouts is not null).SelectMany(x => x.Layouts!.All.Select(l => (x.Code, l.SlotCode, l.TemplateCode))).ToList();

        all.Select(x => x.SlotCode).Should().OnlyHaveUniqueItems();
        all.Select(x => x.TemplateCode).Should().OnlyHaveUniqueItems();
        all.Should().HaveCount(PmsReportPrintSlots.ReportLayouts.Count, "mọi hình đã khai đều được một báo cáo dùng — không khai thừa");
    }

    [Fact]
    public void Nguon_bao_cao_khong_con_giu_vi_tri_in_giua_cac_lan_chay_mac_dinh_cua_loi_la_khong_co()
    {
        using var provider = Provider();

        provider.GetServices<IReportDataSource>().Should().OnlyContain(x => x.PrintSlotCode == null,
            "vị trí in do ResolvePrintSlot quyết định THEO TỪNG LẦN chạy (hàm thuần), không còn thuộc tính nhớ kết quả lần trước");
    }

    [Theory]
    [InlineData("pms.revenue.adr", "bao-cao-doanh-thu-adr")]
    [InlineData("pms.revenue.occupancy", "bao-cao-cong-suat-phong-theo-ngay")]   // hai cách xem: «theo ngày» là hình ĐẦU
    [InlineData("pms.guest.nationality", "bao-cao-khach-theo-quoc-tich")]         // hai cách xem: «theo quốc tịch» là hình đầu
    [InlineData("pms.operations.arrival", "bao-cao-khach-den-va-di")]             // hai cách xem: «theo phòng» là hình đầu
    [InlineData("pms.operations.internal-control", "bao-cao-kiem-soat-noi-bo")]
    [InlineData("pms.revenue.reconciliation", "bao-cao-doi-chieu-doanh-thu-hoa-don")]
    [InlineData("pms.revenue.night-audit", null)]                                 // không mở sửa mẫu
    [InlineData("pms.guest.payments", null)]
    public void Man_thiet_lap_mo_duoc_hinh_dau_cua_bao_cao_tu_dong_dau_khong_mo_sua_mau_thi_khong_co(string code, string? expected)
    {
        using var provider = Provider();
        var source = (PmsReportSource)Source(provider, code);

        // Đọc qua giao diện của lõi (màn «Quản lý báo cáo» đọc ở đó), không qua lớp cụ thể.
        ((IReportDataSource)source).DesignSlotCode.Should().Be(expected);
        ((IReportDataSource)source).PrintSlotCode.Should().BeNull("khai cho màn thiết lập KHÔNG biến thành vị trí in cố định: vị trí của từng lần xem vẫn do ResolvePrintSlot quyết");
    }

    [Fact]
    public void Moi_bao_cao_sua_duoc_mau_khai_dung_hinh_dau_va_vi_tri_do_da_dang_ky()
    {
        using var provider = Provider();
        var declared = new ServiceCollection().AddPmsReportPrintSlots()
            .Where(x => x.ImplementationInstance is ReportPrintSlotDefinition).Select(x => ((ReportPrintSlotDefinition)x.ImplementationInstance!).Code).ToHashSet();
        var sources = provider.GetServices<IReportDataSource>().Cast<PmsReportSource>().ToList();

        var editable = sources.Where(x => x.Layouts is not null).ToList();
        editable.Should().NotBeEmpty();
        editable.Should().OnlyContain(x => ((IReportDataSource)x).DesignSlotCode == x.Layouts!.All[0].SlotCode, "dòng báo cáo mở hình ĐẦU của báo cáo");
        editable.Select(x => ((IReportDataSource)x).DesignSlotCode!).Should().OnlyContain(slot => declared.Contains(slot), "mã trỏ tới vị trí chưa khai thì hộp «Thiết kế mẫu» không có dòng nào cho báo cáo này");
        sources.Where(x => x.Layouts is null).Should().OnlyContain(x => ((IReportDataSource)x).DesignSlotCode == null, "báo cáo không mở sửa mẫu thì dòng không có thao tác theo hàng");
    }

    private static readonly Dictionary<string, string> AdrValues = new() { ["range"] = "2026-01-01,2026-01-03" };

    private ServiceProvider AdrProvider(RevenueReportPrintDTO print)
    {
        var revenue = new Mock<IRevenueReportService>();
        revenue.Setup(x => x.Print(It.IsAny<RevenueReportOutputCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(APIResponseWith<RevenueReportPrintDTO>.StatusOk(print));
        return Provider(revenue.Object);
    }

    [Fact]
    public async Task ADR_khop_hinh_mau_thi_co_vi_tri_in_de_xem_bang_ban_rieng()
    {
        using var provider = AdrProvider(PmsReportPrintSlots.SampleAdrPrint());
        var source = (PmsReportSource)Source(provider, "pms.revenue.adr");

        var result = await source.BuildAsync(AdrValues);

        result.Status.Should().BeTrue(result.Message);
        source.ResolvePrintSlot(result.Data!, AdrValues).Should().Be(PmsReportPrintSlots.AdrSlot);
    }

    [Fact]
    public async Task ADR_ky_khong_ban_phong_nao_bo_cot_ADR_nhung_van_co_vi_tri_in_vi_cot_sau_giu_vi_tri_goc()
    {
        var empty = PmsReportPrintSlots.SampleAdrPrint();
        foreach (var row in empty.Adr!.Rows.Append(empty.Adr.Total!)) (row.SoldNights, row.Adr) = (0, null);
        using var provider = AdrProvider(empty);
        var source = (PmsReportSource)Source(provider, "pms.revenue.adr");

        var result = await source.BuildAsync(AdrValues);

        result.Status.Should().BeTrue("báo cáo ra bình thường");
        result.Data!.Tables.Single().Columns.Select(x => x.Title).Should().NotContain("ADR", "cột «ADR» trống ở mọi dòng bị bỏ khỏi bảng thật");
        source.ResolvePrintSlot(result.Data!, AdrValues).Should().Be(PmsReportPrintSlots.AdrSlot, "mỗi cột còn lại mang Slot gốc nên lõi đặt ô đúng cột, không trôi sang tiêu đề «ADR»");
    }

    [Fact]
    public async Task Chung_tu_lech_hinh_mau_thi_ra_mau_goc_va_moi_lan_hoi_la_mot_quyet_dinh_moi()
    {
        using var provider = AdrProvider(PmsReportPrintSlots.SampleAdrPrint());
        var source = (PmsReportSource)Source(provider, "pms.revenue.adr");
        var fitting = (await source.BuildAsync(AdrValues)).Data!;
        var tooManyNotes = fitting with { Notes = [.. fitting.Notes, "Ghi chú thừa mà bố cục không có chỗ"] };

        source.ResolvePrintSlot(fitting, AdrValues).Should().Be(PmsReportPrintSlots.AdrSlot);
        source.ResolvePrintSlot(tooManyNotes, AdrValues).Should().BeNull("ghi chú nhiều hơn mẫu thì ghi chú thừa mất lặng lẽ ở bản riêng");
        source.ResolvePrintSlot(fitting, AdrValues).Should().Be(PmsReportPrintSlots.AdrSlot, "hàm thuần: kết quả lệch của lần trước không dính sang lần sau");
        source.ResolvePrintSlot(tooManyNotes, AdrValues).Should().BeNull();
    }

    [Theory]
    [InlineData("pms.revenue.night-audit")]
    [InlineData("pms.guest.payments")]
    public void Bao_cao_khong_mo_sua_mau_khong_bao_gio_co_vi_tri_in(string code)
    {
        using var provider = Provider();
        var source = (PmsReportSource)Source(provider, code);
        var document = new ReportDocument(new ReportDocumentHeader("Khách sạn Sen"), "BÁO CÁO");

        source.Layouts.Should().BeNull();
        source.ResolvePrintSlot(document, new Dictionary<string, string>()).Should().BeNull("báo cáo không mở sửa mẫu thì không bao giờ trả vị trí in, dù chứng từ trông thế nào");
    }

    [Fact]
    public void Moi_vi_tri_in_ma_nguon_bao_cao_khai_deu_co_trong_so_khai_cua_PMS()
    {
        using var provider = Provider();
        var declared = new ServiceCollection().AddPmsReportPrintSlots()
            .Where(x => x.ImplementationInstance is ReportPrintSlotDefinition).Select(x => ((ReportPrintSlotDefinition)x.ImplementationInstance!).Code).ToHashSet();

        var used = provider.GetServices<IReportDataSource>().Cast<PmsReportSource>().SelectMany(x => x.Layouts?.All ?? []).Select(x => x.SlotCode).ToList();

        used.Should().NotBeEmpty().And.OnlyContain(code => declared.Contains(code), "nguồn trỏ tới vị trí chưa khai thì xem báo cáo sẽ lỗi lúc chạy");
    }

    /// <summary>(mã nguồn, giá trị ô lọc của lần chạy, hình mà lần chạy đó dựng ra). Giá trị ô lọc chọn hình; chứng từ của hình đó phải khớp.</summary>
    public static TheoryData<string, string, string> ViewsByValues => new()
    {
        { "pms.revenue.adr", "", "bao-cao-doanh-thu-adr" },
        { "pms.revenue.occupancy", "", "bao-cao-cong-suat-phong-theo-ngay" },
        { "pms.revenue.occupancy", "viewMode=0", "bao-cao-cong-suat-phong-theo-ngay" },
        { "pms.revenue.occupancy", "viewMode=1", "bao-cao-cong-suat-phong-theo-loai-phong" },
        { "pms.revenue.revpar", "viewMode=1", "bao-cao-doanh-thu-revpar" },
        { "pms.revenue.service", "viewMode=1;groupByDate=true", "bao-cao-doanh-thu-theo-nhom-dich-vu" },
        { "pms.revenue.source", "viewMode=1", "bao-cao-doanh-thu-theo-nguon-khach" },
        { "pms.revenue.reconciliation", "", "bao-cao-doi-chieu-doanh-thu-hoa-don" },
        { "pms.operations.guest-ledger", "", "bao-cao-guest-ledger" },
        { "pms.operations.city-ledger", "", "bao-cao-city-ledger" },
        { "pms.operations.deposit", "", "bao-cao-tien-coc-nhan-truoc" },
        { "pms.operations.arrival", "", "bao-cao-khach-den-va-di" },
        { "pms.operations.arrival", "tab=1", "bao-cao-khach-den-va-di" },
        { "pms.operations.arrival", "groupByReservation=true", "bao-cao-khach-den-va-di-gom-theo-don" },
        { "pms.operations.daily-flash", "", "bao-cao-nhanh-cuoi-ngay" },
        { "pms.operations.stock", "", "bao-cao-ton-kho" },
        { "pms.operations.internal-control", "", "bao-cao-kiem-soat-noi-bo" },
        { "pms.operations.internal-control", "viewMode=2", "bao-cao-kiem-soat-noi-bo" },
        { "pms.guest.nationality", "", "bao-cao-khach-theo-quoc-tich" },
        { "pms.guest.nationality", "viewMode=1", "bao-cao-khach-theo-hang-khach" },
        { "pms.guest.cancel", "viewMode=1", "bao-cao-ty-le-huy-va-noshow" },
        { "pms.guest.stay-length", "", "bao-cao-so-dem-luu-tru-trung-binh" },
        { "pms.guest.service-usage", "", "bao-cao-dich-vu-su-dung" },
        { "pms.guest.orders", "", "bao-cao-theo-don" },
    };

    private static Dictionary<string, string> ValuesOf(string text)
        => text.Length == 0 ? [] : text.Split(';').Select(pair => pair.Split('=')).ToDictionary(x => x[0], x => x[1], StringComparer.Ordinal);

    [Theory]
    [MemberData(nameof(ViewsByValues))]
    public void Gia_tri_o_loc_chon_dung_hinh_va_chung_tu_cua_hinh_do_xem_bang_ban_rieng(string code, string values, string expectedSlot)
    {
        using var provider = Provider();
        var source = (PmsReportSource)Source(provider, code);
        var sample = PmsReportPrintSlots.ReportLayouts.Single(x => x.SlotCode == expectedSlot).Sample();

        source.ResolvePrintSlot(sample, ValuesOf(values)).Should().Be(expectedSlot);
    }

    [Theory]
    [InlineData("pms.revenue.occupancy", "viewMode=1", "bao-cao-cong-suat-phong-theo-ngay")]
    [InlineData("pms.revenue.occupancy", "", "bao-cao-cong-suat-phong-theo-loai-phong")]
    [InlineData("pms.operations.arrival", "groupByReservation=true", "bao-cao-khach-den-va-di")]
    [InlineData("pms.operations.arrival", "", "bao-cao-khach-den-va-di-gom-theo-don")]
    [InlineData("pms.guest.nationality", "viewMode=1", "bao-cao-khach-theo-quoc-tich")]
    [InlineData("pms.guest.nationality", "", "bao-cao-khach-theo-hang-khach")]
    public void Chung_tu_cua_hinh_nay_khong_xem_bang_mau_cua_hinh_kia_du_cung_mot_bao_cao(string code, string values, string otherSlot)
    {
        using var provider = Provider();
        var source = (PmsReportSource)Source(provider, code);
        var sampleOfOther = PmsReportPrintSlots.ReportLayouts.Single(x => x.SlotCode == otherSlot).Sample();

        // Giá trị ô lọc chọn hình A nhưng chứng từ lại mang hình B (vd dựng sai cách xem) ⇒ cổng chặn, ra mẫu gốc.
        source.ResolvePrintSlot(sampleOfOther, ValuesOf(values)).Should().BeNull();
    }

    [Theory]
    [InlineData("pms.revenue.occupancy")]
    [InlineData("pms.revenue.adr")]
    [InlineData("pms.revenue.revpar")]
    [InlineData("pms.revenue.service")]
    [InlineData("pms.revenue.source")]
    [InlineData("pms.revenue.night-audit")]
    public async Task Doanh_thu_chay_voi_dung_gia_tri_mac_dinh_cua_o_loc(string code)
    {
        using var provider = Provider();
        var source = Source(provider, code);
        var parameters = await source.GetParametersAsync();
        var defaults = parameters.Where(p => p.Default is not null).ToDictionary(p => p.Name, p => p.Default, StringComparer.Ordinal);

        ReportValueRules.Normalize(parameters, defaults, requireAll: true, out var values).Should().BeNull("mặc định phải chạy được ngay");
        var result = await source.BuildAsync(values);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Tables.Should().NotBeEmpty();
        source.RequiredPermission.Should().Be(new ReportPermission("RevenueReport", "Print"));
    }

    [Fact]
    public async Task Doi_chieu_hoa_don_chay_voi_mac_dinh_dau_thang_toi_ngay_he_thong_ghi_mot_dong_nhat_ky_In()
    {
        using var provider = Provider();
        var source = Source(provider, "pms.revenue.reconciliation");
        var parameters = await source.GetParametersAsync();
        parameters.Should().ContainSingle().Which.Default.Should().Be("2026-11-01,2026-11-21", "cùng mặc định với màn: đầu tháng tới ngày hệ thống");
        ReportValueRules.Normalize(parameters, parameters.ToDictionary(p => p.Name, p => p.Default, StringComparer.Ordinal), requireAll: true, out var values).Should().BeNull("mặc định phải chạy được ngay");
        var before = _rig.Logs();

        var result = await source.BuildAsync(values);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Title.Should().Be("ĐỐI CHIẾU DOANH THU VÀ HOÁ ĐƠN");
        result.Data.Header.Name.Should().Be("Khách sạn Sen", "đầu trang của khách sạn đang chọn");
        _rig.Logs().Should().Be(before + 1);
    }

    /// <summary>Mã nguồn → (quyền xem, quyền tải Excel / Word). Chỉ «Đối chiếu doanh thu và hoá đơn» có quyền riêng: mang số liệu hoá đơn nên quyền In chung của Báo cáo doanh thu KHÔNG mở được.</summary>
    [Fact]
    public void Quyen_xem_va_tai_dung_quyen_dang_gac_man_nguon()
    {
        using var provider = Provider();

        foreach (var source in provider.GetServices<IReportDataSource>())
        {
            var screen = source.Code.Split('.')[1] switch { "revenue" => "RevenueReport", "operations" => "OperationsReport", _ => "GuestReport" };
            var (view, export) = source.Code == "pms.revenue.reconciliation" ? ("Reconciliation", "ReconciliationExport") : ("Print", "Export");
            source.RequiredPermission.Should().Be(new ReportPermission(screen, view), source.Code);
            source.ExportPermission.Should().Be(new ReportPermission(screen, export), source.Code);
        }
    }

    [Fact]
    public async Task Kiem_soat_noi_bo_mac_dinh_ba_thang_va_o_loc_thanh_dung_lenh_In()
    {
        OperationsReportOutputCommand? command = null;
        _operations.Setup(x => x.Print(It.IsAny<OperationsReportOutputCommand>(), It.IsAny<CancellationToken>()))
            .Callback<OperationsReportOutputCommand, CancellationToken>((sent, _) => command = sent)
            .ReturnsAsync(APIResponseWith<OperationsReportPrintDTO>.WithMessage(false, "dừng"));
        using var provider = Provider();
        _operations.Setup(x => x.GetContext(It.IsAny<CancellationToken>())).ReturnsAsync(APIResponseWith<OperationsReportContextDTO>.StatusOk(new OperationsReportContextDTO
        {
            SystemDate = new DateTime(2026, 11, 21), InternalControlFrom = new DateTime(2026, 9, 1), MonthStart = new DateTime(2026, 11, 1),
        }));
        var source = Source(provider, "pms.operations.internal-control");

        var parameters = await source.GetParametersAsync();
        await source.BuildAsync(new Dictionary<string, string> { ["range"] = "2026-09-01,2026-11-21", ["viewMode"] = "2" });

        parameters.Select(x => x.Name).Should().Equal("range", "viewMode");
        parameters[0].Default.Should().Be("2026-09-01,2026-11-21", "ba tháng gần nhất như màn, không phải từ đầu tháng");
        parameters[1].Options!.Select(x => x.Label).Should().Equal("Theo người", "Theo tháng", "Theo người và tháng");
        command.Should().BeEquivalentTo(new
        {
            Report = (EOperationsReportKind?)EOperationsReportKind.InternalControl, FromDate = new DateTime(2026, 9, 1), ToDate = new DateTime(2026, 11, 21), ViewMode = 2,
        }, options => options.ExcludingMissingMembers());
    }

    [Theory]
    [InlineData("pms.revenue.adr")]
    [InlineData("pms.revenue.night-audit")]
    public async Task Bao_cao_he_thong_ap_dau_trang_khach_san_dang_chon_gom_logo_de_mau_goc_va_ban_rieng_deu_co(string code)
    {
        using var provider = Provider();
        var source = Source(provider, code);
        var parameters = await source.GetParametersAsync();
        var defaults = parameters.Where(p => p.Default is not null).ToDictionary(p => p.Name, p => p.Default, StringComparer.Ordinal);
        ReportValueRules.Normalize(parameters, defaults, requireAll: true, out var values).Should().BeNull();

        var result = await source.BuildAsync(values);

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Header.Logo.Should().Equal(LogoBytes, "logo của khách sạn đang chọn đi theo chứng từ ra trung tâm, như bản in từ màn nghiệp vụ");
        result.Data.Header.Name.Should().Be("Khách sạn Sen", "đầu trang của khách sạn đang chọn thay đầu trang do bộ dựng: lõi KHÔNG tự áp đầu trang cho nguồn viết bằng mã");
        result.Data.Header.Phone.Should().Be("0901234567");
        _header.Verify(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Dung_bao_cao_that_bai_thi_khong_ap_dau_trang()
    {
        using var provider = Provider(_rig.Request(failLog: true).Service);

        var result = await Source(provider, "pms.revenue.adr").BuildAsync(new Dictionary<string, string> { ["range"] = "2026-11-18,2026-11-21" });

        result.Status.Should().BeFalse();
        _header.Verify(x => x.ApplyAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>()), Times.Never, "không có chứng từ thì không có gì để áp đầu trang");
    }

    [Fact]
    public async Task Duong_In_tu_choi_thi_tra_dung_cau_cua_no_khong_co_chung_tu()
    {
        using var provider = Provider(_rig.Request(failLog: true).Service);

        var result = await Source(provider, "pms.revenue.adr").BuildAsync(new Dictionary<string, string> { ["range"] = "2026-11-18,2026-11-21" });

        result.Status.Should().BeFalse("không ghi được nhật ký thì không có báo cáo");
        result.Message.Should().Be(RevenueReportRules.MsgLogFailed);
        result.Data.Should().BeNull();
    }

    [Fact]
    public async Task O_loc_thanh_dung_lenh_In_cua_van_hanh_va_khach()
    {
        OperationsReportOutputCommand? operations = null;
        GuestReportOutputCommand? guest = null;
        _operations.Setup(x => x.Print(It.IsAny<OperationsReportOutputCommand>(), It.IsAny<CancellationToken>()))
            .Callback<OperationsReportOutputCommand, CancellationToken>((command, _) => operations = command)
            .ReturnsAsync(APIResponseWith<OperationsReportPrintDTO>.WithMessage(false, "dừng"));
        _guest.Setup(x => x.Print(It.IsAny<GuestReportOutputCommand>(), It.IsAny<CancellationToken>()))
            .Callback<GuestReportOutputCommand, CancellationToken>((command, _) => guest = command)
            .ReturnsAsync(APIResponseWith<GuestReportPrintDTO>.WithMessage(false, "dừng"));
        using var provider = Provider();

        await Source(provider, "pms.operations.stock").BuildAsync(new Dictionary<string, string>
        {
            ["range"] = "2026-11-01,2026-11-21", ["warehouseIds"] = "3,5", ["keyword"] = "nước", ["onlyWarning"] = "true",
        });
        await Source(provider, "pms.guest.payments").BuildAsync(new Dictionary<string, string> { ["range"] = "2026-11-01,2026-11-21" });

        operations.Should().BeEquivalentTo(new
        {
            Report = (EOperationsReportKind?)EOperationsReportKind.Stock, FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 21),
            WarehouseIds = new List<int> { 3, 5 }, Keyword = "nước", OnlyWarning = true,
        }, options => options.ExcludingMissingMembers());
        guest!.PaymentKinds.Should().Equal([0, 1, 2, 3], "bỏ trống Loại thanh toán = mọi loại");
    }

    [Fact]
    public async Task Ma_khong_phai_so_khong_lot_thanh_ma_khac()
    {
        GuestReportOutputCommand? guest = null;
        _guest.Setup(x => x.Print(It.IsAny<GuestReportOutputCommand>(), It.IsAny<CancellationToken>()))
            .Callback<GuestReportOutputCommand, CancellationToken>((command, _) => guest = command)
            .ReturnsAsync(APIResponseWith<GuestReportPrintDTO>.WithMessage(false, "dừng"));
        using var provider = Provider();

        await Source(provider, "pms.guest.orders").BuildAsync(new Dictionary<string, string> { ["partnerIds"] = "7,abc" });

        guest!.PartnerIds.Should().Equal([7, -1], "-1 không trùng mã nào nên đường nghiệp vụ trả «không tìm thấy»");
    }
}
