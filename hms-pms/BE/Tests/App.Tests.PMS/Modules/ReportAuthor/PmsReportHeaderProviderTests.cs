using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using PTCore.Modules.Reporting.Application;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.ReportAuthor;

/// <summary>
/// <see cref="PmsReportHeaderProvider"/> — đầu trang báo cáo tự tạo = khách sạn ĐANG CHỌN (không phải khách sạn khác), dựng bằng chính <see cref="PmsReportDocuments.HotelHeader"/> của bản in sẵn có.
/// </summary>
public sealed class PmsReportHeaderProviderTests
{
    private static readonly HotelEntity Plain = new() { Id = 1, Name = "Khách sạn Sen", TaxCode = "0101234567", Address = "1 Lê Lợi, Quận 1" };
    private static readonly HotelEntity Titled = new()
    {
        Id = 2, Name = "Khách sạn Lan", TaxCode = "0107654321", Address = "2 Nguyễn Huệ, Quận 1",
        CompanyReportTitle1 = "CÔNG TY CỔ PHẦN LAN", CompanyReportTitle2 = "Chi nhánh miền Nam",
    };

    private static Mock<IHotelContext> Context(int? hotelId)
    {
        var context = new Mock<IHotelContext>();
        context.Setup(x => x.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(hotelId));
        return context;
    }

    /// <summary>Kho khách sạn giả: áp ĐÚNG biểu thức tìm kiếm của nơi gọi lên danh sách hai khách sạn — nơi gọi lấy nhầm khách sạn thì kiểm thử đỏ.</summary>
    private static Mock<IHotelRepository> Hotels(params HotelEntity[] hotels)
    {
        var repository = new Mock<IHotelRepository>();
        repository
            .Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<HotelEntity, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<HotelEntity, bool>> predicate, bool _, CancellationToken _) => hotels.FirstOrDefault(predicate.Compile()));
        return repository;
    }

    /// <summary>Cửa logo giả: KHÔNG có logo nào (đầu trang như cũ) — các ca cũ không bàn về logo.</summary>
    private static Mock<IPmsReportLogo> NoLogo()
    {
        var logo = new Mock<IPmsReportLogo>();
        logo.Setup(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((byte[]?)null);
        return logo;
    }

    /// <summary>Cửa logo giả theo khách sạn: mỗi Id một logo riêng — nơi gọi hỏi nhầm khách sạn thì nhận nhầm logo, kiểm thử đỏ.</summary>
    private static Mock<IPmsReportLogo> Logos(params (int HotelId, byte[] Image)[] images)
    {
        var logo = new Mock<IPmsReportLogo>();
        logo.Setup(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => images.Where(i => i.HotelId == id).Select(i => i.Image).FirstOrDefault());
        return logo;
    }

    [Fact]
    public async Task Co_tieu_de_cong_ty_thi_tieu_de_la_cong_ty_va_ten_khach_san_xuong_dong_dia_chi()
    {
        var header = await new PmsReportHeaderProvider(Context(2).Object, Hotels(Plain, Titled).Object, NoLogo().Object).GetAsync();

        header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN");
        header.Address.Should().Be("Chi nhánh miền Nam\nKhách sạn Lan\n2 Nguyễn Huệ, Quận 1");
        header.TaxCode.Should().Be("0107654321");
    }

    [Fact]
    public async Task Khong_co_tieu_de_cong_ty_thi_tieu_de_la_ten_khach_san()
    {
        var header = await new PmsReportHeaderProvider(Context(1).Object, Hotels(Plain, Titled).Object, NoLogo().Object).GetAsync();

        header.Should().BeEquivalentTo(new ReportDocumentHeader("Khách sạn Sen", "1 Lê Lợi, Quận 1", TaxCode: "0101234567"));
    }

    [Fact]
    public async Task Dung_cach_dung_cua_ban_in_san_co()
    {
        var header = await new PmsReportHeaderProvider(Context(2).Object, Hotels(Titled).Object, NoLogo().Object).GetAsync();

        header.Should().BeEquivalentTo(PmsReportDocuments.HotelHeader(Titled.Name, Titled.Address, Titled.CompanyReportTitle1, Titled.CompanyReportTitle2, Titled.TaxCode));
    }

    [Fact]
    public async Task Doc_dung_khach_san_dang_chon_chu_khong_khach_san_khac()
    {
        var hotels = Hotels(Plain, Titled);

        var first = await new PmsReportHeaderProvider(Context(1).Object, hotels.Object, NoLogo().Object).GetAsync();
        var second = await new PmsReportHeaderProvider(Context(2).Object, hotels.Object, NoLogo().Object).GetAsync();

        first.TaxCode.Should().Be("0101234567");
        second.TaxCode.Should().Be("0107654321");
    }

    [Fact]
    public async Task Ma_so_thue_trong_thi_khong_in()
    {
        var hotel = new HotelEntity { Id = 3, Name = "Khách sạn Cúc", TaxCode = "  " };

        var header = await new PmsReportHeaderProvider(Context(3).Object, Hotels(hotel).Object, NoLogo().Object).GetAsync();

        header.TaxCode.Should().BeNull();
        header.Name.Should().Be("Khách sạn Cúc");
        header.Address.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Chua_xac_dinh_khach_san_thi_dau_trang_trong_va_khong_doc_kho(int? hotelId)
    {
        var hotels = Hotels(Plain);

        var header = await new PmsReportHeaderProvider(Context(hotelId).Object, hotels.Object, NoLogo().Object).GetAsync();

        header.Should().BeEquivalentTo(new ReportDocumentHeader(null));
        hotels.Verify(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<HotelEntity, bool>>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Khach_san_khong_con_trong_kho_thi_dau_trang_trong()
    {
        var header = await new PmsReportHeaderProvider(Context(77).Object, Hotels(Plain, Titled).Object, NoLogo().Object).GetAsync();

        header.Should().BeEquivalentTo(new ReportDocumentHeader(null));
    }

    [Fact]
    public async Task Gan_logo_cua_khach_san_dang_chon_khong_phai_khach_san_khac()
    {
        var logos = Logos((1, [1, 1, 1]), (2, [2, 2, 2]));

        var header = await new PmsReportHeaderProvider(Context(2).Object, Hotels(Plain, Titled).Object, logos.Object).GetAsync();

        header.Logo.Should().Equal(2, 2, 2);
        header.Name.Should().Be("CÔNG TY CỔ PHẦN LAN", "gắn logo không làm đổi phần chữ của đầu trang");
        logos.Verify(x => x.ReadAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        logos.Verify(x => x.ReadAsync(1, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Khach_san_khong_co_logo_thi_dau_trang_nhu_cu()
    {
        var header = await new PmsReportHeaderProvider(Context(1).Object, Hotels(Plain, Titled).Object, Logos((2, [2, 2, 2])).Object).GetAsync();

        header.Logo.Should().BeNull();
        header.Should().BeEquivalentTo(new ReportDocumentHeader("Khách sạn Sen", "1 Lê Lợi, Quận 1", TaxCode: "0101234567"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Chua_xac_dinh_khach_san_thi_khong_doc_logo(int? hotelId)
    {
        var logos = Logos((1, [1, 1, 1]));

        var header = await new PmsReportHeaderProvider(Context(hotelId).Object, Hotels(Plain).Object, logos.Object).GetAsync();

        header.Logo.Should().BeNull();
        logos.Verify(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Khach_san_khong_con_trong_kho_thi_khong_doc_logo()
    {
        var logos = Logos((77, [7, 7, 7]));

        var header = await new PmsReportHeaderProvider(Context(77).Object, Hotels(Plain, Titled).Object, logos.Object).GetAsync();

        header.Logo.Should().BeNull();
        logos.Verify(x => x.ReadAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
