using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// Phòng — các lệnh làm GIẢM phòng bán lấy khoá tồn TRƯỚC cổng GATE-08 (đề bài «tồn phòng» 2026-12-26; R-02-05-10, R-02-05-14, R-02-05-37, R-02-06-12): Sửa (đổi loại / ngừng sử dụng), Xoá phòng đang Sử dụng, hàng loạt Đổi loại / Ngừng sử dụng
/// (cổng chạy LẠI cho từng phòng trong giao dịch của phòng đó). Khoá giả <c>RecordingRoomStockLock</c> và cổng giả cùng ghi MỘT nhật ký ⇒ chứng minh THỨ TỰ và việc đang ở TRONG giao dịch.
/// </summary>
public sealed class RoomStockLockTests : IDisposable
{
    private const string SupplyBlocked = "Loại phòng Loai A không còn đủ phòng cho các đơn đã đặt: thiếu 1 phòng từ ngày 28/12/2026";

    private readonly RoomServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private (RoomRequest Request, ScriptedRoomChangeGate Gate) Setup(Func<IReadOnlyCollection<int>, ERoomChangeKind, RoomGateResult>? handler = null)
    {
        var gate = new ScriptedRoomChangeGate(handler ?? ((_, _) => RoomGateResult.AllValid())) { Journal = _rig.Journal };
        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        gate.InTransaction = () => request.Db.Database.CurrentTransaction is not null;
        return (request, gate);
    }

    private static RoomGateResult Block(IEnumerable<int> ids, string message) => new(ids.Select(id => new RoomGateItem(id, ERoomGateVerdict.Blocked, message)));

    // ───────────────────────── Sửa ─────────────────────────

    [Fact]
    public async Task Sua_DoiLoai_KhoaTonVaKhoaHangPhongTruocCong_CaHaiTrongGiaoDich()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, gate) = Setup();

        var response = await request.EditStamped(RoomServiceRig.Edit(room, zone, floor, type2, "101", 1, true));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Journal.Should().Equal([$"lock:{room}:tx=True", $"gate:ChangeRoomType:{room}"], "khoá TRƯỚC cổng, cả hai TRONG giao dịch ghi");
        gate.TransactionStates.Should().Equal([true]);
    }

    [Fact]
    public async Task Sua_NgungSuDung_KhoaTruocCong_VaVuaDoiLoaiVuaNgung_MotKhoaHaiLanCong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var other = _rig.SeedRoom(1, zone, floor, type, "102");
        var (request, _) = Setup();

        (await request.EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 1, false))).Status.Should().BeTrue();
        _rig.Journal.Should().Equal([$"lock:{room}:tx=True", $"gate:Deactivate:{room}"]);

        _rig.Journal.Clear();
        var (second, _) = Setup();
        (await second.EditStamped(RoomServiceRig.Edit(other, zone, floor, type2, "102", 1, false))).Status.Should().BeTrue();
        _rig.Journal.Should().Equal([$"lock:{other}:tx=True", $"gate:ChangeRoomType:{other}", $"gate:Deactivate:{other}"], "đổi loại + ngừng cùng lúc: MỘT lần khoá, hai lần cổng");
    }

    [Fact]
    public async Task Sua_ChiDoiThuTuHoacBatLai_KhongKhoa_KhongCong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var active = _rig.SeedRoom(1, zone, floor, type, "101");
        var stopped = _rig.SeedRoom(1, zone, floor, type, "102", active: false);
        var (request, gate) = Setup();

        (await request.EditStamped(RoomServiceRig.Edit(active, zone, floor, type, "101", 7, true))).Status.Should().BeTrue("chỉ đổi Thứ tự");
        (await request.EditStamped(RoomServiceRig.Edit(stopped, zone, floor, type, "102", 1, true))).Status.Should().BeTrue("bật lại");

        request.Locks.Calls.Should().BeEmpty("không làm giảm phòng bán ⇒ không khoá");
        gate.Calls.Should().BeEmpty();
        _rig.Journal.Should().BeEmpty();
    }

    [Fact]
    public async Task Sua_ChoKhoaQuaHan_ErrBusy_KhongGhi_KhongGoiCong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, gate) = Setup();
        request.Locks.Timeout = true;

        var response = await request.EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 1, false));

        (response.Status, response.Message).Should().Be((false, ReservationRules.MsgBusy));
        _rig.Rows($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Equal(["1"], "giao dịch huỷ — không ngừng");
        gate.Calls.Should().BeEmpty("chưa có khoá thì chưa đọc để kiểm");
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task Sua_GiaoDichBiCsdlHuyKhiLayKhoa_NhuBeTac_GhiCungLuc()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, _) = Setup();
        request.Locks.AbortNext = true;

        var response = await request.EditStamped(RoomServiceRig.Edit(room, zone, floor, type, "101", 1, false));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Rows($"SELECT Status FROM \"Room\" WHERE Id = {room}").Should().Equal("1");
    }

    // ───────────────────────── Xoá ─────────────────────────

    [Fact]
    public async Task Xoa_PhongDangDung_KhoaDauGiaoDich_CongKiemTonSauKhiDemThamChieuBang0_ChoQuaThiXoa()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, gate) = Setup();

        var response = await request.Service.Delete(room);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Journal.Should().Equal([$"lock:{room}:tx=True", $"gate:Deactivate:{room}"]);
        gate.TransactionStates.Should().Equal([true]);
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(0);
        request.Events.Events.Select(e => e.ChangeType).Should().Equal(["XOA_PHONG"]);
    }

    [Fact]
    public async Task Xoa_PhongDangDung_CongChanVeTon_ConBanGhi_DungCauCuaCong_KhongSuKien()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, _) = Setup((ids, _) => Block(ids, SupplyBlocked));

        var response = await request.Service.Delete(room);

        (response.Status, response.Message).Should().Be((false, SupplyBlocked));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1, "bị chặn ⇒ còn bản ghi");
        request.Events.Events.Should().BeEmpty("không phát XOA_PHONG");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "không ghi nhật ký xoá");
    }

    [Fact]
    public async Task Xoa_CongKhongTraDuoc_ChanFailClosed_ConBanGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, _) = Setup((_, _) => throw new InvalidOperationException("MOD-06 down"));

        var response = await request.Service.Delete(room);

        (response.Status, response.Message).Should().Be((false, "Không kiểm tra được phòng này; hãy thử lại"));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1);
    }

    [Fact]
    public async Task Xoa_PhongDaNgung_KhongKhoa_KhongCong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101", active: false);
        var (request, gate) = Setup((ids, _) => Block(ids, SupplyBlocked));

        var response = await request.Service.Delete(room);

        response.Status.Should().BeTrue("phòng đã Ngừng không còn trong số phòng bán ⇒ không kiểm tồn, cổng Chặn cũng không cản");
        request.Locks.Calls.Should().BeEmpty();
        gate.Calls.Should().BeEmpty();
        request.Events.Events.Should().BeEmpty("phòng đã Ngừng đã phát NGUNG_SU_DUNG — không phát XOA_PHONG");
    }

    [Fact]
    public async Task Xoa_ConThamChieu_ChanTruocCong_CongKhongDuocGoi_NhungKhoaDaLay()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        _rig.SeedBlock(1, room);   // một khoá phòng tham chiếu
        var (request, gate) = Setup();

        var response = await request.Service.Delete(room);

        response.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Journal.Should().Equal([$"lock:{room}:tx=True"], "khoá lấy ở ĐẦU giao dịch; còn tham chiếu thì dừng trước cổng");
        gate.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Xoa_ChoKhoaQuaHan_ErrBusy_ConBanGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, gate) = Setup();
        request.Locks.Timeout = true;

        var response = await request.Service.Delete(room);

        (response.Status, response.Message).Should().Be((false, ReservationRules.MsgBusy));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1);
        gate.Calls.Should().BeEmpty();
    }

    // ───────────────────────── Hàng loạt: cổng chạy LẠI cho từng phòng trong giao dịch của nó ─────────────────────────

    [Fact]
    public async Task NgungSuDungHangLoat_CongChanOBuocTungPhong_GateBlocked_PhongKhacVanXong_KhoaTungPhongTruocCong()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var r3 = _rig.SeedRoom(1, zone, floor, type, "103");
        // Bước kiểm cả tập (3 phòng) cho qua; bước từng phòng chặn riêng r2 — tồn đổi giữa hai bước.
        var (request, gate) = Setup((ids, _) => ids.Count == 1 && ids.Contains(r2) ? Block(ids, SupplyBlocked) : RoomGateResult.AllValid());

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r1, r2, r3] });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3]);
        result.Data.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r2, Code = "GATE_BLOCKED", Message = SupplyBlocked });
        _rig.Rows("SELECT Id, Status FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|0", $"{r2}|1", $"{r3}|0");
        gate.TransactionStates.Skip(1).Should().OnlyContain(inside => inside, "mọi lần chạy lại cổng cho từng phòng đều TRONG giao dịch của phòng đó");
        _rig.Journal.Should().Equal([$"gate:Deactivate:{r1},{r2},{r3}", $"lock:{r1}:tx=True", $"gate:Deactivate:{r1}", $"lock:{r2}:tx=True", $"gate:Deactivate:{r2}", $"lock:{r3}:tx=True", $"gate:Deactivate:{r3}"],
            "cả tập một lần (ngoài giao dịch), rồi MỖI phòng: khoá → cổng → ghi");
        request.Events.Events.Select(e => e.RoomId).Should().BeEquivalentTo([r1, r3], "không phát sự kiện cho phòng bị chặn");
    }

    [Fact]
    public async Task DoiLoaiHangLoat_CongChanOBuocTungPhong_GateBlocked_PhongKhacVanDoi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var (request, _) = Setup((ids, _) => ids.Count == 1 && ids.Contains(r1) ? Block(ids, SupplyBlocked) : RoomGateResult.AllValid());

        var result = await request.Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1, r2], RoomTypeId = type2 });

        result.Data!.SuccessIds.Should().Equal(r2);
        result.Data.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "GATE_BLOCKED" && f.Message == SupplyBlocked);
        _rig.Rows("SELECT Id, RoomTypeId FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|{type}", $"{r2}|{type2}");
        request.Locks.Calls.Select(c => c.Single()).Should().Equal([r1, r2], "mỗi phòng một lần khoá, kể cả phòng sau đó bị cổng chặn");
    }

    [Fact]
    public async Task HangLoat_CongHongOBuocTungPhong_GateUnavailable_PhongBiChanKhongGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var (request, _) = Setup((ids, _) => ids.Count == 1 && ids.Contains(r1) ? throw new InvalidOperationException("MOD-06 down") : RoomGateResult.AllValid());

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r1, r2] });

        result.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "GATE_UNAVAILABLE");
        result.Data.SuccessIds.Should().Equal(r2);
        _rig.Rows("SELECT Id, Status FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|1", $"{r2}|0");
    }

    [Fact]
    public async Task HangLoat_ChoKhoaQuaHanMotPhong_DongLoiErrBusy_PhongKhacChayTiep()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var r3 = _rig.SeedRoom(1, zone, floor, type, "103");
        var (request, _) = Setup();
        request.Locks.TimeoutOnRoom = r2;

        var stop = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r1, r2] });
        var change = await request.Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r2, r3], RoomTypeId = type2 });

        stop.Data!.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r2, Code = "ERR-BUSY", Message = ReservationRules.MsgBusy });
        stop.Data.SuccessIds.Should().Equal(r1);
        change.Data!.Failed.Should().ContainSingle(f => f.Id == r2 && f.Code == "ERR-BUSY" && f.Message == ReservationRules.MsgBusy);
        change.Data.SuccessIds.Should().Equal(r3);
        _rig.Rows("SELECT Id, Status, RoomTypeId FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|0|{type}", $"{r2}|1|{type}", $"{r3}|1|{type2}");
    }

    // ───────────────────────── Giao dịch bị CSDL huỷ khi lấy khoá (xử như bế tắc) ─────────────────────────

    [Fact]
    public async Task Xoa_GiaoDichBiCsdlHuyKhiLayKhoa_NhuBeTac_GhiCungLuc_ConBanGhi()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zone, floor, type, "101");
        var (request, gate) = Setup();
        request.Locks.AbortNext = true;

        var response = await request.Service.Delete(room);

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(1, "giao dịch huỷ — còn bản ghi");
        gate.Calls.Should().BeEmpty();
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task HangLoat_GiaoDichBiCsdlHuyKhiLayKhoa_DongConcurrentWrite_PhongKhacChayTiep()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var r1 = _rig.SeedRoom(1, zone, floor, type, "101");
        var r2 = _rig.SeedRoom(1, zone, floor, type, "102");
        var r3 = _rig.SeedRoom(1, zone, floor, type, "103");
        var (request, _) = Setup();

        request.Locks.AbortNext = true;   // dòng ĐẦU (r1) của lô Ngừng sử dụng bị huỷ
        var stop = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r1, r2] });
        request.Locks.AbortNext = true;   // dòng ĐẦU (r2 — còn Sử dụng) của lô Đổi loại bị huỷ
        var change = await request.Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1, r3], RoomTypeId = type2 });

        stop.Data!.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r1, Code = "CONCURRENT_WRITE", Message = ResponseMessages.ConcurrentWrite });
        stop.Data.SuccessIds.Should().Equal(r2);
        change.Data!.Failed.Should().ContainSingle(f => f.Id == r1 && f.Code == "CONCURRENT_WRITE" && f.Message == ResponseMessages.ConcurrentWrite);
        change.Data.SuccessIds.Should().Equal(r3);
        _rig.Rows("SELECT Id, Status, RoomTypeId FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|1|{type}", $"{r2}|0|{type}", $"{r3}|1|{type2}");
    }
}
