using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Thao tác hàng loạt (R-02-13-8/10): từng dòng + lý do; mức mặc định của khách sạn bị chặn DEFAULT_LEVEL_LOCKED (không đếm tham chiếu — luôn 0); khách sạn khác ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết.</summary>
public sealed class TaxAndServiceChargeBatchTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task BatchDelete_MucMacDinhBiLoai_LyDoTungDong_DongKhacVanXoa_MotDongNhatKy()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);     // mặc định
        var charge5 = _rig.SeedLevel(1, 1, 5m);    // mặc định
        var tax8 = _rig.SeedLevel(1, 0, 8m);       // xoá được
        var charge6 = _rig.SeedLevel(1, 1, 6m);    // xoá được
        var foreign = _rig.SeedLevel(2, 0, 5m);    // khách sạn khác

        var result = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [tax10, charge5, tax8, charge6, foreign, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().BeEquivalentTo([tax8, charge6]);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(tax10, "DEFAULT_LEVEL_LOCKED"), (charge5, "DEFAULT_LEVEL_LOCKED"), (foreign, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        result.Data.Failed.Single(f => f.Id == tax10).Message.Should().Be("Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        result.Data.Failed.Single(f => f.Id == charge5).Message.Should().Be("Mức này đang là mức phí dịch vụ mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước");
        _rig.Rows("SELECT Id FROM \"TaxAndServiceCharge\" ORDER BY Id").Should().Equal([tax10.ToString(), charge5.ToString(), foreign.ToString()], "mức mặc định + mức khách sạn khác còn nguyên");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete TaxAndServiceCharge:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }

    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran100_BiTuChoi_KhongXoaGi()
    {
        var id = _rig.SeedLevel(1, 0, 8m);

        var unconfirmed = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id] });
        var tooMany = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });

        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(1);
    }

    [Fact]
    public async Task BatchDeactivate_MucMacDinhBiChan_DongKhacNgung_DongDaNgungBoQua_DienUpdated()
    {
        var tax10 = _rig.SeedLevel(1, 0, 10m);              // mặc định, đang Sử dụng ⇒ bị chặn
        var tax8 = _rig.SeedLevel(1, 0, 8m);                // ngừng được
        var charge5Stopped = _rig.SeedLevel(1, 1, 5m, active: false);   // mặc định nhưng đã Ngừng ⇒ coi là xong, KHÔNG chặn
        var foreign = _rig.SeedLevel(2, 1, 3m);

        var result = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [tax10, tax8, charge5Stopped, foreign] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([tax8, charge5Stopped]);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(tax10, "DEFAULT_LEVEL_LOCKED"), (foreign, "NOT_FOUND")]);
        _rig.Rows($"SELECT Id, Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id IN ({tax10}, {tax8}) ORDER BY Id")
            .Should().Equal([$"{tax10}|1|", $"{tax8}|0|{TaxAndServiceChargeRig.ActorId}"], "mức mặc định còn Sử dụng; dòng ngừng được điền người sửa");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDeactivate TaxAndServiceCharge:%'").Should().Be(1);
    }

    [Fact]
    public async Task BatchActivate_BatDongNgung_BoQuaDongDaSuDung_IdKhachSanKhacLaNotFound_KhongDungHangKhachSanKhac()
    {
        var stopped = _rig.SeedLevel(1, 0, 8m, active: false);
        var active = _rig.SeedLevel(1, 0, 5m);
        var foreign = _rig.SeedLevel(2, 0, 5m, active: false);
        var foreignBefore = _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {foreign}");

        var result = await _rig.Request(TaxAndServiceChargeRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, foreign] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(foreign, "NOT_FOUND")]);
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {stopped}").Should().Equal([$"1|{TaxAndServiceChargeRig.ActorId}"]);
        _rig.Rows($"SELECT IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {active}").Should().Equal([""], "đã Sử dụng ⇒ không ghi lại");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"TaxAndServiceCharge\" WHERE Id = {foreign}").Should().Equal(foreignBefore, "hàng của khách sạn khác không bị đụng");
    }
}
