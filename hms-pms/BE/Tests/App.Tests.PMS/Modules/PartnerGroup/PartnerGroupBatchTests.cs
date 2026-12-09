using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Thao tác hàng loạt trên danh mục THEO KHÁCH SẠN (R-03-01-10/12/13): <c>BatchActionExecutor</c> nạp dòng bằng <c>Set&lt;PartnerGroup&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi (lớp 1) làm Id của khách sạn KHÁC thành NOT_FOUND từng dòng;
/// BatchActivate bỏ qua dòng đã Sử dụng (không ghi lại); BatchDeactivate bỏ qua dòng đã Ngừng; BatchDelete đòi <c>ConfirmIrreversible</c> và trần 100 dòng. Dịch vụ + executor + <c>OperationalContext</c> THẬT trên SQLite.
/// </summary>
public sealed class PartnerGroupBatchTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task DeactivateAsync(int department, int id, string code, string name)
    {
        var response = await _rig.Request(department).Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = code, Name = name, IsOta = false, Status = false });
        response.Status.Should().BeTrue("Ngừng sử dụng không bị chặn: " + response.Message);
    }

    /// <summary>BatchActivate: dòng Ngừng ⇒ bật; dòng đã Sử dụng ⇒ tính xong nhưng KHÔNG ghi lại; Id khách sạn khác và Id không có ⇒ NOT_FOUND từng dòng, hàng của khách sạn khác nguyên vẹn; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchActivate_BatDongNgung_BoQuaDongDaSuDung_IdKhachSanKhacVaIdLaNotFound()
    {
        var stopped = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "A", "Nhom A");
        var active = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "B", "Nhom B");
        var other = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "C", "Nhom C");
        await DeactivateAsync(PartnerGroupServiceRig.Dept1, stopped, "A", "Nhom A");
        await DeactivateAsync(PartnerGroupServiceRig.Dept2, other, "C", "Nhom C");
        var otherBefore = _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"PartnerGroup\" WHERE Id = {other}");

        var result = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, other, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(other, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        _rig.Rows($"SELECT Status FROM \"PartnerGroup\" WHERE Id = {stopped}").Should().Equal("1");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"PartnerGroup\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Rows($"SELECT Status, UpdatedDate, UpdatedUser FROM \"PartnerGroup\" WHERE Id = {other}").Should().Equal(otherBefore, "hàng của khách sạn khác không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate PartnerGroup:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }

    /// <summary>BatchDeactivate: dòng Sử dụng ⇒ tắt (điền người sửa); dòng đã Ngừng ⇒ bỏ qua; Id khách sạn khác ⇒ NOT_FOUND và hàng đó nguyên vẹn.</summary>
    [Fact]
    public async Task BatchDeactivate_TatDongSuDung_BoQuaDongDaNgung_IdKhachSanKhacNotFound()
    {
        var on = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "A", "Nhom A");
        var off = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "B", "Nhom B");
        var other = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "C", "Nhom C");
        await DeactivateAsync(PartnerGroupServiceRig.Dept1, off, "B", "Nhom B");

        var result = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [on, off, other] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([on, off]);
        result.Data.Failed.Should().ContainSingle(f => f.Id == other && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Id, Status, IFNULL(UpdatedUser, '') FROM \"PartnerGroup\" ORDER BY Id").Should().Equal($"{on}|0|7", $"{off}|0|7", $"{other}|1|");
    }

    /// <summary>BatchDelete: thiếu <c>ConfirmIrreversible</c> ⇒ từ chối, không xoá; quá trần 100 dòng ⇒ từ chối; Id của khách sạn khác ⇒ NOT_FOUND từng dòng (không xoá), lô lẫn dòng của mình vẫn xoá dòng của mình.</summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran_VaIdKhachSanKhac_TungDongNotFound()
    {
        var x = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "A", "Nhom A");
        var y = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "B", "Nhom B");
        var z = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "C", "Nhom C");

        var unconfirmed = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [x, y] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");

        var tooMany = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(3, "hai lượt bị từ chối ⇒ không xoá gì");

        var foreign = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [z], ConfirmIrreversible = true });
        foreign.Data!.SuccessIds.Should().BeEmpty();
        foreign.Data.Failed.Should().ContainSingle(f => f.Id == z && f.Code == "NOT_FOUND");
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(3, "Id khách sạn khác không thấy được ⇒ không xoá");

        var mixed = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [x, z], ConfirmIrreversible = true });
        mixed.Data!.SuccessIds.Should().Equal(x);
        mixed.Data.Failed.Should().ContainSingle(f => f.Id == z && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"PartnerGroup\" ORDER BY Code").Should().Equal("B", "C");
    }
}
