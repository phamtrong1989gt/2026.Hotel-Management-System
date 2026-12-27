using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (f) HÀNG LOẠT CHUẨN của Phòng (R-02-05-36/38/39; A-90 mục 2): BA thao tác — Đổi loại phòng · Gán ghi chú · Ngừng sử dụng; GATE-08 chạy MỘT lần cho cả tập, phòng bị Chặn là dòng lỗi và phòng khác vẫn xử lý;
/// phòng đã ở trạng thái đích ⇒ coi là xong, không sự kiện; EV-31 từng phòng; «nhập MỘT giá trị» ghép giá trị vào khoá idempotency (lessons #12); phòng đã có ghi chú ⇒ Bỏ qua «Đã gắn ghi chú này».
/// </summary>
public sealed class RoomBatchTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DoiLoaiHangLoat_CongChanMotPhong_PhongKhacVanDoi_CongChayMotLan_SuKienTungPhong_PhongDungLoaiKhongSuKien()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var r3 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "103");
        var r4 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, type2, "104");   // đã đúng loại đích
        var gate = new ScriptedRoomChangeGate((ids, _) => new RoomGateResult([new RoomGateItem(r2, ERoomGateVerdict.Blocked, "Phòng 102 đang In-house"), new RoomGateItem(r3, ERoomGateVerdict.Warning, "Đơn BK03 giữ phòng")]));

        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        var result = await request.Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1, r2, r3, r4], RoomTypeId = type2 });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3, r4], "Cảnh báo vẫn chạy (lần gọi hàng loạt là xác nhận MỘT lần); phòng đã đúng loại coi là xong");
        result.Data.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r2, Code = "GATE_BLOCKED", Message = "Phòng 102 đang In-house" });
        _rig.Rows($"SELECT Id, RoomTypeId FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|{type2}", $"{r2}|{typeA}", $"{r3}|{type2}", $"{r4}|{type2}");
        // GATE-08: MỘT lần cho cả tập ở bước kiểm trước (R-02-05-36) + chạy LẠI cho TỪNG phòng trong giao dịch của nó (R-02-05-37, đề bài «tồn phòng» 2026-12-26); phòng đã bị chặn ở bước cả tập không còn vào giao dịch.
        gate.Calls.Should().HaveCount(3).And.OnlyContain(c => c.Kind == ERoomChangeKind.ChangeRoomType);
        gate.Calls[0].RoomIds.Order().Should().Equal(new[] { r1, r2, r3 }.Order());
        gate.Calls[1].RoomIds.Should().Equal([r1]);
        gate.Calls[2].RoomIds.Should().Equal([r3]);
        request.Events.Events.Select(e => (e.RoomId, e.ChangeType, e.OldRoomTypeId, e.RoomTypeId, e.BatchId)).Should().BeEquivalentTo(
            [(r1, "DOI_LOAI_PHONG", (int?)typeA, type2, (int?)null), (r3, "DOI_LOAI_PHONG", (int?)typeA, type2, (int?)null)],
            "EV-31 cho MỖI phòng đã đổi, BatchId trống; phòng bị chặn / đã đúng loại không phát");
    }

    [Fact]
    public async Task DoiLoaiHangLoat_LoaiNgungKhacKhachSanThieu_TuChoiCaLo_KhongGoiCong_KhoaIdempotencyMangGiaTri()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (_, _, typeB) = _rig.SeedBasics(2, "B");
        var stopped = _rig.SeedRoomType(1, "LPN", "Loai ngung", active: false);
        var type2 = _rig.SeedRoomType(1, "LP2", "Loai 2");
        var type3 = _rig.SeedRoomType(1, "LP3", "Loai 3");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Valid, "");

        var none = await _rig.Request(RoomServiceRig.Dept1, gate).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = null });
        (none.Status, none.Field).Should().Be((false, "RoomTypeId"));
        var inactive = await _rig.Request(RoomServiceRig.Dept1, gate).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = stopped });
        (inactive.Status, inactive.Field).Should().Be((false, "RoomTypeId"));
        var other = _rig.Request(RoomServiceRig.Dept1, gate);
        (await other.Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = typeB })).Status.Should().BeFalse();
        other.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("loại phòng khách sạn khác ⇒ 403");
        gate.Calls.Should().BeEmpty("giá trị sai bị từ chối TRƯỚC khi chạm dòng nào / gọi cổng");
        _rig.Count($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {r1}").Should().Be(typeA);

        // lessons #12: cùng khoá, giá trị KHÁC ⇒ KHÔNG phát lại kết quả cũ.
        var first = await _rig.Request(RoomServiceRig.Dept1, gate).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = type2, IdempotencyKey = "K-1" });
        first.Data!.SuccessIds.Should().Equal(r1);
        var second = await _rig.Request(RoomServiceRig.Dept1, gate).Service.BatchChangeRoomTypeAsync(new RoomBatchChangeTypeRequest { SelectedIds = [r1], RoomTypeId = type3, IdempotencyKey = "K-1" });
        second.Data!.SuccessIds.Should().Equal(r1);
        _rig.Count($"SELECT RoomTypeId FROM \"Room\" WHERE Id = {r1}").Should().Be(type3, "cùng khoá + giá trị khác ⇒ ghi lần hai");
    }

    [Fact]
    public async Task GanGhiChuHangLoat_PhongDaCoBoQuaDaGanGhiChuNay_PhongKhacThem_KhongQuaCongKhongSuKien_GhiChuNgungBiTuChoi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var note = _rig.SeedNote("N1", "Ghi chu 1");
        var stoppedNote = _rig.SeedNote("N2", "Ghi chu ngung", active: false);
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = r1, AdvancedNoteId = note })).Status.Should().BeTrue();
        var gate = ScriptedRoomChangeGate.Always(ERoomGateVerdict.Blocked, "không được gọi");

        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        var result = await request.Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1, r2], AdvancedNoteId = note });
        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().Equal(r2);
        result.Data.Failed.Should().ContainSingle().Which.Should().BeEquivalentTo(new BatchActionFailure { Id = r1, Code = "ALREADY_ATTACHED", Message = "Đã gắn ghi chú này" });
        _rig.Rows("SELECT RoomId, AdvancedNoteId FROM \"RoomAdvancedNote\" ORDER BY RoomId").Should().Equal($"{r1}|{note}", $"{r2}|{note}");
        gate.Calls.Should().BeEmpty("gán ghi chú KHÔNG qua GATE-08 (R-02-05-38)");
        request.Events.Events.Should().BeEmpty();

        var refused = await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1, r2], AdvancedNoteId = stoppedNote });
        (refused.Status, refused.Field, refused.Message).Should().Be((false, "AdvancedNoteId", "Chỉ gắn được ghi chú đang sử dụng"));
        (await _rig.Request(RoomServiceRig.Dept1).Service.BatchAssignNoteAsync(new RoomBatchAssignNoteRequest { SelectedIds = [r1], AdvancedNoteId = null })).Field.Should().Be("AdvancedNoteId");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(2, "không ghi thêm dòng nào");
    }

    [Fact]
    public async Task NgungSuDungHangLoat_CongChanMotPhong_PhongDaNgungCoiLaXong_SuKienNGUNG_SU_DUNG_TungPhong()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var r3 = _rig.SeedRoom(1, zoneA, floorA, typeA, "103", active: false);
        var gate = new ScriptedRoomChangeGate((_, _) => new RoomGateResult([new RoomGateItem(r2, ERoomGateVerdict.Blocked, "Phòng 102 đang In-house")]));

        var request = _rig.Request(RoomServiceRig.Dept1, gate);
        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r1, r2, r3] });
        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.SuccessIds.Should().BeEquivalentTo([r1, r3]);
        result.Data.Failed.Should().ContainSingle(f => f.Id == r2 && f.Code == "GATE_BLOCKED");
        _rig.Rows("SELECT Id, Status FROM \"Room\" ORDER BY Id").Should().Equal($"{r1}|0", $"{r2}|1", $"{r3}|0");
        gate.Calls.Should().HaveCount(2, "MỘT lần cho cả tập + chạy lại cho phòng r1 trong giao dịch của nó (r2 đã bị chặn ở bước cả tập; r3 đã ngừng ⇒ coi là xong) — R-02-05-37").And.OnlyContain(c => c.Kind == ERoomChangeKind.Deactivate);
        gate.Calls[1].RoomIds.Should().Equal([r1], "bước từng phòng chỉ chạy cho phòng sắp ghi");
        gate.Calls[0].RoomIds.Should().BeEquivalentTo([r1, r2], "chỉ phòng đang Sử dụng mới qua cổng");
        request.Events.Events.Select(e => (e.RoomId, e.ChangeType)).Should().Equal([(r1, "NGUNG_SU_DUNG")], "chỉ phòng đã ngừng thật mới phát EV-31");

        var broken = new ScriptedRoomChangeGate((_, _) => throw new InvalidOperationException("MOD-06 down"));
        var down = await _rig.Request(RoomServiceRig.Dept1, broken).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [r2] });
        down.Data!.Failed.Should().ContainSingle(f => f.Id == r2 && f.Code == "GATE_UNAVAILABLE", "cổng hỏng ⇒ dòng bị chặn (R-02-05-10)");
        _rig.Count($"SELECT Status FROM \"Room\" WHERE Id = {r2}").Should().Be(1);
    }
}
