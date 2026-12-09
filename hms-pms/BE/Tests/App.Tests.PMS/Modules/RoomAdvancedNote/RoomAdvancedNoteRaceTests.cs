using System.Data;
using App.Modules.PMS.Application.Command;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomAdvancedNote;

/// <summary>
/// Review danh mục đợt 2 — Lô 5 (decisions #7, A-140 C3, lessons #26): Gắn ghi chú ĐỌC LẠI phòng + nhãn (còn / Sử dụng) + trùng TRONG giao dịch SERIALIZABLE; bế tắc 1205 ⇒ ConcurrentWrite;
/// các nhánh chen: khoá chính trùng ⇒ DUPLICATE, Gỡ gặp 0 dòng ⇒ «Dữ liệu không tồn tại». Mỗi ca ghi rõ ĐỘT BIẾN nào làm nó đỏ. Giàn thử <see cref="RoomServiceRig"/> (chỉ dùng, không sửa).
/// </summary>
public sealed class RoomAdvancedNoteRaceTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static void Deadlock(ProbeOperationalContext _) => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();

    private (int Room, int Note) SeedRoomAndNote()
    {
        var (zone, floor, type) = _rig.SeedBasics(1, "A");
        return (_rig.SeedRoom(1, zone, floor, type, "101"), _rig.SeedNote("N1", "Gan cua so"));
    }

    private long AttachLogs(int room) => _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Gắn ghi chú:%' AND ObjectId = '{room}'");

    /// <summary>Gắn xin SERIALIZABLE (đột biến: bỏ tham số mức cô lập ⇒ RepeatableRead ⇒ đỏ).</summary>
    [Fact]
    public async Task Gan_GiaoDichSerializable()
    {
        var (room, note) = SeedRoomAndNote();
        _rig.Isolations.Clear();
        (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note })).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "đọc lại phòng + nhãn + trùng và ghi trong MỘT giao dịch SERIALIZABLE");
    }

    /// <summary>Nhãn bị Ngừng / bị xoá, phòng bị xoá, cặp bị gắn CHEN sau bước kiểm trước ⇒ lần đọc lại TRONG giao dịch chặn, không ghi dòng nối mồ côi, không nhật ký (đột biến: bỏ lần đọc lại ⇒ đỏ).</summary>
    [Theory]
    [InlineData("stop", "Chỉ gắn được ghi chú đang sử dụng", "AdvancedNoteId")]
    [InlineData("deleteNote", "Chỉ gắn được ghi chú đang sử dụng", "AdvancedNoteId")]
    [InlineData("deleteRoom", "Phòng không tồn tại", "RoomId")]
    public async Task Gan_ThayDoiChenSauKiemTruoc_DocLaiTrongGiaoDichChan_KhongGhi(string race, string message, string field)
    {
        var (room, note) = SeedRoomAndNote();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(race switch
        {
            "stop" => $"UPDATE \"AdvancedNote\" SET Status = 0 WHERE Id = {note}",
            "deleteNote" => $"DELETE FROM \"AdvancedNote\" WHERE Id = {note}",
            _ => $"DELETE FROM \"Room\" WHERE Id = {room}",
        });

        var result = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note });

        (result.Status, result.Message, result.Field).Should().Be((false, message, field));
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0, "không để lại dòng nối mồ côi");
        AttachLogs(room).Should().Be(0);
    }

    /// <summary>Cặp được gắn chen sau bước kiểm trước (chưa commit lượt ghi) ⇒ lần kiểm trùng TRONG giao dịch trả DUPLICATE (không phải lỗi hệ thống).</summary>
    [Fact]
    public async Task Gan_CapDuocGanChenTruocKhiDocLai_DUPLICATE()
    {
        var (room, note) = SeedRoomAndNote();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({room}, {note})");

        var result = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note });

        (result.Status, result.Message, result.Field).Should().Be((false, "Phòng đã có ghi chú này", "AdvancedNoteId"));
        AttachLogs(room).Should().Be(0);
    }

    /// <summary>Hai request đua nhau: dòng nối chen vào SAU lần đọc lại, ngay trước INSERT ⇒ khoá chính ghép chặn ⇒ DUPLICATE, nhật ký rollback (đột biến: bỏ nhánh <c>IsUniqueViolation</c> ⇒ lỗi hệ thống ⇒ đỏ).</summary>
    [Fact]
    public async Task Gan_KhoaChinhTrungKhiDuaNhau_DUPLICATE_KhongNhatKy()
    {
        var (room, note) = SeedRoomAndNote();
        _rig.OnNextNoteAdd = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"RoomAdvancedNote\" (RoomId, AdvancedNoteId) VALUES ({room}, {note})");

        var request = _rig.Request(RoomServiceRig.Dept1);
        var result = await request.Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note });

        (result.Status, result.Message, result.Field).Should().Be((false, "Phòng đã có ghi chú này", "AdvancedNoteId"));
        AttachLogs(room).Should().Be(0, "dòng nhật ký cùng giao dịch bị rollback");
    }

    /// <summary>Bế tắc 1205 trong giao dịch Gắn ⇒ ConcurrentWrite «thử lại», không ghi (đột biến: bỏ nhánh bế tắc ⇒ lỗi hệ thống ⇒ đỏ).</summary>
    [Fact]
    public async Task Gan_BeTac_ConcurrentWrite_KhongGhi()
    {
        var (room, note) = SeedRoomAndNote();
        _rig.InsideNextTransaction = Deadlock;

        var result = await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note });

        (result.Status, result.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(0);
        AttachLogs(room).Should().Be(0);
    }

    /// <summary>Gỡ: dòng nối bị người khác gỡ SAU khi đã nạp ⇒ DELETE ảnh hưởng 0 dòng ⇒ «Dữ liệu không tồn tại», không nhật ký (đột biến: bỏ nhánh <c>DbUpdateConcurrencyException</c> ⇒ lỗi hệ thống ⇒ đỏ).</summary>
    [Fact]
    public async Task Go_DongNoiBiGoChen_0Dong_NotFound_KhongNhatKy()
    {
        var (room, note) = SeedRoomAndNote();
        (await _rig.Request(RoomServiceRig.Dept1).Note.Create(new CreateRoomAdvancedNoteCommand { RoomId = room, AdvancedNoteId = note })).Status.Should().BeTrue();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"RoomAdvancedNote\" WHERE RoomId = {room} AND AdvancedNoteId = {note}");

        var result = await _rig.Request(RoomServiceRig.Dept1).Note.Delete(room, note);

        (result.Status, result.Message).Should().Be((false, ResponseMessages.NotFound));
        _rig.Count($"SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Gỡ ghi chú:%' AND ObjectId = '{room}'").Should().Be(0);
    }
}
