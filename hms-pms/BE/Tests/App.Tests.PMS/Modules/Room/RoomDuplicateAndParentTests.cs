using App.Modules.PMS.Application.RoomChange;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (c) TRÙNG MÃ + CHA của Phòng (R-02-05-3/4/5/9/12): Mã duy nhất THEO KHÁCH SẠN, không phân biệt hoa thường, tính cả phòng Ngừng sử dụng, mã của phòng xoá thật dùng lại được, hai khách sạn dùng chung mã; tầng phải THUỘC khu vực, khu vực phải loại Hotel,
/// cha phải đang Sử dụng; đổi Khu vực mà giữ Tầng cũ bị từ chối dưới ô Tầng (đổi Khu vực xoá Tầng); đổi khu vực / tầng KHÔNG qua cổng và KHÔNG phát EV-31; bật lại cần cha đang Sử dụng.
/// </summary>
public sealed class RoomDuplicateAndParentTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TrungMaTheoKhachSan_KhongPhanBietHoaThuong_KeCaNgungSuDung_HaiKhachSanDungChungMa_XoaThatDungLaiDuoc_SuaLoaiTruChinhNo()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "AB1");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "OLD", active: false);

        foreach (var code in new[] { "AB1", "ab1", "  Ab1  ", "old", "OLD" })
        {
            var request = _rig.Request(RoomServiceRig.Dept1);
            var response = await request.Service.Create(RoomServiceRig.NewRoom(zoneA, floorA, typeA, code));
            response.Status.Should().BeFalse($"trùng Mã «{code}» (không phân biệt hoa thường, kể cả phòng Ngừng sử dụng)");
            response.Field.Should().Be("Code", "lỗi đặt dưới ô Mã");
        }

        (await _rig.Request(RoomServiceRig.Dept2).Service.Create(RoomServiceRig.NewRoom(zoneB, floorB, typeB, "AB1"))).Status.Should().BeTrue("hai khách sạn dùng chung mã");
        (await _rig.Request(RoomServiceRig.Dept1).Service.Edit(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "AB1", 5, true))).Status.Should().BeTrue("sửa giữ nguyên Mã: loại trừ chính bản ghi");
        (await _rig.Request(RoomServiceRig.Dept1).Service.Edit(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "OLD", 5, true))).Field.Should().Be("Code", "đổi sang Mã của phòng khác (kể cả đã ngừng) bị từ chối");

        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room)).Status.Should().BeTrue();
        (await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zoneA, floorA, typeA, "AB1"))).Status.Should().BeTrue("mã của phòng đã xoá thật được dùng lại (R-02-05-4)");
    }

    [Fact]
    public async Task Them_TangKhongThuocKhuVuc_KhuVucKhongPhaiHotel_ChaNgungSuDung_BiTuChoiDungO_KhongGhi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var kitchen = _rig.SeedZone(1, "BEP", "Bep", type: 1);
        var kitchenFloor = _rig.SeedFloor(1, kitchen, "TB", "Tang bep");
        var stoppedZone = _rig.SeedZone(1, "KVX", "Khu ngung", active: false);
        var stoppedZoneFloor = _rig.SeedFloor(1, stoppedZone, "TX", "Tang X");
        var stoppedFloor = _rig.SeedFloor(1, zoneA, "TN", "Tang ngung", active: false);
        var stoppedType = _rig.SeedRoomType(1, "LPN", "Loai ngung", active: false);

        var cases = new (int Zone, int Floor, int Type, string Field)[]
        {
            (zoneA, kitchenFloor, typeA, "FloorId"),       // tầng của khu vực khác ⇒ không thuộc khu vực đã chọn
            (kitchen, kitchenFloor, typeA, "ZoneId"),      // khu vực loại Bếp (không phải Hotel)
            (stoppedZone, stoppedZoneFloor, typeA, "ZoneId"),   // khu vực Ngừng sử dụng
            (zoneA, stoppedFloor, typeA, "FloorId"),       // tầng Ngừng sử dụng
            (zoneA, floorA, stoppedType, "RoomTypeId"),    // loại phòng Ngừng sử dụng
        };
        var n = 0;
        foreach (var (zone, floor, type, field) in cases)
        {
            var response = await _rig.Request(RoomServiceRig.Dept1).Service.Create(RoomServiceRig.NewRoom(zone, floor, type, "R" + n++));
            response.Status.Should().BeFalse();
            response.Field.Should().Be(field, response.Message);
        }

        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(0);
    }

    [Fact]
    public async Task DoiKhuVuc_GiuTangCu_BiTuChoiDuoiOTang_ChonTangMoi_ThiDoiDuoc_KhongQuaCongKhongPhatSuKien()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var zone2 = _rig.SeedZone(1, "KV2", "Khu 2");
        var floor2 = _rig.SeedFloor(1, zone2, "T2", "Tang 2");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Blocked, "không được gọi");

        var keepOldFloor = await _rig.Request(RoomServiceRig.Dept1, gate).Service.Edit(RoomServiceRig.Edit(room, zone2, floorA, typeA, "101", 1, true));
        keepOldFloor.Status.Should().BeFalse();
        keepOldFloor.Field.Should().Be("FloorId", "đổi Khu vực thì Tầng phải chọn lại (R-02-05-5)");
        _rig.Rows($"SELECT ZoneId, FloorId FROM \"Room\" WHERE Id = {room}").Should().Equal([$"{zoneA}|{floorA}"]);

        var moved = _rig.Request(RoomServiceRig.Dept1, gate);
        (await moved.Service.Edit(RoomServiceRig.Edit(room, zone2, floor2, typeA, "101", 1, true))).Status.Should().BeTrue();
        _rig.Rows($"SELECT ZoneId, FloorId, IFNULL(UpdatedUser, '') FROM \"Room\" WHERE Id = {room}").Should().Equal([$"{zone2}|{floor2}|{RoomServiceRig.ActorId}"]);
        gate.Calls.Should().BeEmpty("đổi khu vực / tầng KHÔNG đi qua GATE-08 (R-02-05-9)");
        moved.Events.Events.Should().BeEmpty("đổi khu vực / tầng KHÔNG phát EV-31 (R-02-05-18)");
    }

    [Fact]
    public async Task BatLai_ChaNgungSuDung_BiTuChoiDuoiOTrangThai_DungLaiChaThiBatDuoc_PhatSU_DUNG_LAI_KhongQuaCong()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zoneA, floorA, typeA, "101", active: false);
        _rig.Execute($"UPDATE \"Zone\" SET Status = 0 WHERE Id = {zoneA}");
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Blocked, "không được gọi");

        var refused = await _rig.Request(RoomServiceRig.Dept1, gate).Service.Edit(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "101", 1, true));
        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("Status");
        refused.Message.Should().Be("Hãy dùng lại khu vực KVA trước");

        _rig.Execute($"UPDATE \"Zone\" SET Status = 1 WHERE Id = {zoneA}");
        var ok = _rig.Request(RoomServiceRig.Dept1, gate);
        (await ok.Service.Edit(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "101", 1, true))).Status.Should().BeTrue();
        _rig.Count($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Be(1);
        ok.Events.Events.Select(e => e.ChangeType).Should().Equal("SU_DUNG_LAI");
        gate.Calls.Should().BeEmpty("bật lại KHÔNG qua GATE-08 (R-02-05-12)");
    }
}
