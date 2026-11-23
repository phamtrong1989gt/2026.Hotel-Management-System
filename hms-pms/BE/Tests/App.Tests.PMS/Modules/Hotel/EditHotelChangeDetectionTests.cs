using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// PHÁT HIỆN THAY ĐỔI của lệnh Sửa (review vòng hai F1 — BLOCKER): <c>HotelChangeLog.Diff</c> so GIÁ TRỊ GỐC, KHÔNG so chữ hiển thị đã cắt ≤ 120 ký tự / đã đổi xuống dòng thành dấu cách. Bản cũ so chuỗi đã cắt nên đổi chỉ ở phần bị cắt
/// (điều khoản, địa chỉ, tên…) hoặc chỉ đổi xuống dòng ⇒ «không trường nào đổi» ⇒ Sửa trả thành công NHƯNG KHÔNG LƯU, KHÔNG nhật ký (MẤT SỬA lặng lẽ). Chạy <c>HotelService.Edit</c> THẬT trên SQLite: đổi ở ký tự 150 / 151 ⇒ lưu + đúng MỘT dòng nhật ký;
/// chỉ đổi «\n» thành « » ⇒ lưu; hai trường đổi ⇒ đúng HAI dòng; không đổi gì ⇒ KHÔNG ghi, KHÔNG nhật ký (A-67).
/// </summary>
public sealed class EditHotelChangeDetectionTests : IDisposable
{
    private const string Clipped = "…";

    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static string Clip120(string value) => value[..120];

    private async Task<(int Id, int LogsBefore)> HotelWith(Action<EditHotelCommand> seed)
    {
        var id = await _rig.CreateAsync();
        var command = HotelServiceRig.UnchangedEdit(id);
        seed(command);
        var saved = await _rig.Service.Edit(command);
        saved.Status.Should().BeTrue(saved.Message + _rig.Errors);
        return (id, _rig.LogActions().Count);
    }

    private string Column(string column) => _rig.Rows($"SELECT {column} FROM Hotel").Single();

    [Fact]
    public async Task BookingTerms_DoiOKyTu150_PhanBiCat_VanLuu_DungMotDongNhatKy()
    {
        var original = new string('a', 200);
        var (id, logsBefore) = await HotelWith(c => c.BookingTerms = original);
        var changed = original.Remove(150, 1).Insert(150, "b");

        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.BookingTerms = changed;
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        Column("BookingTerms").Should().Be(changed, "đổi chỉ ở phần bị cắt khỏi dòng nhật ký VẪN phải lưu");
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be($"Điều khoản chung: '{Clip120(original)}{Clipped}' → '{Clip120(changed)}{Clipped}'", "dòng nhật ký vẫn cắt gọn ≤ 120 ký tự mỗi giá trị");
        Column("UpdatedUser").Should().Be("7");
    }

    [Fact]
    public async Task Address_DoiOKyTu151_PhanBiCat_VanLuu_DungMotDongNhatKy()
    {
        var original = new string('d', 300);
        var (id, logsBefore) = await HotelWith(c => c.Address = original);
        var changed = original.Remove(150, 1).Insert(150, "e");

        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.Address = changed;
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        Column("Address").Should().Be(changed);
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().StartWith("Địa chỉ: '");
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("CompanyName")]
    [InlineData("CompanyReportTitle1")]
    [InlineData("CompanyReportTitle2")]
    public async Task ChuoiDaiKhac_DoiSauKyTu120_VanLuu_DungMotDongNhatKy(string field)
    {
        var original = new string('x', 190);
        var (id, logsBefore) = await HotelWith(c => Assign(c, field, original));
        var changed = original.Remove(150, 1).Insert(150, "y");

        var edit = HotelServiceRig.UnchangedEdit(id, name: field == "Name" ? original : "Khach san 01");
        Assign(edit, field, changed);
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        Column(field).Should().Be(changed, field);
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle(field);
    }

    [Fact]
    public async Task BookingTerms_ChiDoiXuongDongThanhDauCach_VanLuu_DungMotDongNhatKy()
    {
        var (id, logsBefore) = await HotelWith(c => c.BookingTerms = "dong 1\ndong 2");

        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.BookingTerms = "dong 1 dong 2";   // chữ hiển thị trong nhật ký GIỐNG HỆT (xuống dòng → dấu cách) nhưng giá trị gốc khác
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        Column("BookingTerms").Should().Be("dong 1 dong 2");
        _rig.LogActions().Skip(logsBefore).Should().ContainSingle().Which.Should().Be("Điều khoản chung: 'dong 1 dong 2' → 'dong 1 dong 2'");
    }

    [Fact]
    public async Task HaiTruongDoi_MotDaiMotNgan_DungHaiDongNhatKy_TheoThuTuTruong()
    {
        var original = new string('a', 200);
        var (id, logsBefore) = await HotelWith(c => c.BookingTerms = original);

        var edit = HotelServiceRig.UnchangedEdit(id, name: "Khach san 01 moi");
        edit.BookingTerms = original.Remove(150, 1).Insert(150, "b");
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        var lines = _rig.LogActions().Skip(logsBefore).ToList();
        lines.Should().HaveCount(2, "MỘT dòng cho MỖI trường đổi (A-67)");
        lines[0].Should().Be("Tên: 'Khach san 01' → 'Khach san 01 moi'");
        lines[1].Should().StartWith("Điều khoản chung: '");
    }

    [Fact]
    public async Task KhongTruongNaoDoi_KhongGhi_KhongNhatKy_KhongDienNguoiSua()
    {
        var original = new string('a', 200);
        var (id, logsBefore) = await HotelWith(c => c.BookingTerms = original);
        var updatedBefore = Column("UpdatedDate");

        var edit = HotelServiceRig.UnchangedEdit(id);
        edit.BookingTerms = original;
        var response = await _rig.Service.Edit(edit);

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        _rig.LogActions().Count.Should().Be(logsBefore, "không đổi gì ⇒ không nhật ký");
        Column("UpdatedDate").Should().Be(updatedBefore, "không đổi gì ⇒ không ghi CSDL");
    }

    [Fact]
    public async Task KhongDoiGi_TrenKhachSanMoiTaoBangK77_KhongGhi()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.Service.Edit(HotelServiceRig.UnchangedEdit(id));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        _rig.LogActions().Count.Should().Be(logsBefore);
        Column("UpdatedDate").Should().BeEmpty("UpdatedDate trống tới lần sửa đầu có đổi (R-02-01-49)");
    }

    [Fact]
    public void Diff_SoGiaTriGoc_MoiKieu_KhongSoChuDaCat()
    {
        var a = new HotelEntity { Code = "KS01", Name = "A", MinutesBlock = 10, OverbookingLimit = null, CompensationRequiresComplaint = null, DefaultServiceCharge = 5m, DefaultTaxRate = 10m, Status = true };
        var same = new HotelEntity { Code = "KS01", Name = "A", MinutesBlock = 10, OverbookingLimit = null, CompensationRequiresComplaint = null, DefaultServiceCharge = 5.000m, DefaultTaxRate = 10m, Status = true };
        HotelChangeLog.Diff(HotelChangeLog.Capture(a), HotelChangeLog.Capture(same)).Should().BeEmpty("5 và 5.000 là CÙNG một giá trị decimal");

        var changed = new HotelEntity { Code = "KS01", Name = "A", MinutesBlock = 11, OverbookingLimit = 0, CompensationRequiresComplaint = false, DefaultServiceCharge = 5m, DefaultTaxRate = 8m, Status = false };
        HotelChangeLog.Diff(HotelChangeLog.Capture(a), HotelChangeLog.Capture(changed)).Should().Equal(
            "Phút ân hạn: 10 → 11",
            "Giới hạn đặt vượt tồn: (trống) → 0",
            "Đền bù phải có khiếu nại: (trống) → Tắt",
            "Thuế mặc định: 10% → 8%",
            "Trạng thái: Sử dụng → Ngừng sử dụng");
    }

    [Fact]
    public void Diff_ChuoiKhacHoaThuong_VaKhoangTrang_LaDoi()
    {
        var a = new HotelEntity { Code = "KS01", Name = "Khach san" };
        HotelChangeLog.Diff(HotelChangeLog.Capture(a), HotelChangeLog.Capture(new HotelEntity { Code = "KS01", Name = "khach san" })).Should().ContainSingle("so Ordinal — đổi hoa thường là đổi");
        HotelChangeLog.Diff(HotelChangeLog.Capture(a), HotelChangeLog.Capture(new HotelEntity { Code = "KS01", Name = "Khach san " })).Should().ContainSingle();
    }

    private static void Assign(EditHotelCommand command, string field, string value)
    {
        switch (field)
        {
            case "Name": command.Name = value; break;
            case "CompanyName": command.CompanyName = value; break;
            case "CompanyReportTitle1": command.CompanyReportTitle1 = value; break;
            case "CompanyReportTitle2": command.CompanyReportTitle2 = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, null);
        }
    }
}
