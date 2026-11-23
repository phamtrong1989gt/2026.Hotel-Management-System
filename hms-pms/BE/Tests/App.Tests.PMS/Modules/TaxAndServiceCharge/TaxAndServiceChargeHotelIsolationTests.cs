using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Cô lập khách sạn (R-02-13-1, A-83 / A-84): khách sạn A không đọc / sửa / xoá được mức của khách sạn B (hàm THEO ID ⇒ 403 <c>HotelAccessDeniedException</c>); hàm theo điều kiện chỉ lọc; <c>HotelId</c> bất biến.</summary>
public sealed class TaxAndServiceChargeHotelIsolationTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocMucCuaKhachSanB_403_HangBKhongDoi()
    {
        var levelB = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept2, ETaxServiceChargeType.ServiceCharge, 3m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m);   // cùng cặp ở khách sạn A — hợp lệ (trùng THEO khách sạn)

        var read = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var got = await read.Service.GetById(levelB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id mức của khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var edited = await edit.Service.Edit(TaxAndServiceChargeRig.EditLevel(levelB, ETaxServiceChargeType.ServiceCharge, 4m, status: false));
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa mức khách sạn khác ⇒ 403");

        var remove = _rig.Request(TaxAndServiceChargeRig.Dept1);
        var removed = await remove.Service.Delete(levelB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá mức khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT HotelId, Type, CAST(Percentage AS REAL), Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {levelB}")
            .Should().Equal(["2|1|3|1|"], "hàng của khách sạn B không bị đổi / xoá");

        var list = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Id).Should().NotContain(levelB, "hàm theo điều kiện chỉ LỌC");
        list.Data.Should().ContainSingle();
        var chips = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm mức của khách sạn đang làm việc");
    }

    [Fact]
    public async Task HotelIdTrongLenh_KhongCo_VaHangDuocGhiMangKhachSanCuaVaiTro()
    {
        typeof(App.Modules.PMS.Application.Command.CreateTaxAndServiceChargeCommand).GetProperty("HotelId").Should().BeNull("HotelId KHÔNG do client gửi (A-83)");
        typeof(App.Modules.PMS.Application.Command.EditTaxAndServiceChargeCommand).GetProperty("HotelId").Should().BeNull("HotelId bất biến (R-02-13-1)");

        var id = await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept2, ETaxServiceChargeType.Tax, 0m);
        _rig.Rows($"SELECT HotelId FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal(["2"]);

        var edited = await _rig.Request(TaxAndServiceChargeRig.Dept2).Service.Edit(TaxAndServiceChargeRig.EditLevel(id, ETaxServiceChargeType.Tax, 5m));
        edited.Status.Should().BeTrue();
        _rig.Rows($"SELECT HotelId FROM \"TaxAndServiceCharge\" WHERE Id = {id}").Should().Equal(["2"], "HotelId bất biến sau khi sửa");
    }
}
