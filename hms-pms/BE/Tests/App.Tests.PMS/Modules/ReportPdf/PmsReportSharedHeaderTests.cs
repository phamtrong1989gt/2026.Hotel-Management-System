using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Api.PMS.Composition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Modules.ReportCenter.Application;
using PTCore.Modules.Reporting.Application;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>
/// MỘT nguồn đầu trang in + BẬT «Đầu trang dùng chung» của lõi (A-226): đầu trang dựng từ khách sạn ĐANG CHỌN (tên · địa chỉ · MST · điện thoại · email · tên công ty · logo), mọi đường in (PDF và bản xem, có và không có vị trí in)
/// thay đầu trang của bộ dựng bằng nó; chưa xác định khách sạn thì giữ đầu trang bộ dựng + logo như trước nay; PMS khai đủ hai mẫu đầu trang chung và mọi mẫu cho sửa của PMS nhận nó.
/// </summary>
public sealed class PmsReportSharedHeaderTests
{
    private static readonly byte[] LogoBytes = [0x89, 0x50, 0x4E, 0x47, 0x01];

    private static HotelEntity Lan(Action<HotelEntity>? tweak = null)
    {
        var hotel = new HotelEntity
        {
            Id = 2, Name = "Khách sạn Lan", TaxCode = "0107654321", Address = "2 Nguyễn Huệ, Quận 1", Phone = "0281234567", Email = "info@lan.vn",
            CompanyName = "Công ty TNHH Lan Hồng", CompanyReportTitle1 = "CÔNG TY CỔ PHẦN LAN", CompanyReportTitle2 = "Chi nhánh miền Nam",
        };
        tweak?.Invoke(hotel);
        return hotel;
    }

    // ---------------------------------------------------------------- Đầu trang dựng từ khách sạn

    [Fact]
    public void Co_tieu_de_cong_ty_1_thi_tieu_de_la_cong_ty_va_ten_khach_san_xuong_dong_dia_chi_du_mot_so_truong()
    {
        var header = PmsReportDocuments.HotelHeader(Lan());

        header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN");
        header.Address.Should().Be("Chi nhánh miền Nam\nKhách sạn Lan\n2 Nguyễn Huệ, Quận 1");
        header.TaxCode.Should().Be("0107654321");
        header.Phone.Should().Be("0281234567");
        header.Email.Should().Be("info@lan.vn");
        header.CompanyName.Should().Be("Công ty TNHH Lan Hồng");
    }

    [Fact]
    public void Khong_co_tieu_de_cong_ty_1_thi_tieu_de_la_ten_khach_san_va_dia_chi_chi_con_dia_chi()
    {
        var header = PmsReportDocuments.HotelHeader(Lan(h => (h.CompanyReportTitle1, h.CompanyReportTitle2) = (null, "  ")));

        header.Name.Should().Be("Khách sạn Lan");
        header.Address.Should().Be("2 Nguyễn Huệ, Quận 1", "không có tiêu đề công ty 1 thì tên khách sạn là tiêu đề, không lặp xuống dòng địa chỉ; tiêu đề 2 toàn khoảng trắng bị bỏ");
        header.CompanyName.Should().Be("Công ty TNHH Lan Hồng");
    }

    [Theory]
    [InlineData("CÔNG TY CỔ PHẦN LAN", "trùng tiêu đề (Name)")]
    [InlineData("  công ty cổ phần lan  ", "trùng tiêu đề, khác hoa thường và có khoảng trắng đầu cuối")]
    [InlineData("Chi nhánh miền Nam", "trùng tiêu đề công ty 2 (dòng địa chỉ)")]
    [InlineData("khách sạn lan", "trùng tên khách sạn (dòng địa chỉ)")]
    [InlineData("2 Nguyễn Huệ, Quận 1 ", "trùng dòng địa chỉ")]
    public void Ten_cong_ty_trung_chu_da_in_o_tieu_de_hoac_dong_dia_chi_thi_khong_in_lan_hai(string company, string why)
    {
        var header = PmsReportDocuments.HotelHeader(Lan(h => h.CompanyName = company));

        header.CompanyName.Should().BeNull(why);
    }

    [Fact]
    public void Ten_cong_ty_trung_dia_chi_co_khoang_trang_thua_van_khong_in_lan_hai()
    {
        PmsReportDocuments.HotelHeader(Lan(h => (h.Address, h.CompanyName) = ("  2 Nguyễn Huệ, Quận 1  ", "2 nguyễn huệ, quận 1"))).CompanyName.Should().BeNull();
    }

    [Fact]
    public void Ten_cong_ty_trung_mot_dong_trong_dia_chi_nhieu_dong_thi_khong_in_lan_hai()
    {
        PmsReportDocuments.HotelHeader(Lan(h => (h.Address, h.CompanyName) = ("Tòa nhà X\nCông ty TNHH Lan Hồng", "Công ty TNHH Lan Hồng"))).CompanyName.Should().BeNull();
    }

    [Fact]
    public void Ten_cong_ty_trung_ten_khach_san_khi_khong_co_tieu_de_thi_khong_in_lan_hai()
    {
        var header = PmsReportDocuments.HotelHeader(Lan(h => (h.CompanyReportTitle1, h.CompanyReportTitle2, h.CompanyName) = (null, null, " KHÁCH SẠN LAN")));

        header.Name.Should().Be("Khách sạn Lan");
        header.CompanyName.Should().BeNull("tên công ty giống tên khách sạn đã là tiêu đề");
    }

    [Fact]
    public void Ten_cong_ty_khac_chu_da_in_thi_van_in_va_cat_khoang_trang()
    {
        PmsReportDocuments.HotelHeader(Lan(h => h.CompanyName = "  Công ty Lan Hồng  ")).CompanyName.Should().Be("Công ty Lan Hồng");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Truong_rong_thi_la_null_de_khong_in(string? blank)
    {
        var header = PmsReportDocuments.HotelHeader(Lan(h => (h.TaxCode, h.Phone, h.Email, h.CompanyName) = (blank ?? string.Empty, blank, blank, blank)));

        header.TaxCode.Should().BeNull();
        header.Phone.Should().BeNull();
        header.Email.Should().BeNull();
        header.CompanyName.Should().BeNull();
    }

    [Fact]
    public void Dau_trang_chi_co_chu_khi_it_nhat_mot_truong_co_chu()
    {
        PmsReportDocuments.HasHeaderContent(new ReportDocumentHeader(null)).Should().BeFalse();
        PmsReportDocuments.HasHeaderContent(new ReportDocumentHeader("  ", string.Empty)).Should().BeFalse();
        PmsReportDocuments.HasHeaderContent(new ReportDocumentHeader(null, Email: "a@b.vn")).Should().BeTrue();
        PmsReportDocuments.HasHeaderContent(PmsReportDocuments.HotelHeader(Lan())).Should().BeTrue();
    }

    // ---------------------------------------------------------------- Cửa đầu trang (provider)

    private static Mock<IHotelContext> Context(int? hotelId)
    {
        var context = new Mock<IHotelContext>();
        context.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(hotelId));
        return context;
    }

    private static Mock<IHotelRepository> Hotels(params HotelEntity[] hotels)
    {
        var repository = new Mock<IHotelRepository>();
        repository
            .Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<HotelEntity, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<HotelEntity, bool>> predicate, bool _, CancellationToken _) => hotels.FirstOrDefault(predicate.Compile()));
        return repository;
    }

    /// <summary>Cửa logo giả: <c>ReadAsync</c> trả logo của khách sạn 2 (theo Id); <c>AttachAsync</c> gắn logo cố định — để thấy nơi gọi đi đường nào.</summary>
    private static Mock<IPmsReportLogo> Logos()
    {
        var logo = new Mock<IPmsReportLogo>();
        logo.Setup(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((int id, CancellationToken _) => id == 2 ? LogoBytes : null);
        logo.Setup(x => x.AttachAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReportDocument d, CancellationToken _) => d with { Header = d.Header with { Logo = [9, 9] } });
        return logo;
    }

    private static ReportDocument Built(ReportDocumentHeader? header = null)
        => new(header ?? new ReportDocumentHeader("Tên do bộ dựng"), "TIÊU ĐỀ") { Info = [new("Nhãn", "Giá trị")], Subtitle = "Dòng phụ" };

    [Fact]
    public async Task Ap_dung_thay_dau_trang_bo_dung_bang_dau_trang_khach_san_dang_chon_giu_nguyen_phan_con_lai()
    {
        var logos = Logos();
        var provider = new PmsReportHeaderProvider(Context(2).Object, Hotels(Lan(), Lan(h => (h.Id, h.Name, h.Phone) = (1, "Khách sạn Sen", "0999"))).Object, logos.Object);

        var result = await provider.ApplyAsync(Built());

        result.Header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN");
        result.Header.Phone.Should().Be("0281234567");
        result.Header.Email.Should().Be("info@lan.vn");
        result.Header.CompanyName.Should().Be("Công ty TNHH Lan Hồng");
        result.Header.TaxCode.Should().Be("0107654321");
        result.Header.Logo.Should().Equal(LogoBytes);
        (result.Title, result.Subtitle).Should().Be(("TIÊU ĐỀ", "Dòng phụ"));
        result.Info.Should().ContainSingle().Which.Label.Should().Be("Nhãn");
        logos.Verify(x => x.ReadAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        logos.Verify(x => x.ReadAsync(1, It.IsAny<CancellationToken>()), Times.Never, "chỉ khách sạn ĐANG CHỌN");
        logos.Verify(x => x.AttachAsync(It.IsAny<ReportDocument>(), It.IsAny<CancellationToken>()), Times.Never, "logo đã đọc ở GetAsync — không đọc lần hai");
    }

    [Theory]
    [InlineData(null, "chưa xác định khách sạn")]
    [InlineData(77, "khách sạn không còn")]
    public async Task Khong_co_khach_san_thi_giu_dau_trang_bo_dung_va_chi_gan_logo_nhu_cu(int? hotelId, string why)
    {
        var logos = Logos();
        var provider = new PmsReportHeaderProvider(Context(hotelId).Object, Hotels(Lan()).Object, logos.Object);
        var built = Built();

        var result = await provider.ApplyAsync(built);

        result.Header.Name.Should().Be("Tên do bộ dựng", why);
        result.Header.Phone.Should().BeNull();
        result.Header.Logo.Should().Equal([9, 9], "đường cũ: logo gắn bằng cửa gắn logo");
        logos.Verify(x => x.AttachAsync(built, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Khach_san_khong_logo_ma_bo_dung_da_dua_logo_thi_giu_logo_do()
    {
        var logos = new Mock<IPmsReportLogo>();
        logos.Setup(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((byte[]?)null);
        var provider = new PmsReportHeaderProvider(Context(2).Object, Hotels(Lan()).Object, logos.Object);

        var result = await provider.ApplyAsync(Built(new ReportDocumentHeader("Tên do bộ dựng", Logo: [5, 5])));

        result.Header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN");
        result.Header.Logo.Should().Equal([5, 5]);
    }

    [Fact]
    public async Task Doc_khach_san_loi_thi_in_van_chay_giu_dau_trang_bo_dung_khong_nem_loi()
    {
        var hotels = new Mock<IHotelRepository>();
        hotels.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<HotelEntity, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("csdl"));
        var provider = new PmsReportHeaderProvider(Context(2).Object, hotels.Object, Logos().Object, NullLogger<PmsReportHeaderProvider>.Instance);

        var result = await provider.ApplyAsync(Built());

        result.Header.Name.Should().Be("Tên do bộ dựng");
    }

    [Fact]
    public async Task Huy_thi_nem_tiep_khong_nuot()
    {
        var hotels = new Mock<IHotelRepository>();
        hotels.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<HotelEntity, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());
        var provider = new PmsReportHeaderProvider(Context(2).Object, hotels.Object, Logos().Object);

        await provider.Awaiting(x => x.ApplyAsync(Built())).Should().ThrowAsync<OperationCanceledException>();
    }

    // ---------------------------------------------------------------- Cửa in: cả bốn hàm thay đầu trang

    private readonly Mock<IReportRenderer> _renderer = new();
    private readonly Mock<IReportViewer> _viewer = new();
    private readonly Mock<IReportPrintService> _print = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly List<ReportDocument> _sent = [];

    private PmsReportPrinter Printer(IPmsReportHeader header)
    {
        _user.SetupGet(x => x.UserId).Returns(42);
        _renderer.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .Callback<string, object, ReportFormat, CancellationToken>((_, data, _, _) => _sent.Add((ReportDocument)data))
            .ReturnsAsync(new ReportFile([37, 80], "application/pdf", "pdf"));
        _viewer.Setup(x => x.CreateSessionAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback<string, object, string, bool, CancellationToken>((_, data, _, _, _) => _sent.Add((ReportDocument)data))
            .ReturnsAsync(new ReportViewSession("ma", DateTimeOffset.UnixEpoch));
        _print.Setup(x => x.RenderAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object>(), ReportFormat.Pdf, It.IsAny<CancellationToken>()))
            .Callback<string, string?, object, ReportFormat, CancellationToken>((_, _, data, _, _) => _sent.Add((ReportDocument)data))
            .ReturnsAsync(new ReportPrintOutcome<ReportFile>(new ReportFile([37, 80], "application/pdf", "pdf"), "m", null, null));
        _print.Setup(x => x.ViewAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback<string, string?, object, string, bool, CancellationToken>((_, _, data, _, _, _) => _sent.Add((ReportDocument)data))
            .ReturnsAsync(new ReportPrintOutcome<ReportViewSession>(new ReportViewSession("ma", DateTimeOffset.UnixEpoch), "m", null, null));
        return new PmsReportPrinter(_renderer.Object, _viewer.Object, _user.Object, new Mock<IExcelExportService>().Object, header, _print.Object, NullLogger<PmsReportPrinter>.Instance);
    }

    /// <summary>Cả bốn hàm của cửa in; mỗi hàm trả trạng thái để biết đã chạy được.</summary>
    private static readonly (string Name, Func<PmsReportPrinter, Func<ReportDocument>, Task<bool>> Run)[] Doors =
    [
        ("PDF không vị trí", async (printer, build) => (await printer.RenderAsync(build, "T")).Status),
        ("Xem không vị trí", async (printer, build) => (await printer.ViewAsync(build, "T")).Status),
        ("PDF theo vị trí", async (printer, build) => (await printer.RenderAsync("vi-tri", build, "T")).Status),
        ("Xem theo vị trí", async (printer, build) => (await printer.ViewAsync("vi-tri", build, "T")).Status),
    ];

    public static TheoryData<int> DoorIndexes => [0, 1, 2, 3];

    private PmsReportHeaderProvider RealHeader(int? currentHotel, params HotelEntity[] hotels)
        => new(Context(currentHotel).Object, Hotels(hotels).Object, Logos().Object);

    [Theory]
    [MemberData(nameof(DoorIndexes))]
    public async Task Ca_bon_ham_cua_in_thay_dau_trang_bang_dau_trang_khach_san_dang_chon(int door)
    {
        var printer = Printer(RealHeader(2, Lan()));

        (await Doors[door].Run(printer, () => Built())).Should().BeTrue(Doors[door].Name);

        var sent = _sent.Should().ContainSingle(Doors[door].Name).Subject;
        sent.Header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN", Doors[door].Name);
        sent.Header.Address.Should().Be("Chi nhánh miền Nam\nKhách sạn Lan\n2 Nguyễn Huệ, Quận 1");
        (sent.Header.TaxCode, sent.Header.Phone, sent.Header.Email, sent.Header.CompanyName).Should().Be(("0107654321", "0281234567", "info@lan.vn", "Công ty TNHH Lan Hồng"));
        sent.Header.Logo.Should().Equal(LogoBytes);
    }

    [Theory]
    [MemberData(nameof(DoorIndexes))]
    public async Task Ca_bon_ham_khi_chua_xac_dinh_khach_san_giu_dau_trang_bo_dung_va_logo_nhu_cu(int door)
    {
        var printer = Printer(RealHeader(null, Lan()));

        (await Doors[door].Run(printer, () => Built())).Should().BeTrue(Doors[door].Name);

        var sent = _sent.Should().ContainSingle(Doors[door].Name).Subject;
        sent.Header.Name.Should().Be("Tên do bộ dựng", Doors[door].Name);
        sent.Header.Logo.Should().Equal([9, 9], "đường cũ: logo gắn như trước nay");
    }

    // ---------------------------------------------------------------- Ba bản in tự dựng đầu trang riêng nay đi chung đường

    private static ShiftReportDTO ShiftReport(string? definitionName = "Ca sáng") => new()
    {
        Shift = new ShiftDTO { Id = 104, UserId = 7, Status = EShiftStatus.Closed, OpenedAt = new DateTime(2026, 12, 24, 6, 5, 0), BusinessDate = new DateTime(2026, 12, 24), UserObject = new() { DisplayName = "Bình" } },
        HotelName = "Khách sạn Lan", ShiftDefinitionName = definitionName, Status = EShiftStatus.Closed,
    };

    private static DeclarationGuestListPrintDTO GuestListData() => new()
    {
        HotelName = "Khách sạn Lan", HotelAddress = "dự phòng", HotelTaxCode = "000", FromDate = new DateOnly(2026, 12, 1), ToDate = new DateOnly(2026, 12, 24), PrintedAt = new DateTime(2026, 12, 24, 8, 0, 0), PreparedBy = "Lễ tân",
    };

    public static TheoryData<string> Prints => ["Phiếu thanh toán Folio", "Bàn giao ca", "Danh sách khách lưu trú"];

    private static ReportDocument Print(string name) => name switch
    {
        "Phiếu thanh toán Folio" => PmsReportDocuments.Receipt(PmsReportPrintSlots.SampleReceipt()),
        "Bàn giao ca" => PmsReportDocuments.Shift(ShiftReport(), []),
        _ => PmsReportDocuments.GuestList(GuestListData()),
    };

    [Theory]
    [MemberData(nameof(Prints))]
    public async Task Phieu_Folio_Ban_giao_ca_va_Danh_sach_khach_ra_dau_trang_day_du_khong_con_chi_ten(string name)
    {
        var printer = Printer(RealHeader(2, Lan()));

        (await printer.RenderAsync(() => Print(name), "T")).Status.Should().BeTrue();

        var header = _sent.Should().ContainSingle().Subject.Header;
        header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN", "đúng quy tắc tiêu đề công ty 1 / 2 — GuestList trước đây bỏ qua quy tắc này");
        header.Address.Should().Contain("Chi nhánh miền Nam").And.Contain("2 Nguyễn Huệ");
        header.TaxCode.Should().Be("0107654321", "mã số thuế của khách sạn đang chọn, không phải dữ liệu dự phòng của bản in");
        (header.Phone, header.Email, header.CompanyName).Should().Be(("0281234567", "info@lan.vn", "Công ty TNHH Lan Hồng"));
    }

    [Fact]
    public void Bo_dung_van_tra_dau_trang_du_phong_bang_HotelHeader_cho_ban_dung_thuan()
    {
        PmsReportDocuments.Receipt(PmsReportPrintSlots.SampleReceipt()).Header.Name.Should().Be(PmsReportPrintSlots.SampleReceipt().HotelName);
        PmsReportDocuments.Shift(ShiftReport(), []).Header.Name.Should().Be("Khách sạn Lan");
        var guests = PmsReportDocuments.GuestList(GuestListData()).Header;
        (guests.Name, guests.Address, guests.TaxCode).Should().Be(("Khách sạn Lan", "dự phòng", "000"));
    }

    // ---------------------------------------------------------------- Bàn giao ca: tiêu đề không mang số ca

    [Fact]
    public void Tieu_de_ban_giao_ca_khong_chua_so_ca_ma_ca_nam_o_dong_thong_tin_co_nhan()
    {
        var document = PmsReportDocuments.Shift(ShiftReport(), []);

        document.Title.Should().Be("BÁO CÁO BÀN GIAO CA");
        document.Title.Should().NotMatchRegex(@"\d", "số ca không nằm trong tiêu đề (A-226)");
        document.Info.Should().Contain(x => x.Label == "Mã ca" && x.Value == "104", "R-10-05-10: mã ca vẫn hiện, có nhãn, để gõ vào ô Ca của báo cáo thanh toán của khách");
        document.Info.Should().Contain(x => x.Label == "Ca" && x.Value == "Ca sáng");
        document.Info.Should().Contain(x => x.Label == "Ngày kinh doanh" && x.Value == "24/12/2026");
        document.Info.Select(x => x.Label).Should().ContainInConsecutiveOrder("Khách sạn", "Mã ca", "Ca", "Ngày kinh doanh", "Chủ ca", "Giờ mở");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Ca_mo_khong_chon_ca_dinh_nghia_thi_khong_co_dong_Ca(string? definitionName)
    {
        var document = PmsReportDocuments.Shift(ShiftReport(definitionName), []);

        document.Info.Should().NotContain(x => x.Label == "Ca");
        document.Info.Should().Contain(x => x.Label == "Mã ca" && x.Value == "104");
    }

    // ---------------------------------------------------------------- Bật «Đầu trang dùng chung»

    private static IReadOnlyList<ReportTemplateDefinition> Templates(IServiceCollection services)
        => [.. services.Where(x => x.ServiceType == typeof(ReportTemplateDefinition) && x.ImplementationInstance is ReportTemplateDefinition).Select(x => (ReportTemplateDefinition)x.ImplementationInstance!)];

    private static ReportPrintCatalog Catalog(IServiceCollection services)
        => new(Templates(services),
            [.. services.Where(x => x.ServiceType == typeof(ReportPrintSlotDefinition) && x.ImplementationInstance is ReportPrintSlotDefinition).Select(x => (ReportPrintSlotDefinition)x.ImplementationInstance!)]);

    [Fact]
    public void PMS_khai_du_hai_mau_dau_trang_dung_chung_a4_doc_va_a4_ngang_khong_co_vi_tri_in()
    {
        var services = new ServiceCollection().AddPmsReportPrintSlots();

        var shared = Templates(services).Where(x => x.IsSharedHeader).ToList();
        shared.Select(x => x.Code).Should().BeEquivalentTo([ReportSharedHeader.PortraitCode, ReportSharedHeader.LandscapeCode]);
        shared.Should().OnlyContain(x => x.Engine == ReportSharedHeader.Engine);
        var catalog = Catalog(services);   // chính hàm khởi tạo của lõi: thiếu một khổ ⇒ ném lỗi
        catalog.HasSharedHeader.Should().BeTrue();
        catalog.Slots.SelectMany(x => x.TemplateCodes).Should().NotContain([ReportSharedHeader.PortraitCode, ReportSharedHeader.LandscapeCode], "hai mẫu này chỉ được ghép vào mẫu khác, không in riêng");
    }

    [Fact]
    public void Moi_mau_chung_tu_cho_sua_cua_PMS_nhan_dau_trang_dung_chung_va_ma_bam_dung_phien_ban_co_dau_trang_chung()
    {
        var services = new ServiceCollection().AddPmsReportPrintSlots();
        var catalog = Catalog(services);
        var editable = Templates(services).Where(x => !x.IsSharedHeader).ToList();

        editable.Should().NotBeEmpty().And.HaveCountGreaterThan(PmsReportPrintSlots.ReportLayouts.Count, "phiếu Folio + các hình báo cáo");
        editable.Should().OnlyContain(x => ReportSharedHeader.Accepts(x), "mẫu chung-tu cho sửa của PMS đều nhận đầu trang dùng chung");
        foreach (var template in editable)
            catalog.ShapeHash(template).Should().NotBe(ReportTemplateShape.Hash(template.Sample(), null), $"{template.Code}: bật đầu trang chung ⇒ mã băm dùng bản bố cục có dải SharedHeader (bản riêng cũ hiện «Mẫu gốc đã đổi»)");
    }

    [Fact]
    public void Host_dang_ky_dau_trang_dung_chung_va_mot_cua_dau_trang_in()
    {
        var services = new ServiceCollection();
        services.AddAppModules(isDevelopment: false);

        Templates(services).Where(x => x.IsSharedHeader).Select(x => x.Code).Should().BeEquivalentTo([ReportSharedHeader.PortraitCode, ReportSharedHeader.LandscapeCode]);
        services.Should().ContainSingle(x => x.ServiceType == typeof(IPmsReportHeader) && x.ImplementationType == typeof(PmsReportHeaderProvider), "một cửa đầu trang in");
        services.Should().ContainSingle(x => x.ServiceType == typeof(IReportHeaderProvider) && x.ImplementationType == typeof(PmsReportHeaderProvider), "báo cáo tự tạo dùng cùng lớp");
    }
}
