using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Thêm / Sửa / Xoá: miền Mức theo Loại, trùng cặp THEO khách sạn, nhật ký MỘT dòng mỗi trường, không trường nào đổi ⇒ không ghi (R-02-13-2/3/4/6/9/13/14).</summary>
public sealed class TaxAndServiceChargeWriteTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Them_MacDinhSuDung_GanHotelIdTuVaiTro_DienKiemToan_NhatKyMotDongMoiTruong()
    {
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var created = await request.Service.Create(new() { Type = ETaxServiceChargeType.ServiceCharge, Percentage = 7.5m });   // KHÔNG gửi Status ⇒ mặc định Sử dụng (R-02-13-9)

        created.Status.Should().BeTrue(request.Errors);
        created.Data!.Status.Should().BeTrue();
        _rig.Rows($"SELECT HotelId, Type, CAST(Percentage AS REAL), Status, CreatedUser, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {created.Data.Id}")
            .Should().Equal(["1|1|7.5|1|7|"], "HotelId = khách sạn của vai trò (không từ client), CreatedUser = người đăng nhập, UpdatedUser trống");
        _rig.LogLines(created.Data.Id).Should().Equal("Loại: (trống) → Phí dịch vụ", "Mức (%): (trống) → 7.5", "Trạng thái: (trống) → Sử dụng");
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 5, true)]
    [InlineData(0, 8, true)]
    [InlineData(0, 10, true)]
    [InlineData(0, 7, false)]
    [InlineData(0, 9.5, false)]
    [InlineData(0, 100, false)]
    [InlineData(1, 0, true)]
    [InlineData(1, 100, true)]
    [InlineData(1, 12.34, true)]
    [InlineData(1, 100.5, false)]
    [InlineData(1, 12.345, false)]
    [InlineData(1, -1, false)]
    public async Task Them_MienMucTheoLoai_ThueChi0_5_8_10_PhiDichVu0Den100_Toi2ChuSo(int type, double percentage, bool accepted)
    {
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var response = await request.Service.Create(new() { Type = (ETaxServiceChargeType)type, Percentage = (decimal)percentage });

        response.Status.Should().Be(accepted, response.Message + " " + request.Errors);
        if (!accepted)
        {
            response.Message.Should().Be(type == 0 ? "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" : "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân");
            response.Field.Should().Be("Percentage", "lỗi đặt dưới ô Mức");
            _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1 AND CAST(Percentage AS REAL) = " + percentage.ToString(System.Globalization.CultureInfo.InvariantCulture)).Should().Be(0, "không ghi");
        }
    }

    [Fact]
    public async Task Them_ThieuHoacSaiLoai_ThieuMuc_BiTuChoiDuoiDungO_KhongGhi()
    {
        var noType = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(new() { Percentage = 5m });
        var badType = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(new() { Type = (ETaxServiceChargeType)9, Percentage = 5m });
        var noPercentage = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(new() { Type = ETaxServiceChargeType.Tax });

        (noType.Status, noType.Field).Should().Be((false, "Type"));
        (badType.Status, badType.Message, badType.Field).Should().Be((false, "Loại không hợp lệ", "Type"));
        (noPercentage.Status, noPercentage.Field).Should().Be((false, "Percentage"));
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1").Should().Be(0);
    }

    [Fact]
    public async Task Them_TrungCap_CungKhachSan_BiChan_KhachSanKhacDuoc_CapKhacLoaiDuoc_KeCaMucNgung()
    {
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.Tax, 8m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 7.5m, status: false);   // mức Ngừng sử dụng vẫn giữ chỗ

        var dupTax = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.Tax, 8m));
        var dupTaxWithZeros = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.Tax, 8.00m));
        var dupStopped = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.ServiceCharge, 7.50m));
        var sameNumberOtherType = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.ServiceCharge, 8m));
        var otherHotel = await _rig.Request(TaxAndServiceChargeRig.Dept2).Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.Tax, 8m));

        foreach (var dup in new[] { dupTax, dupTaxWithZeros, dupStopped })
            (dup.Status, dup.Message, dup.Field).Should().Be((false, "Mức này đã tồn tại", "Percentage"));
        sameNumberOtherType.Status.Should().BeTrue("Tax 8 và ServiceCharge 8 là hai mức khác nhau");
        otherHotel.Status.Should().BeTrue("cặp trùng THEO khách sạn — khách sạn khác dùng lại được");
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(4);
    }

    [Fact]
    public async Task Sua_DoiMuc_GhiMotDongNhatKyMoiTruongDoi_DienUpdated_KhongDoiHotelId()
    {
        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 6m);

        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var edited = await request.Service.Edit(TaxAndServiceChargeRig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 6.5m, status: false));

        edited.Status.Should().BeTrue(edited.Message + " " + request.Errors);
        _rig.Rows($"SELECT HotelId, Type, CAST(Percentage AS REAL), Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal(["1|1|6.5|0|7"]);
        _rig.LogLines(id).Skip(3).Should().Equal("Mức (%): 6 → 6.5", "Trạng thái: Sử dụng → Ngừng sử dụng");   // sau ba dòng của lần Thêm: đúng hai trường đổi, KHÔNG dòng cho Loại (không đổi)
    }

    [Fact]
    public async Task Sua_KhongTruongNaoDoi_KhongGhiCsdl_KhongNhatKy()
    {
        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.Tax, 5m);
        var logsBefore = _rig.LogLines(id).Count;

        var same = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(id, ETaxServiceChargeType.Tax, 5.000m));

        same.Status.Should().BeTrue();
        _rig.LogLines(id).Count.Should().Be(logsBefore, "không trường nào đổi ⇒ không nhật ký");
        _rig.Rows($"SELECT IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal([""], "UpdatedUser vẫn trống");
    }

    [Fact]
    public async Task Sua_DoiLoaiHoacMuc_KiemMienTheoLoaiMoi_VaTrungCapLoaiTruChinNo()
    {
        var tax8 = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.Tax, 8m);
        var charge6 = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 6m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 8m);

        var toBadTax = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(charge6, ETaxServiceChargeType.Tax, 6m));   // đổi Loại sang Thuế, 6% không thuộc 0/5/8/10
        var toDuplicate = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(charge6, ETaxServiceChargeType.ServiceCharge, 8m));   // trùng ServiceCharge 8 có sẵn
        var toFreeSlot = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(charge6, ETaxServiceChargeType.ServiceCharge, 9.25m));
        var selfNoChange = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax8, ETaxServiceChargeType.Tax, 8m, status: false));   // đổi riêng Trạng thái — không tự trùng chính nó

        (toBadTax.Status, toBadTax.Message, toBadTax.Field).Should().Be((false, "Thuế suất chỉ nhận 0, 5, 8 hoặc 10", "Percentage"));
        (toDuplicate.Status, toDuplicate.Message, toDuplicate.Field).Should().Be((false, "Mức này đã tồn tại", "Percentage"));
        toFreeSlot.Status.Should().BeTrue();
        selfNoChange.Status.Should().BeTrue("sửa loại trừ chính bản ghi (R-02-13-6)");
    }

    [Fact]
    public async Task Sua_ThieuTrangThaiLoaiHoacMuc_BiTuChoi_KhongLangLeBatLaiMucDangNgung()
    {
        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m, status: false);

        var noStatus = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(new() { Id = id, Type = ETaxServiceChargeType.ServiceCharge, Percentage = 3m });
        var noType = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(new() { Id = id, Percentage = 3m, Status = true });
        var noPercentage = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(new() { Id = id, Type = ETaxServiceChargeType.ServiceCharge, Status = true });

        (noStatus.Status, noStatus.Field).Should().Be((false, "Status"));
        (noType.Status, noType.Field).Should().Be((false, "Type"));
        (noPercentage.Status, noPercentage.Field).Should().Be((false, "Percentage"));
        _rig.Rows($"SELECT Status FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal(["0"], "mức đang Ngừng sử dụng không bị bật lại lặng lẽ");
    }

    [Fact]
    public async Task SuaVaXoa_BanGhiKhongCon_DuLieuKhongTonTai()
    {
        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m);
        _rig.Execute($"DELETE FROM \"TaxAndServiceCharge\" WHERE Id = {id}");

        var edited = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(id, ETaxServiceChargeType.ServiceCharge, 4m));
        var removed = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(id);
        var read = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.GetById(id);

        foreach (var response in new[] { edited.Message, removed.Message, read.Message })
            response.Should().Be("Dữ liệu không tồn tại");
    }

    [Fact]
    public async Task Xoa_MucThuong_XoaThat_NhatKyMotDong_KhongDemThamChieu()
    {
        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m);

        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var removed = await request.Service.Delete(id);

        removed.Status.Should().BeTrue(removed.Message + " " + request.Errors);
        _rig.Count($"SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Be(0, "xoá thật, không xoá mềm");
        _rig.LogLines(id).Last().Should().Be("Xóa mức thuế phí: Phí dịch vụ 3%");
    }

    [Fact]
    public async Task DonViChuaGanKhachSan_BiChanFailClosed_KhongGhi()
    {
        var request = _rig.Request(9999);   // đơn vị chưa ánh xạ tới khách sạn nào
        var created = await request.Service.Create(TaxAndServiceChargeRig.NewLevel(ETaxServiceChargeType.Tax, 5m));

        created.Status.Should().BeFalse();
        request.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>("đơn vị chưa gán khách sạn ⇒ fail-closed (400 HOTEL_NOT_ASSIGNED)");
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(0);
    }
}
