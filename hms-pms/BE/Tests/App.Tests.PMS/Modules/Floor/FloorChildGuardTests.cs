using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (d) CHẶN THEO PHÒNG (R-02-03-12/13/14, DC-12): Ngừng sử dụng khi còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số phòng (Sửa và hàng loạt); chỉ còn phòng đã ngừng ⇒ qua, máy chủ không ép xác nhận (M4 / M6 là của giao diện);
/// Xoá (đơn và hàng loạt) khi còn BẤT KỲ phòng nào (mọi trạng thái) ⇒ IN_USE kèm đúng tổng. Đếm qua repository CÓ PHẠM VI nên phòng của khách sạn khác trỏ cùng <c>FloorId</c> không bị tính. Phòng nạp bằng SQL thô (module Phòng chưa có).
/// </summary>
public sealed class FloorChildGuardTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Tầng «bận» (3 phòng — 2 đang Sử dụng, 1 đã ngừng — kèm 1 phòng của khách sạn khác trỏ nhầm cùng Id) bị chặn Ngừng sử dụng (CHILD_ACTIVE, đơn và hàng loạt) và Xoá (IN_USE, đơn và hàng loạt); CountReferences / CountReferencesBatch nêu đúng bảng + số;
    /// tầng «yên» (chỉ còn phòng đã ngừng) ngừng sử dụng được không cần xác nhận nhưng Xoá vẫn bị chặn; tầng «trống» xoá / ngừng được; Xoá hàng loạt chỉ xoá dòng trống.
    /// </summary>
    [Fact]
    public async Task NgungSuDung_ConPhongDangSuDung_CHILD_ACTIVE_VaXoa_ConPhong_IN_USE()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneOther = _rig.SeedZone(2, "KV-B", "Khu B");
        var busy = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", order: 1);
        var quiet = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T02", "Tang 2", order: 2);
        var empty = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T03", "Tang 3", order: 3);
        var single = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T04", "Tang 4", order: 4);

        _rig.SeedRoom(1, zone, busy, "101", active: true);
        _rig.SeedRoom(1, zone, busy, "102", active: true);
        _rig.SeedRoom(1, zone, busy, "103", active: false);
        _rig.SeedRoom(2, zoneOther, busy, "X99", active: true);   // phòng khách sạn 2 trỏ cùng FloorId — không tính cho khách sạn 1
        _rig.SeedRoom(1, zone, quiet, "201", active: false);       // «yên»: chỉ còn phòng ĐÃ ngừng
        _rig.SeedRoom(1, zone, single, "301", active: true);       // «đơn»: đúng 1 phòng đang Sử dụng

        // CHILD_ACTIVE khi Sửa: nêu số phòng, dưới ô Trạng thái, không ghi
        var blocked = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(single, "T04", "Tang 4", 4, status: false));
        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("Status");
        blocked.Message.Should().Be("Tầng còn 1 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows($"SELECT Status FROM \"Floor\" WHERE Id = {single}").Should().Equal("1");

        // Đếm: đúng bảng + số, ActiveCount; phòng khách sạn khác không tính
        var refs = await _rig.Request(FloorServiceRig.Dept1).Service.CountReferences(busy);
        refs.Data!.Select(x => (x.TableName, x.Count, x.ActiveCount)).Should().Equal(("Room", 3, 2));

        // IN_USE khi Xoá đơn: tổng 3 (không tính phòng của khách sạn 2)
        var remove = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(busy);
        remove.Status.Should().BeFalse();
        remove.Message.Should().Be("Không thể xoá vì đã có 3 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Floor\" WHERE Id = {busy}").Should().Be(1, "giữ bản ghi khi còn tham chiếu");
        var removeQuiet = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(quiet);
        removeQuiet.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng", "chỉ còn phòng đã ngừng vẫn là tham chiếu (xoá phải chặn)");

        // Đếm theo lô: dòng có tổng > 0, kèm số phòng đang Sử dụng; «trống» vắng mặt
        var counts = await _rig.Request(FloorServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [busy, quiet, empty] });
        counts.Data!.Select(x => (x.Code, x.Count, x.ActiveRoomCount)).Should().Equal(("T01", 3, 2), ("T02", 1, 0));

        // Hàng loạt Ngừng sử dụng: «bận» CHILD_ACTIVE (nêu 2 phòng), dòng khác vẫn đổi, Id không còn ⇒ NOT_FOUND
        var deactivate = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [busy, quiet, empty, 9999] });
        deactivate.Data!.SuccessIds.Should().BeEquivalentTo([quiet, empty]);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "CHILD_ACTIVE" && f.Message == "Tầng còn 2 phòng đang Sử dụng, không thể ngừng sử dụng");
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code, Status FROM \"Floor\" ORDER BY Code").Should().Equal("T01|1", "T02|0", "T03|0", "T04|1");

        // Bật lại không điều kiện (khu vực cha đang Sử dụng); chỉ còn phòng đã ngừng ⇒ máy chủ không ép xác nhận khi ngừng
        var reactivate = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(quiet, "T02", "Tang 2", 2, status: true));
        reactivate.Status.Should().BeTrue("bật lại làm được ngay khi khu vực cha đang Sử dụng");
        var stopQuiet = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(quiet, "T02", "Tang 2", 2, status: false));
        stopQuiet.Status.Should().BeTrue("chỉ còn phòng đã ngừng ⇒ máy chủ không ép xác nhận (cảnh báo M4 là của giao diện)");

        // Hàng loạt Xoá: cùng luật — dòng còn phòng bị loại IN_USE kèm đúng tổng, dòng «trống» xoá được
        var batch = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [busy, quiet, empty], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().Equal(empty);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 3 bản ghi khác sử dụng");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == quiet && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Rows("SELECT Code FROM \"Floor\" ORDER BY Code").Should().Equal("T01", "T02", "T04");

        // Tầng trống xoá được (đơn): trả bản ghi vừa xoá, mất khỏi bảng, MỘT dòng nhật ký xoá cùng giao dịch
        var spare = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T05", "Tang 5", order: 5);
        var removed = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(spare);
        removed.Status.Should().BeTrue(removed.Message);
        removed.Data!.Code.Should().Be("T05");
        _rig.Count($"SELECT COUNT(*) FROM \"Floor\" WHERE Id = {spare}").Should().Be(0, "xoá THẬT, không xoá mềm");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa tầng:%'").Should().Be(1);
    }
}
