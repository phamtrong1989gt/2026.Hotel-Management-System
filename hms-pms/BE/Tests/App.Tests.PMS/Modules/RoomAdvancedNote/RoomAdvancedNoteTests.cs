using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Room;

namespace App.Tests.PMS.Modules.RoomAdvancedNote;

/// <summary>
/// HÀNH VI Ghi chú nâng cao gắn phòng (F-02-08; R-02-08-1…11): chỉ nhãn đang Sử dụng được gắn mới; gắn trùng ⇒ «Phòng đã có ghi chú này»; nhãn đã gắn rồi mới Ngừng sử dụng vẫn hiện; nhãn chưa phân loại gắn / hiện / gỡ như mọi nhãn;
/// ô chọn loại nhãn Ngừng sử dụng và nhãn đã gắn; gỡ xoá thật dòng nối, bản ghi nhãn còn nguyên, lần hai ⇒ «Dữ liệu không tồn tại»; phòng khách sạn khác ⇒ 403; mỗi thao tác một dòng nhật ký theo phòng; KHÔNG sự kiện.
/// </summary>
public sealed class RoomAdvancedNoteTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Gan_ChiNhanDangSuDung_TrungBiTuChoi_NhanChuaPhanLoaiGanDuoc_NhanNgungSauKhiGanVanHien_KhachSanKhac403()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        var room = _rig.SeedRoom(1, zoneA, floorA, typeA, "101");
        var foreign = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");
        var guest = _rig.SeedNote("GUEST", "Khach thay", type: 0);
        var internalOnly = _rig.SeedNote("INT", "Noi bo", type: 1);
        var untyped = _rig.SeedNote("NONE", "Chua phan loai");
        var stopped = _rig.SeedNote("OLD", "Da ngung", active: false);

        foreach (var note in new[] { guest, internalOnly, untyped })
            (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note })).Status.Should().BeTrue("một phòng gắn được nhiều nhãn, kể cả chưa phân loại (R-02-08-4)");

        var dup = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = guest });
        (dup.Status, dup.Message, dup.Field).Should().Be((false, "Phòng đã có ghi chú này", "AdvancedNoteId"));
        var inactive = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = stopped });
        (inactive.Status, inactive.Message).Should().Be((false, "Chỉ gắn được ghi chú đang sử dụng"));
        var missing = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = 9999 });
        missing.Message.Should().Be("Chỉ gắn được ghi chú đang sử dụng");
        var cross = _rig.Request(RoomServiceRig.Dept1);
        (await cross.Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = foreign, AdvancedNoteId = guest })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("phòng khách sạn khác ⇒ 403 (R-02-08-7)");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(3);

        _rig.Execute($"UPDATE \"AdvancedNote\" SET Status = 0 WHERE Id = {internalOnly}");   // MOD-01 ngừng nhãn SAU khi đã gắn
        var list = await _rig.Request(RoomServiceRig.Dept1).Note.GetByRoom(new RoomAdvancedNoteListCommand { RoomId = room });
        list.Data!.Select(x => (x.Code, x.Type, x.Status)).Should().Equal(
            [("GUEST", (App.Modules.PMS.Domain.EAdvancedNoteType?)App.Modules.PMS.Domain.EAdvancedNoteType.GuestFacing, true), ("INT", App.Modules.PMS.Domain.EAdvancedNoteType.InternalOnly, false), ("NONE", null, true)],
            "nhãn đã gắn rồi mới Ngừng sử dụng VẪN hiện; Type trống = chưa phân loại, MOD-02 không suy diễn (R-02-08-3/5)");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Gắn ghi chú:%' AND ObjectId = '{room}'").Should().Be(3, "MỘT dòng nhật ký mỗi lần gắn, theo phòng (R-02-08-9)");
    }

    [Fact]
    public async Task OChonNhan_ChiNhanDangSuDungChuaGan_TimTheoMaTen_Go_XoaThatDongNoi_NhanConNguyen_LanHaiNotFound()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var room = _rig.SeedRoom(1, zoneA, floorA, typeA, "101");
        var n1 = _rig.SeedNote("A1", "Gan cua so");
        var n2 = _rig.SeedNote("B2", "Yen tinh");
        _rig.SeedNote("C3", "Da ngung", active: false);
        (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = n1 })).Status.Should().BeTrue();

        var options = await _rig.Request(RoomServiceRig.Dept1).Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = room });
        options.Data!.Select(x => x.Code).Should().Equal("B2");
        (await _rig.Request(RoomServiceRig.Dept1).Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = room, Key = "yen" })).Data!.Select(x => x.Id).Should().Equal(n2);
        (await _rig.Request(RoomServiceRig.Dept1).Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = room, Key = "zzz" })).Data.Should().BeEmpty();

        var removed = await _rig.Request(RoomServiceRig.Dept1).Note.Delete(room, n1);
        removed.Status.Should().BeTrue(removed.Message);
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
        _rig.Count($"SELECT COUNT(*) FROM \"AdvancedNote\" WHERE Id = {n1}").Should().Be(1, "bản ghi AdvancedNote của MOD-01 còn nguyên (R-02-08-6)");
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Gỡ ghi chú:%' AND ObjectId = '{room}'").Should().Be(1);

        var again = await _rig.Request(RoomServiceRig.Dept1).Note.Delete(room, n1);
        (again.Status, again.Message).Should().Be((false, "Dữ liệu không tồn tại"));
        (await _rig.Request(RoomServiceRig.Dept1).Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = room })).Data!.Select(x => x.Code).Should().Equal("A1", "B2");
    }

    [Fact]
    public async Task CoLapKhachSan_PhongKhachSanKhac_GetByRoomSearchNotesDelete_403_DongNoiCuaKhachSanBNguyenVen()
    {
        var (zoneB, floorB, typeB) = _rig.SeedBasics(2, "B");
        _rig.SeedBasics(1, "A");
        var foreign = _rig.SeedRoom(2, zoneB, floorB, typeB, "201");
        var note = _rig.SeedNote("N1", "Ghi chu 1");
        _rig.Execute($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({foreign}, {note})");

        var read = _rig.Request(RoomServiceRig.Dept1);
        var list = await read.Note.GetByRoom(new RoomAdvancedNoteListCommand { RoomId = foreign });
        list.Status.Should().BeFalse();
        list.Data.Should().BeNull("không trả nhãn của phòng khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("GetByRoom phòng khách sạn khác ⇒ 403 (R-02-08-7)");

        var search = _rig.Request(RoomServiceRig.Dept1);
        (await search.Note.SearchNotes(new RoomAdvancedNoteLookupCommand { RoomId = foreign })).Status.Should().BeFalse();
        search.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("SearchNotes phòng khách sạn khác ⇒ 403");

        var remove = _rig.Request(RoomServiceRig.Dept1);
        (await remove.Note.Delete(foreign, note)).Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("Delete phòng khách sạn khác ⇒ 403");
        _rig.Rows("SELECT RoomId, AdvancedNoteId FROM \"RoomAdvancedNote\"").Should().Equal([$"{foreign}|{note}"], "dòng nối của khách sạn B không bị gỡ");
    }
}
