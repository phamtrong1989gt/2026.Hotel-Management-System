using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Thao tác hàng loạt trên danh mục THEO KHÁCH SẠN (R-02-02-14/15; PRD 5.9–5.10, 9.10): <c>BatchActionExecutor</c> nạp dòng bằng <c>Set&lt;Zone&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi (lớp 1) làm Id của khách sạn KHÁC thành NOT_FOUND từng dòng;
/// BatchActivate bỏ qua dòng đã Sử dụng (không ghi lại); BatchDelete đòi <c>ConfirmIrreversible</c> và trần 100 dòng. Dịch vụ + executor + <c>OperationalContext</c> THẬT trên SQLite.
/// </summary>
public sealed class ZoneBatchTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task DeactivateAsync(int department, int id, string code, string name)
    {
        var response = await _rig.Request(department).Service.Edit(new() { Id = id, Code = code, Name = name, Type = EZoneType.Hotel, Status = false });
        response.Status.Should().BeTrue("khu vực chưa có tầng / phòng ⇒ ngừng sử dụng được");
    }

    /// <summary>BatchActivate: dòng Ngừng ⇒ bật; dòng đã Sử dụng ⇒ tính thành công nhưng KHÔNG ghi lại; Id khách sạn khác và Id không có ⇒ NOT_FOUND từng dòng, hàng của khách sạn khác nguyên vẹn; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchActivate_BatDongNgung_BoQuaDongDaSuDung_IdKhachSanKhacVaIdLaNotFound()
    {
        var stopped = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var active = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        var other = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV03", "Khu C");
        await DeactivateAsync(ZoneServiceRig.Dept1, stopped, "KV01", "Khu A");
        await DeactivateAsync(ZoneServiceRig.Dept2, other, "KV03", "Khu C");
        var otherBefore = _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"Zone\" WHERE Id = {other}");

        var result = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, other, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(other, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id = {stopped}").Should().Equal("1");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"Zone\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"Zone\" WHERE Id = {other}").Should().Equal(otherBefore, "hàng của khách sạn khác không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate Zone:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }

    /// <summary>BatchDelete: thiếu <c>ConfirmIrreversible</c> ⇒ từ chối, không xoá; quá trần 100 dòng ⇒ từ chối; Id của khách sạn khác ⇒ NOT_FOUND từng dòng (không xoá), lô lẫn dòng của mình vẫn xoá dòng của mình.</summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran_VaIdKhachSanKhac_TungDongNotFound()
    {
        var x = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var y = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        var z = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV03", "Khu C");

        var unconfirmed = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [x, y] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");

        var tooMany = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
        _rig.Count("SELECT COUNT(*) FROM \"Zone\"").Should().Be(3, "hai lượt bị từ chối ⇒ không xoá gì");

        var foreign = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [z], ConfirmIrreversible = true });
        foreign.Data!.SuccessIds.Should().BeEmpty();
        foreign.Data.Failed.Should().ContainSingle(f => f.Id == z && f.Code == "NOT_FOUND");
        _rig.Count("SELECT COUNT(*) FROM \"Zone\"").Should().Be(3, "Id khách sạn khác không thấy được ⇒ không xoá");

        var mixed = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [x, z], ConfirmIrreversible = true });
        mixed.Data!.SuccessIds.Should().Equal(x);
        mixed.Data.Failed.Should().ContainSingle(f => f.Id == z && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"Zone\" ORDER BY Code").Should().Equal("KV02", "KV03");
    }
}
