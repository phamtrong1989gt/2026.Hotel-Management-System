using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Application.Mapping;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Ảnh logo nhúng của khách sạn (F-02-01 R-02-01-9, decisions #29) ở mức DỊCH VỤ + KHO trên CSDL thật (SQLite in-memory, bảng <c>dbo.Hotel</c> chia sẻ với thực thể phụ <c>HotelLogoImage</c>):
/// Thêm / Sửa lưu đúng (bỏ khoảng trắng, trống ⇒ NULL), sai loại / hỏng / quá cỡ ⇒ từ chối CỨNG dưới ô <c>LogoImage</c> và KHÔNG ghi gì, nhật ký chỉ «Logo: đã đặt / đã đổi / đã xoá» (không nội dung ảnh),
/// đường dẫn logo CŨ giữ nguyên, ChannelSync không làm mất logo, và MỌI lượt đọc cả hàng <c>Hotel</c> (đường nóng) KHÔNG kéo cột ảnh nvarchar(max). Mỗi ca bắt được một đột biến.
/// </summary>
public sealed class HotelLogoImageTests : IDisposable
{
    private static readonly string Png = HotelLogoImageRulesTests.Png();
    private static readonly string Jpeg = HotelLogoImageRulesTests.Jpeg();

    private readonly HotelServiceRig _rig = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    /// <inheritdoc />
    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private HotelRepository Repository() => new(_rig.Db, _cache);

    /// <summary>Giá trị cột LogoImage của khách sạn (null khi NULL). Đọc bằng SQL thô để không đi qua ánh xạ của EF.</summary>
    private string? StoredLogo(int id)
    {
        using var command = _rig.Connection.CreateCommand();
        command.CommandText = $"SELECT LogoImage FROM Hotel WHERE Id = {id}";
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    private string? StoredOldLogoPath(int id)
    {
        using var command = _rig.Connection.CreateCommand();
        command.CommandText = $"SELECT Logo FROM Hotel WHERE Id = {id}";
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    private async Task<int> HotelWithLogoAsync(string? logo, string code = "KS01", string name = "Khach san 01", int departmentId = 21, string? oldPath = null)
    {
        _rig.Departments.Add(departmentId, code, name);
        var command = HotelServiceRig.ValidCreate(code, name);
        command.LogoImage = logo;
        command.Logo = oldPath;
        var response = await _rig.Service.CreateHotel(command);
        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        return response.Data!.Id;
    }

    private string AllLogText() => string.Join("\n", _rig.Rows("SELECT * FROM \"Log\""));

    // ---------------------------------------------------------------- Thêm

    [Fact]
    public async Task Them_CoLogoPng_LuuDungMotChuoi_PhanHoiCoLogo_CotDuongDanCuKhongDoi()
    {
        var id = await HotelWithLogoAsync(Png);

        StoredLogo(id).Should().Be(Png);
        StoredOldLogoPath(id).Should().BeNull("ảnh nhúng nằm cột LogoImage, không tràn sang cột đường dẫn cũ");
        (await _rig.Service.GetById(id)).Data!.LogoImage.Should().Be(Png);
    }

    [Fact]
    public async Task Them_ChuoiDanNhieuDong_LuuMotDongKhongKhoangTrang()
    {
        var id = await HotelWithLogoAsync("  " + Jpeg[..30] + "\r\n" + Jpeg[30..] + "\n ");

        StoredLogo(id).Should().Be(Jpeg);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n ")]
    public async Task Them_KhongLogo_CotLaNull_KhongLuuChuoiRong(string? logo)
    {
        var id = await HotelWithLogoAsync(logo);

        StoredLogo(id).Should().BeNull();
        (await _rig.Service.GetById(id)).Data!.LogoImage.Should().BeNull();
    }

    [Theory]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAAAAACw=", "Logo chỉ nhận ảnh PNG hoặc JPG")]
    [InlineData("data:image/svg+xml;base64,PHN2Zy8+", "Logo chỉ nhận ảnh PNG hoặc JPG")]
    [InlineData("data:image/png;base64,!!!!", "Ảnh logo không đọc được hoặc không đúng định dạng PNG / JPG, hãy chọn lại ảnh")]
    public async Task Them_SaiLoaiHoacHong_TuChoi_DuoiOLogoImage_KhongGhiGi(string logo, string message)
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01");
        var command = HotelServiceRig.ValidCreate();
        command.LogoImage = logo;

        var response = await _rig.Service.CreateHotel(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
        response.Field.Should().Be("LogoImage", "FE đặt lỗi dưới đúng ô logo");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0, "từ chối cứng: không tạo khách sạn");
        _rig.LogActions().Should().BeEmpty();
    }

    [Fact]
    public async Task Them_QuaCo_TuChoi()
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01");
        var command = HotelServiceRig.ValidCreate();
        command.LogoImage = "data:image/png;base64," + new string('A', 100_001 - 22);

        var response = await _rig.Service.CreateHotel(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(HotelLogoImageRules.TooLargeMessage);
        response.Field.Should().Be("LogoImage");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);
    }

    [Fact]
    public async Task Them_NhatKyKhongChuaNoiDungAnh()
    {
        await HotelWithLogoAsync(Png);

        AllLogText().Should().NotContain("data:image").And.NotContain(Png[22..], because: "nhật ký không ghi nội dung ảnh");
    }

    // ---------------------------------------------------------------- Sửa

    private EditHotelCommand Edit(int id, string? logoImage, string? oldPath = null)
    {
        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.LogoImage = logoImage;
        edit.Logo = oldPath;
        return edit;
    }

    [Fact]
    public async Task Sua_DatLogoLanDau_Luu_NhatKyChiNoiDaDat()
    {
        var id = await HotelWithLogoAsync(null);
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.EditAsync(Edit(id, Png));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredLogo(id).Should().Be(Png);
        response.Data!.LogoImage.Should().Be(Png, "phản hồi Sửa mang ảnh để hộp không xoá logo ở lần lưu kế");
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Logo: đã đặt");
        AllLogText().Should().NotContain("data:image");
    }

    [Fact]
    public async Task Sua_DoiLogo_NhatKyDaDoi_ChiMotCauUpdateVaMocKhoaDoi()
    {
        var id = await HotelWithLogoAsync(Png);
        var stamp = _rig.Stamp(id);
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.EditAsync(Edit(id, Jpeg));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredLogo(id).Should().Be(Jpeg);
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Logo: đã đổi");
        _rig.Stamp(id).Should().NotBe(stamp, "chỉ đổi logo vẫn là một lần Sửa: mốc khoá lạc quan phải đổi");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Sua_XoaLogo_CotVeNull_NhatKyDaXoa(string? cleared)
    {
        var id = await HotelWithLogoAsync(Png);
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.EditAsync(Edit(id, cleared));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredLogo(id).Should().BeNull("Sửa là PUT toàn phần: ô logo trống = xoá logo");
        response.Data!.LogoImage.Should().BeNull();
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Logo: đã xoá");
    }

    [Fact]
    public async Task Sua_GuiLaiDungLogoDangLuu_KhongLuu_KhongNhatKy_MocKhongDoi()
    {
        var id = await HotelWithLogoAsync(Png);
        var stamp = _rig.Stamp(id);
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.EditAsync(Edit(id, Png));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        response.Data!.LogoImage.Should().Be(Png);
        StoredLogo(id).Should().Be(Png);
        _rig.LogActions().Should().HaveCount(logsBefore, "không đổi gì ⇒ không nhật ký (A-67)");
        _rig.Stamp(id).Should().Be(stamp);
    }

    [Fact]
    public async Task Sua_ChiDoiTen_GuiLaiLogo_LogoConNguyen()
    {
        var id = await HotelWithLogoAsync(Png);
        var edit = Edit(id, Png);
        edit.Name = "Khach san doi ten";

        var response = await _rig.EditAsync(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredLogo(id).Should().Be(Png, "đổi tên không được làm mất logo");
        _rig.Rows($"SELECT Name FROM Hotel WHERE Id = {id}").Single().Should().Be("Khach san doi ten");
    }

    [Theory]
    [InlineData("data:image/webp;base64,UklGRiQAAABXRUJQ", "Logo chỉ nhận ảnh PNG hoặc JPG")]
    [InlineData("data:image/jpeg;base64,/9j", "Ảnh logo không đọc được hoặc không đúng định dạng PNG / JPG, hãy chọn lại ảnh")]
    public async Task Sua_LogoSai_TuChoi_LogoCuVaMocKhongDoi(string bad, string message)
    {
        var id = await HotelWithLogoAsync(Png);
        var stamp = _rig.Stamp(id);
        var logsBefore = _rig.LogActions().Count;
        var edit = Edit(id, bad);
        edit.Name = "Khong duoc luu";

        var response = await _rig.EditAsync(edit);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(message);
        response.Field.Should().Be("LogoImage");
        StoredLogo(id).Should().Be(Png);
        _rig.Rows($"SELECT Name FROM Hotel WHERE Id = {id}").Single().Should().Be("Khach san 01", "từ chối cứng: không ghi cả các ô khác");
        _rig.LogActions().Should().HaveCount(logsBefore);
        _rig.Stamp(id).Should().Be(stamp);
    }

    [Fact]
    public async Task Sua_DuongDanLogoCu_GiuNguyenKhiGuiLai_VaKhongBiAnhGhiDe()
    {
        var id = await HotelWithLogoAsync(Png, oldPath: "/uploads/hotel/logo-cu.png");

        var response = await _rig.EditAsync(Edit(id, Jpeg, "/uploads/hotel/logo-cu.png"));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredOldLogoPath(id).Should().Be("/uploads/hotel/logo-cu.png", "cột đường dẫn cũ giữ nguyên (FE gửi lại ô ẩn)");
        StoredLogo(id).Should().Be(Jpeg);
    }

    [Fact]
    public async Task ChannelSync_PhanHoiMangLogo_VaKhongLamMatLogo()
    {
        var id = await HotelWithLogoAsync(Png);

        var response = await _rig.ChannelSyncAsync(new HotelChannelSyncCommand { Id = id, ChannelSyncEnabled = true, ChannelSyncReason = "bật kết nối" });

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        response.Data!.LogoImage.Should().Be(Png, "FE nạp lại hộp từ phản hồi này — thiếu ảnh thì lần Lưu kế xoá logo");
        StoredLogo(id).Should().Be(Png);
    }

    // ---------------------------------------------------------------- Đọc: danh sách không ảnh, chi tiết có ảnh, đường nóng không kéo ảnh

    [Fact]
    public async Task GetById_CoLogo_DanhSachKhongCo()
    {
        var id = await HotelWithLogoAsync(Png);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());

        // Danh sách ánh xạ từ thực thể đọc cả hàng (không có thực thể phụ) ⇒ LogoImage null; chi tiết đọc riêng cột ảnh.
        var wholeRow = await _rig.Db.Set<HotelEntity>().AsNoTracking().SingleAsync(x => x.Id == id);
        mapper.Map<HotelDTO>(wholeRow).LogoImage.Should().BeNull("danh sách không mang ảnh (hàng trăm KB × số dòng)");
        (await _rig.Service.GetById(id)).Data!.LogoImage.Should().Be(Png);
    }

    [Fact]
    public async Task DuongNong_DocCaHangHotel_KhongKeoCotAnh()
    {
        var id = await HotelWithLogoAsync(Png);
        _rig.Db.ChangeTracker.Clear();

        _rig.Db.Set<HotelEntity>().ToQueryString().Should().NotContain("LogoImage", "đọc cả hàng Hotel (≈ 70 chỗ) không được kéo cột nvarchar(max)");
        var entity = await Repository().FirstOrDefaultAsync(x => x.Id == id);
        entity.Should().NotBeNull();
        entity!.LogoPart.Should().BeNull();
        var byId = await Repository().GetByIdAsync(id);
        byId!.LogoPart.Should().BeNull();
    }

    [Fact]
    public async Task GhiLaiHangHotelBangDuongKhac_KhongLamMatLogo()
    {
        var id = await HotelWithLogoAsync(Png);
        _rig.Db.ChangeTracker.Clear();

        var entity = await _rig.Db.Set<HotelEntity>().SingleAsync(x => x.Id == id);   // đọc cả hàng, KHÔNG kèm ảnh
        entity.Address = "Đổi bởi chỗ khác (vd chốt ngày)";
        await _rig.Db.SaveChangesAsync();
        _rig.Db.ChangeTracker.Clear();
        var whole = await _rig.Db.Set<HotelEntity>().AsNoTracking().SingleAsync(x => x.Id == id);
        whole.Address = "Cập nhật cả hàng";
        _rig.Db.Update(whole);
        await _rig.Db.SaveChangesAsync();

        StoredLogo(id).Should().Be(Png, "ghi hàng Hotel mà không đụng thực thể ảnh thì cột ảnh phải còn");
    }

    [Fact]
    public async Task GetLogoImage_ChiTraLogoCuaKhachSanDuocHoi()
    {
        var first = await HotelWithLogoAsync(Png, "KS01", "Khach san 01", 21);
        var second = await HotelWithLogoAsync(Jpeg, "KS02", "Khach san 02", 22);
        var none = await HotelWithLogoAsync(null, "KS03", "Khach san 03", 23);
        _rig.Db.ChangeTracker.Clear();

        (await Repository().GetLogoImageAsync(first)).Should().Be(Png);
        (await Repository().GetLogoImageAsync(second)).Should().Be(Jpeg);
        (await Repository().GetLogoImageAsync(none)).Should().BeNull();
        (await Repository().GetLogoImageAsync(9999)).Should().BeNull("khách sạn không tồn tại ⇒ null, không ném lỗi");
    }

    [Fact]
    public async Task HaiKhachSan_SuaLogoMotKhachSan_KhongDungKhachSanKia()
    {
        var first = await HotelWithLogoAsync(Png, "KS01", "Khach san 01", 21);
        var second = await HotelWithLogoAsync(Jpeg, "KS02", "Khach san 02", 22);

        var response = await _rig.EditAsync(Edit(first, null));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        StoredLogo(first).Should().BeNull();
        StoredLogo(second).Should().Be(Jpeg, "không rò sang khách sạn khác");
    }
}
