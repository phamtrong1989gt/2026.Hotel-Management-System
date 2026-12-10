using App.Modules.PMS.Application.Command;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (d) ĐẾM THAM CHIẾU DC-12 của Phòng (R-02-05-13/14/15): xoá thật CHỈ khi không bảng nào tham chiếu (một dòng lịch sử đổi phòng ở CẢ HAI cột chỉ tính MỘT; hai bảng nối RoomConnection / RoomAdvancedNote KHÔNG tính và bị xoá CÙNG phòng);
/// ô Mã LUÔN khoá khi Sửa (R-02-05-13); <c>GetById</c> KHÔNG đếm tham chiếu; <c>CountReferences</c> / <c>CountReferencesBatch</c> trả đúng số theo bảng và chỉ phòng ĐANG Sử dụng.
/// </summary>
public sealed class RoomReferenceGuardTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_ChanKhiConThamChieu_IN_USE_DemDungTungBang_MotHangLichSuMotLan_RoiXoaDuocKhiHetThamChieu_XoaCungHaiBangNoi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var r1 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var r2 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var r3 = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "103");
        _rig.SeedBlock(1, r1);
        _rig.SeedMove(1, r1, r2);   // r1 ở cột From, r2 ở cột To
        _rig.SeedMove(1, r1, r1);   // cả hai cột bằng r1 ⇒ tính MỘT hàng

        var counts = await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r1);
        counts.Data!.Select(x => (x.TableName, x.Count)).Should().Equal([("RoomMoveHistory", 2), ("RoomBlock", 1)], "tính theo HÀNG, bảng có số > 0 theo thứ tự cố định");
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r2)).Data!.Select(x => (x.TableName, x.Count)).Should().Equal([("RoomMoveHistory", 1)], "phòng ở cột To cũng được đếm");

        var blocked = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(r1);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 3 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {r1}").Should().Be(1, "giữ bản ghi");

        // r3: không tham chiếu, có cặp thông nhau + ghi chú ⇒ xoá được và xoá cùng hai bảng nối (không tính vào đếm).
        var note = _rig.SeedNote("N1", "Ghi chu");
        (await _rig.Request(RoomServiceRig.Dept1).Connection.Create(new CreateRoomConnectionCommand { RoomId = r3, ConnectedRoomId = r2 })).Status.Should().BeTrue();
        (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = r3, AdvancedNoteId = note })).Status.Should().BeTrue();
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(r3)).Data.Should().BeEmpty("hai bảng nối KHÔNG tính vào đếm");

        var removed = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(r3);
        removed.Status.Should().BeTrue(removed.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {r3}").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"RoomConnection\"").Should().Be(0, "dòng thông nhau của phòng bị xoá cùng (cả hai chiều)");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0, "dòng ghi chú gắn phòng bị xoá cùng");
        _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {r2}").Should().Be(1, "phòng kia của cặp còn nguyên");
    }

    [Fact]
    public async Task Sua_DoiMa_LuonKhoa_KeCaKhiThamChieuBang0_GetByIdKhongDemThamChieu()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var used = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var free = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        _rig.SeedBlock(1, used);

        // GetById nạp lại bản ghi mới nhất để mở hộp Sửa và KHÔNG đếm tham chiếu (ô Mã luôn khoá; bỏ phép đếm thừa — dev 2026-12-09): bộ đếm không được gọi lần nào.
        var read = _rig.Request(RoomServiceRig.Dept1);
        (await read.Service.GetById(used)).Data!.Code.Should().Be("101");
        (await read.Service.GetById(free)).Data!.Code.Should().Be("102");
        read.ReferenceCounter.Calls.Should().Be(0, "GetById KHÔNG đếm tham chiếu DC-12");
        var counted = _rig.Request(RoomServiceRig.Dept1);
        (await counted.Service.CountReferences(used)).Data!.Select(x => x.Count).Should().Equal(1);
        counted.ReferenceCounter.Calls.Should().Be(1, "đối chứng: CountReferences vẫn đếm (cùng bộ đếm bọc ⇒ Calls tăng) — phép thử trên không vô nghĩa");

        var locked = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(used, zoneA, floorA, typeA, "101X", 1, true));
        locked.Status.Should().BeFalse();
        locked.Field.Should().Be("Code");
        locked.Message.Should().Be("Mã không đổi được sau khi tạo", "Mã phòng khoá sau khi tạo (R-02-05-13), không còn phụ thuộc số tham chiếu");
        (await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(used, zoneA, floorA, typeA, "101", 9, true))).Status.Should().BeTrue("giữ nguyên Mã thì vẫn sửa được trường khác");
        var freeLocked = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(free, zoneA, floorA, typeA, "102X", 1, true));
        (freeLocked.Status, freeLocked.Field, freeLocked.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"), "đếm bằng 0 cũng KHÔNG đổi được Mã");
        _rig.Rows($"SELECT Code FROM \"Room\" WHERE Id IN ({used}, {free}) ORDER BY Id").Should().Equal("101", "102");
    }

    /// <summary>Tám bảng tham chiếu DC-12 theo ĐÚNG thứ tự của <c>RoomReferenceCounts</c> (R-02-05-14); bảng thứ tám <c>BatchOperationItem</c> chỉ tính dòng của lô Buồng phòng.</summary>
    private static readonly string[] EightTables = ["ReservationRoom", "ReservationRoomPrice", "RoomMoveHistory", "StayDeclaration", "RoomBlock", "Transaction", "Complaint", "BatchOperationItem"];

    [Fact]
    public async Task DC12_DuTamBang_MoiBangMotDongDuocDemRieng_XoaChanIN_USE_OMaKhoaCODE_LOCKED_VaGomDu8DongMotPhong()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var other = _rig.SeedRoom(1, zoneA, floorA, typeA, "ZZ");

        // (1) MỖI bảng một phòng riêng, đúng MỘT dòng tham chiếu ⇒ chỉ bảng đó được đếm (bắt nối dây nhầm bảng ở bộ đếm).
        var n = 0;
        foreach (var table in EightTables)
        {
            var room = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "T" + n++);
            _rig.SeedReference(table, 1, room, other);

            var counts = await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(room);
            counts.Data!.Select(x => (x.TableName, x.Count)).Should().Equal([(table, 1)], $"một dòng ở bảng {table} ⇒ đúng bảng đó được đếm");

            var blocked = await _rig.Request(RoomServiceRig.Dept1).Service.Delete(room);
            (blocked.Status, blocked.Message).Should().Be((false, "Không thể xoá vì đã có 1 bản ghi khác sử dụng"), $"{table} > 0 ⇒ IN_USE");
            _rig.Count($"SELECT COUNT(*) FROM \"Room\" WHERE Id = {room}").Should().Be(1, "giữ bản ghi");

            var locked = await _rig.Request(RoomServiceRig.Dept1).EditStamped(RoomServiceRig.Edit(room, zoneA, floorA, typeA, "X" + n, 1, true));
            (locked.Status, locked.Field, locked.Message).Should().Be((false, "Code", "Mã không đổi được sau khi tạo"), $"{table} > 0 ⇒ Mã vẫn khoá (CODE_IMMUTABLE)");
        }

        // (2) MỘT phòng có đủ tám dòng ⇒ tám mục đúng thứ tự, mỗi mục 1; tổng 8 ở xoá và hộp B24.
        var all = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "ALL");
        foreach (var table in EightTables)
            _rig.SeedReference(table, 1, all, other);

        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferences(all)).Data!.Select(x => (x.TableName, x.Count))
            .Should().Equal(EightTables.Select(t => (t, 1)), "đủ tám bảng, mỗi bảng một dòng");
        (await _rig.Request(RoomServiceRig.Dept1).Service.Delete(all)).Message.Should().Be("Không thể xoá vì đã có 8 bản ghi khác sử dụng");
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [all] })).Data!.Single().Count.Should().Be(8);
    }

    [Fact]
    public async Task CountReferencesBatch_ChiPhongDangSuDungConThamChieu_QuaTranLo_TuChoi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var used = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "101");
        var free = await _rig.CreateRoomAsync(RoomServiceRig.Dept1, zoneA, floorA, typeA, "102");
        var stopped = _rig.SeedRoom(1, zoneA, floorA, typeA, "103", active: false);
        _rig.SeedBlock(1, used);
        _rig.SeedBlock(1, stopped);

        var result = await _rig.Request(RoomServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [used, free, stopped] });
        result.Data!.Select(x => (x.Id, x.Code, x.Count)).Should().Equal([(used, "101", 1)], "chỉ phòng ĐANG Sử dụng còn tham chiếu (recipe B24)");

        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [] })).Status.Should().BeFalse();
        (await _rig.Request(RoomServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = Enumerable.Range(1, 101).ToList() })).Status.Should().BeFalse("quá 100 phòng ⇒ từ chối như hàm lô khác");
    }
}
