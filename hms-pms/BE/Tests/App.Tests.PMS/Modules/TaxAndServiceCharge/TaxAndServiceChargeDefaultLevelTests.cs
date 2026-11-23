using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Mức ĐANG LÀ MẶC ĐỊNH của khách sạn (R-02-13-10): KHÔNG xoá, KHÔNG ngừng, KHÔNG đổi Loại / Mức — kiểm theo cặp (Loại, Mức) với <c>Hotel.DefaultTaxRate</c> / <c>DefaultServiceCharge</c> của KHÁCH SẠN CỦA VAI TRÒ. Khách sạn 1: thuế 10 · phí 5; khách sạn 2: thuế 8 · phí 7,5.</summary>
public sealed class TaxAndServiceChargeDefaultLevelTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_MucMacDinh_BiChan_GiuBanGhi_CauTheoLoai_KhongNhatKy()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);
        var charge5 = _rig.SeedLevel(1, 1, 5m);

        var removedTax = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(tax10);
        var removedCharge = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(charge5);

        removedTax.Status.Should().BeFalse();
        removedTax.Message.Should().Be("Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        removedCharge.Message.Should().Be("Mức này đang là mức phí dịch vụ mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1").Should().Be(2, "không xoá gì");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "bị chặn ⇒ không nhật ký");
    }

    [Fact]
    public async Task Xoa_MucKhongPhaiMacDinh_DuocXoa_KeCaCungSoNhungKhacLoai()
    {
        var tax5 = _rig.SeedLevel(1, 0, 5m);   // 5 là phí dịch vụ mặc định, KHÔNG phải thuế mặc định (thuế mặc định = 10)
        var tax8 = _rig.SeedLevel(1, 0, 8m);

        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(tax5)).Status.Should().BeTrue("Thuế 5 không phải mức mặc định — so theo cặp (Loại, Mức)");
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(tax8)).Status.Should().BeTrue();
    }

    [Fact]
    public async Task MacDinhTheoKhachSan_CungMucKhachSanKhacMacDinh_KhachSan1KhongBiChan()
    {
        var hotel1Tax8 = _rig.SeedLevel(1, 0, 8m);   // thuế mặc định của khách sạn 1 là 10 ⇒ thuế 8 của khách sạn 1 xoá được
        var hotel2Tax8 = _rig.SeedLevel(2, 0, 8m);   // thuế mặc định của khách sạn 2 là 8 ⇒ bị chặn

        (await _rig.Request(TaxAndServiceChargeRig.Dept2).Service.Delete(hotel2Tax8)).Status.Should().BeFalse();
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(hotel1Tax8)).Status.Should().BeTrue();
    }

    [Fact]
    public async Task Sua_MucMacDinh_DoiLoaiMucHoacTat_BiChan_FieldLaTruongBiChan_KhongGhi()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);

        var toCharge = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax10, ETaxServiceChargeType.ServiceCharge, 10m));
        var toEight = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax10, ETaxServiceChargeType.Tax, 8m));
        var stop = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax10, ETaxServiceChargeType.Tax, 10m, status: false));

        (toCharge.Status, toCharge.Field).Should().Be((false, "Type"));
        (toEight.Status, toEight.Field).Should().Be((false, "Percentage"));
        (stop.Status, stop.Field).Should().Be((false, "Status"));
        foreach (var blocked in new[] { toCharge, toEight, stop })
            blocked.Message.Should().Be("Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        _rig.Rows($"SELECT Type, CAST(Percentage AS REAL), Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {tax10}").Should().Equal(["0|10|1|"]);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    [Fact]
    public async Task Sua_MucMacDinh_KhongDoiGi_VaBatLaiTrangThai_KhongBiChan()
    {
        var charge5 = _rig.SeedLevel(1, 1, 5m, active: false);   // dữ liệu cũ: mức mặc định đang Ngừng

        var same = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(charge5, ETaxServiceChargeType.ServiceCharge, 5m, status: false));
        var reactivate = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(charge5, ETaxServiceChargeType.ServiceCharge, 5m, status: true));

        same.Status.Should().BeTrue("không đổi gì — không phải một trong bốn việc bị cấm");
        reactivate.Status.Should().BeTrue("bật lại Trạng thái của mức mặc định không bị chặn");
        _rig.Rows($"SELECT Status FROM \"TaxAndServiceCharge\" WHERE Id = {charge5}").Should().Equal(["1"]);
    }

    [Fact]
    public async Task Sua_MucThuong_DoiThoai_MaiKhiMucKhacLaMacDinh()
    {
        var tax8 = _rig.SeedLevel(1, 0, 8m);

        var toFive = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax8, ETaxServiceChargeType.Tax, 5m, status: false));

        toFive.Status.Should().BeTrue(toFive.Message);
    }

    [Fact]
    public async Task KhachSanChuaDatMucMacDinh_KhongMucNaoBiKhoa()
    {
        _rig.SetHotelDefaults(1, null, null);
        var tax10 = _rig.SeedLevel(1, 0, 10m);
        var charge5 = _rig.SeedLevel(1, 1, 5m);

        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Edit(TaxAndServiceChargeRig.EditLevel(tax10, ETaxServiceChargeType.Tax, 10m, status: false))).Status.Should().BeTrue();
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(charge5)).Status.Should().BeTrue("cột Hotel.Default* trống ⇒ không có mức mặc định");
    }

    [Fact]
    public async Task DoiMucMacDinhCuaKhachSan_MucCuDuocMo_MucMoiBiKhoa()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);
        var tax8 = _rig.SeedLevel(1, 0, 8m);
        _rig.SetHotelDefaults(1, 8m, 5m);   // dev đổi mức thuế mặc định ở màn Khách sạn: 10 → 8

        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(tax8)).Status.Should().BeFalse("thuế 8 nay là mặc định");
        (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Delete(tax10)).Status.Should().BeTrue("thuế 10 hết là mặc định ⇒ xoá được");
    }

    [Fact]
    public async Task Doc_GanCoMacDinh_TrangVaGetById_TheoKhachSanCuaVaiTro()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);
        var tax8 = _rig.SeedLevel(1, 0, 8m);
        var charge5 = _rig.SeedLevel(1, 1, 5m);
        var charge6 = _rig.SeedLevel(1, 1, 6m);

        var page = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new())).Data!;
        var byId = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.GetById(tax10)).Data!;
        var byIdNotDefault = (await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.GetById(tax8)).Data!;

        page.Where(x => x.IsHotelDefault).Select(x => x.Id).Should().BeEquivalentTo([tax10, charge5]);
        page.Where(x => !x.IsHotelDefault).Select(x => x.Id).Should().BeEquivalentTo([tax8, charge6]);
        byId.IsHotelDefault.Should().BeTrue();
        byIdNotDefault.IsHotelDefault.Should().BeFalse();
    }
}
