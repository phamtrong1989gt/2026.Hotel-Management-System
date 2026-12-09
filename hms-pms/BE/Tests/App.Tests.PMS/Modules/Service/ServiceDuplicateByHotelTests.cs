namespace App.Tests.PMS.Modules.Service;

/// <summary>Mã và Tên duy nhất THEO KHÁCH SẠN, vĩnh viễn, không phân biệt hoa thường, kể cả dịch vụ Ngừng sử dụng (R-02-10-3/4): hai khách sạn dùng cùng Mã được; trong một khách sạn thì lỗi dưới đúng ô; xoá thật thì dùng lại được.</summary>
public sealed class ServiceDuplicateByHotelTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _unit2;
    private readonly int _type1;
    private readonly int _type2;

    public ServiceDuplicateByHotelTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _unit2 = _rig.SeedUnit("DEM", "Dem", hotelId: 2);
        _type1 = _rig.SeedType(1, "PHONG", 0);
        _type2 = _rig.SeedType(2, "PHONG", 0);
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task HaiKhachSanDungCungMaVaTen_DuocPhep_TrongMotKhachSan_LoiDuoiDungO()
    {
        await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type1, _unit, "TP_NGAY", "Tien phong ngay");
        var otherHotel = await _rig.Request(ServiceServiceRig.Dept2).Service.Create(ServiceServiceRig.NewRevenue(_type2, _unit2, "TP_NGAY", "Tien phong ngay"));
        var sameCode = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_type1, _unit, "tp_ngay", "Ten khac"));
        var sameName = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_type1, _unit, "MA_KHAC", "TIEN PHONG NGAY"));

        otherHotel.Status.Should().BeTrue(otherHotel.Message);
        (sameCode.Status, sameCode.Field).Should().Be((false, "Code"));
        (sameName.Status, sameName.Field).Should().Be((false, "Name"));
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(2);
    }

    [Fact]
    public async Task DichVuNgungSuDungVanGiuMaTen_XoaThatThiDungLaiDuoc_SuaLoaiTruChinMinh()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type1, _unit, "TP", "Tien phong");
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var stop = ServiceServiceRig.EditOf(current);
        stop.Status = false;
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(stop)).Status.Should().BeTrue();

        var reuse = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_type1, _unit, "TP", "Moi"));
        var keepOwn = ServiceServiceRig.EditOf((await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!);   // mở lại hộp: mốc mới sau lần Ngừng sử dụng (A-142)
        keepOwn.Status = false; keepOwn.Name = "Tien phong (sua)";
        var edit = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(keepOwn);
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(id)).Status.Should().BeTrue();
        var afterDelete = await _rig.Request(ServiceServiceRig.Dept1).Service.Create(ServiceServiceRig.NewRevenue(_type1, _unit, "TP", "Tien phong"));

        (reuse.Status, reuse.Field).Should().Be((false, "Code"));   // dịch vụ Ngừng sử dụng vẫn giữ Mã (R-02-10-3)
        edit.Status.Should().BeTrue("sửa loại trừ chính bản ghi — giữ nguyên Mã không bị coi là trùng");
        afterDelete.Status.Should().BeTrue("Mã / Tên của bản ghi đã xoá thật dùng lại được");
    }
}
