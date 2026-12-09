using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (e) GATE-08 + EV-31 của Phòng (R-02-05-10/11/16/17/18; A-90 mục 4 / 7): cổng Chặn ⇒ KHÔNG ghi, không sự kiện; Cảnh báo ⇒ chỉ ghi khi <c>ConfirmWarnings</c>; cổng hỏng ⇒ coi là Chặn; cổng chỉ chạy khi ĐỔI LOẠI / TẮT Trạng thái;
/// xem trước <c>CheckGate</c> không ghi gì; EV-31 phát đúng loại, đúng THỨ TỰ (<c>DOI_LOAI_PHONG</c> rồi <c>NGUNG_SU_DUNG</c> / <c>SU_DUNG_LAI</c>), <c>BatchId</c> trống, không phát khi chỉ đổi mã / thứ tự / khu vực.
/// </summary>
public sealed class RoomGateAndEventTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DoiLoai_CongChan_KhongGhi_CongCanhBao_ChiGhiKhiXacNhan_CongHongThanhChan_MotLanGoiChoTapPhong()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");

        var block = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Blocked, "Phòng đang Checkin");
        var blocked = _rig.Request(RoomServiceRig.Dept1, block);
        var res = await blocked.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, true, confirm: true));
        res.Status.Should().BeFalse("cổng Chặn thì KHÔNG ghi dù đã xác nhận");
        (res.Message, res.Field).Should().Be(("Phòng đang Checkin", "RoomTypeId"));
        _rig.Count($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {room}").Should().Be(typeA);
        blocked.Events.Events.Should().BeEmpty("thao tác bị GATE-08 chặn ⇒ không phát EV-31 (R-02-05-18)");
        var call = block.Calls.Should().ContainSingle().Subject;
        call.Kind.Should().Be(ERoomChangeKind.ChangeRoomType);
        call.RoomIds.Should().Equal(room);

        var warn = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Warning, "Đơn BK01 giữ phòng 01/12-03/12");
        foreach (bool? confirm in new bool?[] { null, false })
        {
            var unconfirmed = _rig.Request(RoomServiceRig.Dept1, warn);
            var refused = await unconfirmed.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, true, confirm));
            refused.Status.Should().BeFalse("cảnh báo mà người dùng chưa xác nhận ⇒ KHÔNG ghi (R-02-05-11)");
            refused.Field.Should().Be("ConfirmWarnings");
            refused.Message.Should().Contain("BK01");
            unconfirmed.Events.Events.Should().BeEmpty();
        }

        _rig.Count($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {room}").Should().Be(typeA);

        var confirmed = _rig.Request(RoomServiceRig.Dept1, warn);
        (await confirmed.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, true, confirm: true))).Status.Should().BeTrue();
        _rig.Count($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {room}").Should().Be(type2);
        confirmed.Events.Events.Select(e => e.ChangeType).Should().Equal("DOI_LOAI_PHONG");

        var broken = new ScriptedRoomChangeGate((_, _) => throw new InvalidOperationException("MOD-06 không trả lời"));
        var down = _rig.Request(RoomServiceRig.Dept1, broken);
        var refusedDown = await down.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, status: false, confirm: true));
        refusedDown.Status.Should().BeFalse("cổng không trả được ⇒ tính là Chặn (R-02-05-10)");
        refusedDown.Message.Should().Be("Không kiểm tra được phòng này; hãy thử lại");
        refusedDown.Field.Should().Be("Status");
        _rig.Count($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Be(1);
        down.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task DoiMaThuTuKhuVuc_KhongQuaCong_VaKhongPhatSuKien_NhungGhiNhatKy()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Blocked, "không được gọi");

        var before = _rig.Count("SELECT COUNT(*) FROM \"Log\"");   // 6 dòng của lần Thêm
        var lastLogId = _rig.Count("SELECT IFNULL(MAX(Id), 0) FROM \"Log\"");
        var oldOrder = _rig.Rows($"SELECT \"Order\" FROM \"Room\" WHERE Id = {room}").Single();
        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        (await request.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "101B", 7, true))).Status.Should().BeTrue();
        gate.Calls.Should().BeEmpty("chỉ đổi Mã / Thứ tự ⇒ không qua GATE-08");
        request.Events.Events.Should().BeEmpty("chỉ đổi Mã / Thứ tự ⇒ không phát EV-31 (R-02-05-18)");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(before + 2, "MỘT dòng nhật ký mỗi trường đổi (Mã, Thứ tự — A-67)");
        // Nội dung từng dòng: đúng chuỗi Action «cũ → mới» và ObjectId = Id phòng (A-140 C5, A-145).
        _rig.Rows($"SELECT ObjectId, Action FROM \"Log\" WHERE Id > {lastLogId} ORDER BY Id").Should().Equal(
            $"{room}|Mã: '101' → '101B'",
            $"{room}|Thứ tự: {oldOrder} → 7");

        var nothing = _rig.Request(RoomServiceRig.Dept1, gate);
        (await nothing.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "101B", 7, true))).Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(before + 2, "không trường nào đổi ⇒ không ghi nhật ký");
    }

    [Fact]
    public async Task SuKienEV31_DungLoaiVaThuTu_BatchIdTrong_XoaPhongDaNgungKhongPhat()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");

        var add = _rig.Request(RoomServiceRig.Dept1);
        var created = await add.Service.Create(RoomServiceRig.NewRoom(zoneA, floorA, typeA, "101"));
        created.Status.Should().BeTrue(created.Message + add.Errors);
        var room = created.Data!.Id;
        var added = add.Events.Events.Should().ContainSingle().Subject;
        (added.ChangeType, added.RoomId, added.RoomTypeId, added.OldRoomTypeId, added.BatchId, added.HotelId).Should().Be(("THEM_PHONG", room, typeA, (int?)null, (int?)null, 1));
        _rig.Rows($"SELECT HousekeepingStatus, Status FROM \"Room\" WHERE Id = {room}").Should().Equal("0|1");

        var both = _rig.Request(RoomServiceRig.Dept1);
        (await both.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, status: false))).Status.Should().BeTrue();
        both.Events.Events.Select(e => (e.ChangeType, e.RoomTypeId, e.OldRoomTypeId)).Should().Equal(
            [("DOI_LOAI_PHONG", type2, (int?)typeA), ("NGUNG_SU_DUNG", type2, (int?)null)],
            "một lần Lưu vừa đổi loại vừa tắt: DOI_LOAI_PHONG rồi NGUNG_SU_DUNG, cùng RoomTypeId hiện tại (R-02-05-17)");

        var again = _rig.Request(RoomServiceRig.Dept1);
        (await again.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, type2, "101", 1, status: true))).Status.Should().BeTrue();
        again.Events.Events.Select(e => e.ChangeType).Should().Equal("SU_DUNG_LAI");

        var active = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var removeActive = _rig.Request(RoomServiceRig.Dept1);
        (await removeActive.Service.Delete(active)).Status.Should().BeTrue();
        var deleted = removeActive.Events.Events.Should().ContainSingle().Subject;
        (deleted.ChangeType, deleted.RoomId, deleted.OldCode).Should().Be(("XOA_PHONG", active, "102"));

        var stopped = _rig.SeedRoom(1, zoneA, floorA, typeA, "103", active: false);
        var removeStopped = _rig.Request(RoomServiceRig.Dept1);
        (await removeStopped.Service.Delete(stopped)).Status.Should().BeTrue();
        removeStopped.Events.Events.Should().BeEmpty("xoá thật phòng đã Ngừng sử dụng ⇒ không phát (R-02-05-18)");
    }

    [Fact]
    public async Task CheckGate_XemTruoc_KhongGhi_TungPhong_ChayMotLan_ThieuThamSoBiTuChoi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var gate = new ScriptedRoomChangeGate((ids, _) => new RoomGateResult([new RoomGateItem(r2, ERoomGateVerdict.Warning, "Đơn BK02")]));

        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        var preview = await request.Service.CheckGate(new RoomGateCheckCommand { RoomIds = [r2, r1, r1], Kind = ERoomChangeKind.Deactivate });
        preview.Status.Should().BeTrue(preview.Message);
        preview.Data!.Select(x => (x.Code, x.Verdict, x.Message)).Should().Equal([("101", ERoomGateVerdict.Valid, ""), ("102", ERoomGateVerdict.Warning, "Đơn BK02")], "mọi phòng yêu cầu, sắp theo mã; phòng cổng không nêu = Hợp lệ");
        gate.Calls.Should().ContainSingle("cổng chạy MỘT lần cho cả tập (R-02-05-36)").Which.RoomIds.Should().BeEquivalentTo([r1, r2]);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(12, "chỉ 12 dòng nhật ký của hai lần Thêm phòng (6 trường mỗi phòng); xem trước KHÔNG ghi thêm");
        request.Events.Events.Should().BeEmpty();

        (await _rig.Request(RoomServiceRig.Dept1).Service.CheckGate(new RoomGateCheckCommand { RoomIds = [], Kind = ERoomChangeKind.Deactivate })).Status.Should().BeFalse();
        (await _rig.Request(RoomServiceRig.Dept1).Service.CheckGate(new RoomGateCheckCommand { RoomIds = [r1], Kind = null })).Status.Should().BeFalse();
    }

    [Fact]
    public async Task CongTraNull_ThanhChanGATE_UNAVAILABLE_SuaHangLoatVaXemTruocDeuChan_KhongGhiKhongSuKien()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var nullGate = new ScriptedRoomChangeGate((_, _) => null!);   // bên đăng ký «trả được» nhưng không có kết quả ⇒ cũng là vướng mức chặn (R-02-05-10)

        var edit = _rig.Request(RoomServiceRig.Dept1, nullGate);
        var refused = await edit.EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "101", 1, status: false, confirm: true));
        (refused.Status, refused.Field, refused.Message).Should().Be((false, "Status", "Không kiểm tra được phòng này; hãy thử lại"));
        _rig.Count($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Be(1, "không ghi");
        edit.Events.Events.Should().BeEmpty();

        var batch = await _rig.Request(RoomServiceRig.Dept1, nullGate).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [room] });
        batch.Data!.Failed.Should().ContainSingle(f => f.Id == room && f.Code == "GATE_UNAVAILABLE" && f.Message == "Không kiểm tra được phòng này; hãy thử lại");
        _rig.Count($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Be(1);

        var preview = await _rig.Request(RoomServiceRig.Dept1, nullGate).Service.CheckGate(new RoomGateCheckCommand { RoomIds = [room], Kind = ERoomChangeKind.Deactivate });
        preview.Data!.Select(x => (x.Verdict, x.Message)).Should().Equal([(ERoomGateVerdict.Blocked, "Không kiểm tra được phòng này; hãy thử lại")]);
    }

    [Fact]
    public async Task CheckGate_KindNgoaiEnum_BiTuChoiDuoiOKind_KhongDuaChoCong()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Valid, "");

        foreach (var kind in new[] { (ERoomChangeKind)2, (ERoomChangeKind)7, (ERoomChangeKind)(-1) })
        {
            var response = await _rig.Request(RoomServiceRig.Dept1, gate).Service.CheckGate(new RoomGateCheckCommand { RoomIds = [room], Kind = kind });
            (response.Status, response.Field, response.Message).Should().Be((false, "Kind", "Loại thay đổi không hợp lệ"), $"Kind = {(int)kind} nằm ngoài {{0, 1}}");
        }

        gate.Calls.Should().BeEmpty("giá trị ngoài enum KHÔNG được đưa cho cổng");
        (await _rig.Request(RoomServiceRig.Dept1, gate).Service.CheckGate(new RoomGateCheckCommand { RoomIds = [room], Kind = ERoomChangeKind.Deactivate })).Status.Should().BeTrue();
        gate.Calls.Should().ContainSingle("giá trị hợp lệ vẫn qua cổng");
    }
}
