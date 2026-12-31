using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Khoá phòng — K78 / K79 / khoá hàng loạt làm GIẢM phòng bán nên lấy khoá tồn + khoá hàng phòng ĐẦU giao dịch ghi rồi chạy GATE-08 TRONG giao dịch, đúng MỘT lần (F-02-06 R-02-06-12 / 13 / 26, đề bài «tồn phòng» 2026-12-26):
/// Chặn ⇒ không có <c>RoomBlock</c>, không sự kiện, không lưu theo <c>RequestId</c>; ghi chú thiếu tồn nằm trong <c>Warnings</c> SAU các dòng đơn; chờ khoá quá hạn ⇒ <c>ERR-BUSY</c> không lưu theo <c>RequestId</c> (gửi lại vẫn chạy).
/// Đóng khoá làm TĂNG phòng bán ⇒ không khoá.
/// </summary>
public sealed class RoomBlockStockLockTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;
    private static readonly DateTime Plus2 = new(2026, 11, 25);
    private const string Note = "Sau khi khoá, loại phòng Loai A thiếu 1 phòng từ ngày 25/11/2026 cho các đơn đã đặt";

    private readonly RoomBlockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static CreateRoomBlockCommand Cmd(int room, string requestId, ERoomBlockType? type = ERoomBlockType.OutOfOrder, string reason = "Hong dieu hoa")
        => new() { RoomId = room, Type = type, Reason = reason, StartDate = Today, PlannedEndDate = type == ERoomBlockType.OutOfOrder ? Plus2 : null, RequestId = requestId };

    private static ExtendRoomBlockCommand Extend(int id, DateTime newEnd, string requestId) => new() { Id = id, Reason = "Cho linh kien", NewPlannedEndDate = newEnd, RequestId = requestId };

    private (RoomBlockRequest Request, ScriptedBlockGate Gate) Setup(Func<IReadOnlyCollection<int>, DateTime, DateTime?, RoomBlockGateResult?>? handler = null)
    {
        var gate = new ScriptedBlockGate(handler ?? ((_, _, _) => RoomBlockGateResult.AllValid())) { Journal = _rig.Base.Journal };
        var request = _rig.Request(RoomBlockRig.Dept1, gate);
        gate.InTransaction = () => request.Db.Database.CurrentTransaction is not null;
        return (request, gate);
    }

    private static RoomBlockGateResult Item(IEnumerable<int> ids, ERoomGateVerdict verdict, string? message, IReadOnlyList<RoomBlockOrderWarning>? orders = null, IReadOnlyList<string>? notes = null)
        => new(ids.Select(id => new RoomBlockGateItem(id, verdict, message, orders, notes)));

    // ───────────────────────── Khoá phòng (K78) ─────────────────────────

    [Fact]
    public async Task Khoa_KhoaTonVaHangPhongTruocCong_CongTrongGiaoDich_DungMotLan()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, gate) = Setup();

        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Journal.Should().Equal([$"lock:{room}:tx=True", $"gate:Block:{room}"], "khoá TRƯỚC cổng, cả hai TRONG giao dịch ghi; cổng đúng MỘT lần");
        gate.TransactionStates.Should().Equal([true]);
        request.Locks.Calls.Should().ContainSingle().Which.Should().Equal(room);
        _rig.BlockCount(room).Should().Be(1);
    }

    [Fact]
    public async Task Khoa_CongChan_KhongCoRoomBlock_KhongSuKien_KhongLuuRequestId_ChoGuiLaiVanChay()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var blocking = true;
        var (request, _) = Setup((ids, _, _) => blocking ? Item(ids, ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-1)") : RoomBlockGateResult.AllValid());

        var blocked = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        (blocked.Status, blocked.Message).Should().Be((false, "Phòng 101 đang có khách (đơn BK-1)"));
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L), "không ghi khoá, không lưu theo RequestId");
        request.Events.Events.Should().BeEmpty();
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateRoomBlock:%'").Should().Be(0);

        blocking = false;
        var again = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));
        again.Status.Should().BeTrue("RequestId chưa được lưu ⇒ lệnh gửi lại chạy bình thường (không phát lại kết quả Chặn)");
        again.Data!.IsDuplicate.Should().BeFalse();
    }

    [Fact]
    public async Task Khoa_CongCanhBaoKemGhiChuTon_VanGhi_WarningsDonTruocGhiChuSau_ChiCoMessage()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var order = new RoomBlockOrderWarning("BK-9", Today, Plus2, "Phòng 101 có đơn BK-9 từ 2026-11-23 đến 2026-11-25 trùng với thời gian khoá");
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Warning, null, [order], [Note]));

        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.BlockCount(room).Should().Be(1, "thiếu tồn chỉ là Cảnh báo — phòng hỏng thật vẫn phải khoá được");
        response.Data!.Warnings.Should().HaveCount(2);
        response.Data.Warnings[0].ReservationCode.Should().Be("BK-9");
        (response.Data.Warnings[1].ReservationCode, response.Data.Warnings[1].FromDate, response.Data.Warnings[1].ToDate, response.Data.Warnings[1].Message).Should().Be(("", (DateTime?)null, (DateTime?)null, Note), "ghi chú thiếu tồn: dòng chỉ có Message, đặt SAU các dòng đơn");
    }

    [Fact]
    public async Task Khoa_ChiCoGhiChuTon_KhongChenCauMacDinhVeDonTrung()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Warning, null, null, [Note]));

        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        response.Data!.Warnings.Select(w => w.Message).Should().Equal([Note], "phòng này không có đơn trùng ⇒ không thêm câu «Phòng có đơn đặt phòng trùng khoảng ngày khoá»");
    }

    [Fact]
    public async Task Khoa_ChoKhoaQuaHan_ErrBusy_KhongGhi_KhongLuuRequestId_GuiLaiCungRequestIdVanChay()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, gate) = Setup();
        request.Locks.Timeout = true;

        var busy = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        (busy.Status, busy.Message, busy.Data!.ResultCode).Should().Be((false, ReservationRules.MsgBusy, "ERR-BUSY"));
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L), "ERR-BUSY không lưu theo RequestId (R-02-06-26)");
        gate.Calls.Should().BeEmpty("chưa có khoá thì chưa đọc để kiểm");

        request.Locks.Timeout = false;
        var again = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));
        again.Status.Should().BeTrue("gửi lại cùng RequestId vẫn chạy");
        again.Data!.IsDuplicate.Should().BeFalse();
        _rig.BlockCount(room).Should().Be(1);
    }

    [Fact]
    public async Task Khoa_GiaoDichBiCsdlHuyKhiLayKhoa_NhuBeTac_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, _) = Setup();
        request.Locks.AbortNext = true;

        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-1"));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L));
    }

    // ───────────────────────── Gia hạn (K79) ─────────────────────────

    [Fact]
    public async Task GiaHan_KhoaTruocCong_DocLaiKhoaCuRoiCongTrongGiaoDich_DungMotLan()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, gate) = Setup();

        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-X"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Journal.Should().Equal([$"lock:{room}:tx=True", $"gate:Block:{room}"]);
        gate.TransactionStates.Should().Equal([true]);
        _rig.BlockCount(room).Should().Be(2, "khoá cũ đóng + khoá mới");
    }

    [Fact]
    public async Task GiaHan_CongChan_KhoaCuConMo_KhongKhoaMoi_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Blocked, "Phòng 101 đang có khách (đơn BK-2)"));

        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-X"));

        (response.Status, response.Message).Should().Be((false, "Phòng 101 đang có khách (đơn BK-2)"));
        _rig.Base.Rows($"SELECT Id, ActualEndDate FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|"], "khoá cũ giữ nguyên (chưa đóng), không có khoá mới");
        _rig.RequestCount().Should().Be(0);
        request.Events.Events.Should().BeEmpty();
    }

    [Fact]
    public async Task GiaHan_CanhBaoGhiChuTon_NamTrongWarnings_SauCacDongDon()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Warning, null, [new RoomBlockOrderWarning("BK-3", Plus2, Plus2.AddDays(1))], [Note]));

        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-X"));

        response.Data!.Warnings.Select(w => (w.ReservationCode, w.Message == Note)).Should().Equal([("BK-3", false), ("", true)]);
    }

    [Fact]
    public async Task GiaHan_ChoKhoaQuaHan_ErrBusy_KhoaCuNguyenVen_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, _) = Setup();
        request.Locks.Timeout = true;

        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-X"));

        (response.Status, response.Message, response.Data!.ResultCode).Should().Be((false, ReservationRules.MsgBusy, "ERR-BUSY"));
        _rig.Base.Rows($"SELECT Id, ActualEndDate FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|"]);
        _rig.RequestCount().Should().Be(0);
    }

    // ───────────────────────── Đóng khoá (K80): làm TĂNG phòng bán ⇒ không khoá ─────────────────────────

    [Fact]
    public async Task DongKhoa_KhongKhoa_KhongCong()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var id = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, gate) = Setup();

        var response = await request.Service.CloseRoomBlock(new CloseRoomBlockCommand { Id = id });

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Locks.Calls.Should().BeEmpty();
        gate.Calls.Should().BeEmpty();
    }

    // ───────────────────────── Khoá hàng loạt: cổng chạy LẠI cho từng phòng trong giao dịch của nó ─────────────────────────

    [Fact]
    public async Task HangLoat_MoiPhongKhoaTruocCongTrongGiaoDich_PhongBiCongChanOBuocTungPhong_GateBlocked_PhongKhacVanKhoa()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var r3 = _rig.SeedSiblingRoom(1, r1, "103");
        // Bước kiểm cả tập cho qua; bước từng phòng chặn riêng r2 (tồn đổi giữa hai bước).
        var (request, _) = Setup((ids, _, _) => ids.Count == 1 && ids.Contains(r2) ? Item(ids, ERoomGateVerdict.Blocked, "Phòng 102 đang có khách (đơn BK-4)") : RoomBlockGateResult.AllValid());

        var result = await request.Service.BatchCreateAsync(new RoomBlockBatchCreateRequest { SelectedIds = [r1, r2, r3], Type = ERoomBlockType.OutOfOrder, Reason = "Sua chua", StartDate = Today, PlannedEndDate = Plus2 });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3]);
        result.Data.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r2, Code = "GATE_BLOCKED", Message = "Phòng 102 đang có khách (đơn BK-4)" });
        (_rig.BlockCount(r1), _rig.BlockCount(r2), _rig.BlockCount(r3)).Should().Be((1L, 0L, 1L));
        _rig.Base.Journal.Should().Equal([$"gate:Block:{r1},{r2},{r3}", $"lock:{r1}:tx=True", $"gate:Block:{r1}", $"lock:{r2}:tx=True", $"gate:Block:{r2}", $"lock:{r3}:tx=True", $"gate:Block:{r3}"],
            "cả tập một lần, rồi MỖI phòng: khoá → cổng → ghi");
        request.Events.Events.Select(e => e.RoomId).Should().BeEquivalentTo([r1, r3], "không phát EV-21 cho phòng bị chặn");
    }

    [Fact]
    public async Task HangLoat_CanhBaoGhiChuTon_VanGhi_ChoKhoaQuaHanMotPhong_DongErrBusy_PhongKhacChayTiep()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Warning, null, null, [Note]));
        request.Locks.TimeoutOnRoom = r1;

        var result = await request.Service.BatchCreateAsync(new RoomBlockBatchCreateRequest { SelectedIds = [r1, r2], Type = ERoomBlockType.OutOfOrder, Reason = "Sua chua", StartDate = Today, PlannedEndDate = Plus2 });

        result.Data!.SuccessIds.Should().Equal([r2], "cảnh báo thiếu tồn chỉ log — vẫn ghi");
        result.Data.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r1, Code = "ERR-BUSY", Message = ReservationRules.MsgBusy });
        (_rig.BlockCount(r1), _rig.BlockCount(r2)).Should().Be((0L, 1L));
    }

    // ───────────────────────── Ngày hệ thống đổi trong lúc chờ khoá (LockAsync trả ngày dưới khoá) ─────────────────────────

    private static RoomBlockBatchCreateRequest Batch(params int[] rooms)
        => new() { SelectedIds = [.. rooms], Type = ERoomBlockType.OutOfOrder, Reason = "Sua chua", StartDate = Today, PlannedEndDate = Plus2 };

    [Fact]
    public async Task Khoa_NgayHeThongDoiTrongLucChoKhoa_ErrBusy_KhongGhi_KhongLuuRequestId_GuiLaiVanChay_NgayKhongDoiGhiBinhThuong()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, gate) = Setup();
        request.Locks.DateUnderLock = Today.AddDays(1);   // Đóng ngày xong trong lúc chờ khoá: ngày dưới khoá đã sang 24/11, ngày đã đọc trước giao dịch là 23/11

        var busy = await request.Service.CreateRoomBlock(Cmd(room, "REQ-D"));

        (busy.Status, busy.Message, busy.Data!.ResultCode).Should().Be((false, ReservationRules.MsgBusy, "ERR-BUSY"));
        (_rig.BlockCount(room), _rig.RequestCount()).Should().Be((0L, 0L), "không ghi gì, không lưu theo RequestId");
        gate.Calls.Should().BeEmpty("lệch ngày ⇒ thoát TRƯỚC khi đọc để kiểm");
        request.Events.Events.Should().BeEmpty();

        request.Locks.DateUnderLock = Today.AddHours(15);   // cùng NGÀY (so theo .Date) ⇒ không lệch
        var again = await request.Service.CreateRoomBlock(Cmd(room, "REQ-D"));
        again.Status.Should().BeTrue(again.Message + request.Errors);
        again.Data!.IsDuplicate.Should().BeFalse("lần trước ERR-BUSY không lưu RequestId nên lần này chạy thật");
        _rig.BlockCount(room).Should().Be(1);
    }

    [Fact]
    public async Task GiaHan_NgayHeThongDoiTrongLucChoKhoa_ErrBusy_KhoaCuConMo_KhongKhoaMoi_KhongLuuRequestId_GuiLaiVanChay()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, _) = Setup();
        request.Locks.DateUnderLock = Today.AddDays(1);

        var busy = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-DX"));

        (busy.Status, busy.Message, busy.Data!.ResultCode).Should().Be((false, ReservationRules.MsgBusy, "ERR-BUSY"));
        _rig.Base.Rows($"SELECT Id, ActualEndDate FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|"], "khoá cũ còn mở, không có khoá mới");
        _rig.RequestCount().Should().Be(0);
        request.Events.Events.Should().BeEmpty();

        request.Locks.DateUnderLock = null;
        (await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-DX"))).Status.Should().BeTrue("gửi lại cùng RequestId vẫn chạy với ngày mới");
        _rig.BlockCount(room).Should().Be(2);
    }

    [Fact]
    public async Task HangLoat_NgayHeThongDoiTrongLucChoKhoa_MoiDongErrBusy_KhongGhi_NgayKhongDoiGhiBinhThuong()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var (request, _) = Setup();
        request.Locks.DateUnderLock = Today.AddDays(1);

        var busy = await request.Service.BatchCreateAsync(Batch(r1, r2));

        busy.Data!.SuccessIds.Should().BeEmpty();
        busy.Data.Failed.Select(f => (f.Id, f.Code, f.Message)).Should().BeEquivalentTo([(r1, "ERR-BUSY", ReservationRules.MsgBusy), (r2, "ERR-BUSY", ReservationRules.MsgBusy)]);
        (_rig.BlockCount(r1), _rig.BlockCount(r2)).Should().Be((0L, 0L));

        request.Locks.DateUnderLock = Today;
        var ok = await request.Service.BatchCreateAsync(Batch(r1, r2));
        ok.Data!.SuccessIds.Should().BeEquivalentTo([r1, r2]);
    }

    // ───────────────────────── Nhánh mới: giao dịch bị CSDL huỷ, cổng hỏng ở bước từng phòng, ToWarnings, log lô ─────────────────────────

    [Fact]
    public async Task GiaHan_GiaoDichBiCsdlHuyKhiLayKhoa_NhuBeTac_GhiCungLuc_KhoaCuConMo_KhongLuuRequestId()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var oldId = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 20), new DateTime(2026, 11, 25));
        var (request, _) = Setup();
        request.Locks.AbortNext = true;

        var response = await request.Service.ExtendRoomBlock(Extend(oldId, new DateTime(2026, 11, 30), "REQ-AB"));

        (response.Status, response.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Base.Rows($"SELECT Id, ActualEndDate FROM \"RoomBlock\" WHERE RoomId = {room}").Should().Equal([$"{oldId}|"]);
        _rig.RequestCount().Should().Be(0);
    }

    [Fact]
    public async Task HangLoat_GiaoDichBiCsdlHuyKhiLayKhoa_DongConcurrentWrite_PhongKhacChayTiep()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var (request, _) = Setup();
        request.Locks.AbortNext = true;   // chỉ lần lấy khoá ĐẦU TIÊN (dòng r1) bị huỷ

        var result = await request.Service.BatchCreateAsync(Batch(r1, r2));

        result.Data!.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r1, Code = "CONCURRENT_WRITE", Message = ResponseMessages.ConcurrentWrite });
        result.Data.SuccessIds.Should().Equal([r2]);
        (_rig.BlockCount(r1), _rig.BlockCount(r2)).Should().Be((0L, 1L));
    }

    [Fact]
    public async Task HangLoat_CongHongOBuocTungPhong_GateUnavailable_PhongKhacVanKhoa()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        // Bước kiểm cả tập cho qua; bước từng phòng: cổng hỏng riêng với r1 (như MOD-06 down giữa hai bước) ⇒ fail-closed.
        var (request, _) = Setup((ids, _, _) => ids.Count == 1 && ids.Contains(r1) ? throw new InvalidOperationException("MOD-06 down") : RoomBlockGateResult.AllValid());

        var result = await request.Service.BatchCreateAsync(Batch(r1, r2));

        result.Data!.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r1, Code = "GATE_UNAVAILABLE", Message = "Không kiểm tra được phòng này; hãy thử lại" });
        result.Data.SuccessIds.Should().Equal([r2]);
        (_rig.BlockCount(r1), _rig.BlockCount(r2)).Should().Be((0L, 1L));
    }

    [Fact]
    public async Task Khoa_CanhBaoCoCauChungVaGhiChuNhungKhongDon_WarningsLaCauChungRoiGhiChu()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var (request, _) = Setup((ids, _, _) => Item(ids, ERoomGateVerdict.Warning, "Câu chung của bên đăng ký", null, [Note, "Ghi chú hai"]));

        var response = await request.Service.CreateRoomBlock(Cmd(room, "REQ-W"));

        response.Data!.Warnings.Select(w => w.Message).Should().Equal(["Câu chung của bên đăng ký", Note, "Ghi chú hai"], "không đơn ⇒ MỘT dòng câu chung rồi mỗi ghi chú một dòng, đúng thứ tự");
        response.Data.Warnings.Should().OnlyContain(w => w.ReservationCode == "" && w.FromDate == null);
    }

    [Fact]
    public async Task HangLoat_CanhBaoChiCoGhiChuTon_GhiLogDungCauGhiChu_KhongRaCoKhongDonTrung()
    {
        var r1 = _rig.SeedRoom(1, "A", "101");
        var r2 = _rig.SeedSiblingRoom(1, r1, "102");
        var order = new RoomBlockOrderWarning("BK-7", Today, Plus2);
        var (request, _) = Setup((ids, _, _) => new RoomBlockGateResult(
        [
            new RoomBlockGateItem(r1, ERoomGateVerdict.Warning, null, null, [Note]),                 // chỉ có ghi chú thiếu tồn
            new RoomBlockGateItem(r2, ERoomGateVerdict.Warning, null, [order], [Note]),              // đơn trùng + ghi chú
        ]));

        var result = await request.Service.BatchCreateAsync(Batch(r1, r2));

        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r2], "cảnh báo KHÔNG đổi kết quả lô");
        var logs = request.ServiceLog.Entries.Where(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Information).Select(e => e.Message).ToList();
        logs.Should().Contain($"GATE-08 cảnh báo khoá hàng loạt: phòng {r1} — {Note} — vẫn ghi (xác nhận MỘT lần, R-02-05-37)", "ghi CHÍNH câu ghi chú, kèm Id phòng");
        logs.Should().Contain($"GATE-08 cảnh báo khoá hàng loạt: phòng {r2} — {Note} — vẫn ghi (xác nhận MỘT lần, R-02-05-37)");
        logs.Should().Contain($"GATE-08 cảnh báo khoá hàng loạt: phòng {r2} có 1 đơn trùng — vẫn ghi (xác nhận MỘT lần, R-02-05-37)", "số đơn trùng đúng Orders.Count");
        logs.Should().NotContain(l => l.Contains("có 0 đơn trùng"), "phòng chỉ có ghi chú không được ra câu «có 0 đơn trùng»");
    }
}
