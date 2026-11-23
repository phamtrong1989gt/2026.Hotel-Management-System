using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Thao tác hàng loạt trên danh mục THEO KHÁCH SẠN (R-02-03-11/12/14; PRD 5.12–5.14): <c>BatchActionExecutor</c> nạp dòng bằng <c>Set&lt;Floor&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi (lớp 1) làm Id của khách sạn KHÁC thành NOT_FOUND từng dòng;
/// BatchDelete (Atomic + Irreversible) đòi <c>ConfirmIrreversible</c> và trần 100 dòng, dòng còn phòng bị IN_USE ĐỘC LẬP từng dòng còn dòng trống vẫn xoá; BatchActivate / BatchDeactivate bỏ qua dòng đã ở đúng trạng thái (không ghi lại) và chỉ MỘT dòng nhật ký tổng kết.
/// Dịch vụ + executor + <c>OperationalContext</c> THẬT trên SQLite. (Ca CHILD_ACTIVE / IN_USE theo phòng nằm ở <c>FloorChildGuardTests</c>, PARENT_INACTIVE ở <c>FloorParentZoneTests</c>.)
/// </summary>
public sealed class FloorBatchTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// BatchDelete: thiếu <c>ConfirmIrreversible</c> ⇒ <c>Status = false</c>, không xoá; quá trần 100 dòng ⇒ từ chối; lô [tầng còn phòng, tầng trống, Id khách sạn khác, Id không có] ⇒ chỉ dòng trống bị xoá, dòng còn phòng IN_USE giữ nguyên,
    /// Id khách sạn khác / không có ⇒ NOT_FOUND và hàng của khách sạn khác nguyên vẹn; mỗi lô (kể cả lô bị từ chối) MỘT dòng nhật ký, không có nhật ký từng dòng.
    /// </summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran_TungDongIN_USEDocLap_IdKhachSanKhacNotFound_MotDongNhatKy()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneOther = _rig.SeedZone(2, "KV-B", "Khu B");
        var inUse = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "BA", "Tang A", order: 1);
        var empty = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "BB", "Tang B", order: 2);
        var foreign = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneOther, "BF", "Tang F", order: 1);
        _rig.SeedRoom(1, zone, inUse, "101", active: false);   // chỉ còn phòng ĐÃ ngừng — vẫn là tham chiếu (xoá phải chặn)

        var unconfirmed = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [inUse, empty] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(3, "thiếu ConfirmIrreversible ⇒ không xoá gì");

        var tooMany = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");

        var result = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [inUse, empty, foreign, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(empty);
        result.Data.Failed.Should().ContainSingle(f => f.Id == inUse && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND", "Id khách sạn khác không thấy được");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"Floor\" ORDER BY Code").Should().Equal("BA", "BF");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete Floor:%' AND Action NOT LIKE '%bị từ chối%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô đã chạy");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete Floor: bị từ chối%'").Should().Be(2, "hai lô bị từ chối (thiếu xác nhận, quá trần) mỗi lô một dòng nhật ký, không ghi gì khác");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa tầng:%'").Should().Be(0, "không ghi nhật ký từng dòng trong lô (decisions #9)");
    }

    /// <summary>
    /// BatchActivate / BatchDeactivate: dòng của mình đổi đúng (điền người sửa), dòng đã ở đúng trạng thái tính thành công nhưng KHÔNG ghi lại (người sửa vẫn trống); Id khách sạn khác (kể cả dòng đang Sử dụng) và Id không có ⇒ NOT_FOUND từng dòng,
    /// hàng của khách sạn khác nguyên vẹn (Trạng thái · UpdatedDate · UpdatedUser); mỗi lô MỘT dòng nhật ký tổng kết.
    /// </summary>
    [Fact]
    public async Task BatchActivateVaDeactivate_IdKhachSanKhacVaIdLa_NotFoundTungDong_HangKhachSanKhacNguyenVen()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneOther = _rig.SeedZone(2, "KV-B", "Khu B");
        var stopped = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "BA", "Tang A", order: 1);
        var active = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "BB", "Tang B", order: 2);
        var otherStopped = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneOther, "BC", "Tang C", order: 1);
        var otherActive = await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneOther, "BD", "Tang D", order: 2);
        (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(stopped, "BA", "Tang A", 1, status: false))).Status.Should().BeTrue("tầng chưa có phòng ⇒ ngừng sử dụng được");
        (await _rig.Request(FloorServiceRig.Dept2).Service.Edit(FloorServiceRig.Edit(otherStopped, "BC", "Tang C", 1, status: false))).Status.Should().BeTrue();
        var otherBefore = _rig.Rows($"SELECT Id, Status, UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id IN ({otherStopped}, {otherActive}) ORDER BY Id");

        var activate = await _rig.Request(FloorServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, otherStopped, 9999] });
        activate.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        activate.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(otherStopped, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        _rig.Rows($"SELECT Status FROM \"Floor\" WHERE Id = {stopped}").Should().Equal("1");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"Floor\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate Floor:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");

        var deactivate = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [active, otherActive, otherStopped] });
        deactivate.Data!.SuccessIds.Should().Equal(active);
        deactivate.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(otherActive, "NOT_FOUND"), (otherStopped, "NOT_FOUND")], "dòng khách sạn khác không đổi dù đang Sử dụng");
        _rig.Rows($"SELECT Status, UpdatedUser FROM \"Floor\" WHERE Id = {active}").Should().Equal($"0|{FloorServiceRig.ActorId}");
        _rig.Rows($"SELECT Id, Status, UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id IN ({otherStopped}, {otherActive}) ORDER BY Id").Should().Equal(otherBefore, "hàng của khách sạn khác không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDeactivate Floor:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");

        var empty = await _rig.Request(FloorServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [] });
        empty.Status.Should().BeFalse("lô rỗng bị từ chối như hàm lô khác");
    }
}
