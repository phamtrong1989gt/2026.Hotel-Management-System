using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Thao tác hàng loạt trên danh mục THEO KHÁCH SẠN (R-02-04-11/13/14; PRD 5.9–5.10): <c>BatchActionExecutor</c> nạp dòng bằng <c>Set&lt;RoomType&gt;()</c> của <c>OperationalContext</c> nên bộ lọc phạm vi (lớp 1) làm Id của khách sạn KHÁC thành NOT_FOUND từng dòng;
/// BatchDelete (Atomic + Irreversible) đòi <c>ConfirmIrreversible</c>, dòng còn tham chiếu bị IN_USE ĐỘC LẬP từng dòng còn dòng trống vẫn xoá; BatchActivate / BatchDeactivate bỏ qua dòng đã ở đúng trạng thái (không ghi lại) và chỉ MỘT dòng nhật ký tổng kết.
/// Dịch vụ + executor + <c>OperationalContext</c> THẬT trên SQLite. (Ca CHILD_ACTIVE / IN_USE theo 8 cột nằm ở <c>RoomTypeChildGuardTests</c>.)
/// </summary>
public sealed class RoomTypeBatchTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task DeactivateAsync(int department, int id, string code, string name)
    {
        var response = await _rig.Request(department).Service.Edit(new() { Id = id, Code = code, Name = name, GuestNumber = 2, Order = 1, Status = false });
        response.Status.Should().BeTrue("loại phòng chưa có phòng ⇒ ngừng sử dụng được");
    }

    /// <summary>
    /// BatchDelete: thiếu <c>ConfirmIrreversible</c> ⇒ <c>Status = false</c>, không xoá; lô [loại chỉ còn phòng đã ngừng, loại còn phòng đang dùng, loại trống, Id khách sạn khác, Id không có] ⇒ chỉ dòng trống bị xoá,
    /// hai dòng còn tham chiếu IN_USE độc lập từng dòng (giữ nguyên), Id khách sạn khác / không có ⇒ NOT_FOUND và hàng của khách sạn khác nguyên vẹn; quá trần 100 dòng ⇒ từ chối.
    /// </summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_TungDongIN_USEDocLap_IdKhachSanKhacNotFound_QuaTran()
    {
        var onlyStopped = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "BA", "Hang A", order: 1);
        var inUse = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "BB", "Hang B", order: 2);
        var empty = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "BC", "Hang C", order: 3);
        var foreign = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "BF", "Hang F", order: 1);
        _rig.SeedRoom(1, onlyStopped, "101", active: false);   // chỉ còn phòng ĐÃ ngừng — vẫn là tham chiếu (xoá phải chặn)
        _rig.SeedRoom(1, inUse, "201", active: true);

        var unconfirmed = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [onlyStopped, inUse, empty] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");
        _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(4, "thiếu ConfirmIrreversible ⇒ không xoá gì");

        var tooMany = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");

        var result = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [onlyStopped, inUse, empty, foreign, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(empty);
        result.Data.Failed.Should().ContainSingle(f => f.Id == onlyStopped && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == inUse && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND", "Id khách sạn khác không thấy được");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"RoomType\" ORDER BY Code").Should().Equal("BA", "BB", "BF");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete RoomType:%' AND Action NOT LIKE '%bị từ chối%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô đã chạy");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete RoomType: bị từ chối%'").Should().Be(2, "hai lô bị từ chối (thiếu xác nhận, quá trần) mỗi lô một dòng nhật ký, không ghi gì khác");
    }

    /// <summary>
    /// BatchActivate / BatchDeactivate: dòng của mình đổi đúng, dòng đã ở đúng trạng thái tính thành công nhưng KHÔNG ghi lại (người sửa vẫn trống); Id khách sạn khác (kể cả dòng đang Sử dụng) và Id không có ⇒ NOT_FOUND từng dòng,
    /// hàng của khách sạn khác nguyên vẹn (Trạng thái · UpdatedDate · UpdatedUser); mỗi lô MỘT dòng nhật ký tổng kết.
    /// </summary>
    [Fact]
    public async Task BatchActivateVaDeactivate_IdKhachSanKhacVaIdLa_NotFoundTungDong_HangKhachSanKhacNguyenVen()
    {
        var stopped = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "BA", "Hang A", order: 1);
        var active = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "BB", "Hang B", order: 2);
        var otherStopped = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "BC", "Hang C", order: 1);
        var otherActive = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "BD", "Hang D", order: 2);
        await DeactivateAsync(RoomTypeServiceRig.Dept1, stopped, "BA", "Hang A");
        await DeactivateAsync(RoomTypeServiceRig.Dept2, otherStopped, "BC", "Hang C");
        var otherBefore = _rig.Rows($"SELECT Id, Status, UpdatedDate, UpdatedUser FROM \"RoomType\" WHERE Id IN ({otherStopped}, {otherActive}) ORDER BY Id");

        var activate = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, otherStopped, 9999] });
        activate.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        activate.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(otherStopped, "NOT_FOUND"), (9999, "NOT_FOUND")]);
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {stopped}").Should().Equal("1");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"RoomType\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate RoomType:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");

        var deactivate = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [active, otherActive, otherStopped] });
        deactivate.Data!.SuccessIds.Should().Equal(active);
        deactivate.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(otherActive, "NOT_FOUND"), (otherStopped, "NOT_FOUND")], "dòng khách sạn khác không đổi dù đang Sử dụng");
        _rig.Rows($"SELECT Status, UpdatedUser FROM \"RoomType\" WHERE Id = {active}").Should().Equal($"0|{RoomTypeServiceRig.ActorId}");
        _rig.Rows($"SELECT Id, Status, UpdatedDate, UpdatedUser FROM \"RoomType\" WHERE Id IN ({otherStopped}, {otherActive}) ORDER BY Id").Should().Equal(otherBefore, "hàng của khách sạn khác không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDeactivate RoomType:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }
}
