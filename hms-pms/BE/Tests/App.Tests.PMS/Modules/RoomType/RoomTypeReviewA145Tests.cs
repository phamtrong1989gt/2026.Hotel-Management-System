using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục — Lô 3, dev chốt 2026-12-03) cho Loại phòng:
/// (1) lô «Đặt Ngừng sử dụng» chạy MỖI dòng một giao dịch SERIALIZABLE trong PerRow, ĐẾM LẠI phòng đang Sử dụng — phòng được bật CHEN VÀO giữa Validate và lúc ghi vẫn bị chặn CHILD_ACTIVE;
/// (2) nhật ký Sửa từng trường đúng chữ (A-140 C5); (3) Xoá gặp concurrency token: hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại».
/// </summary>
public sealed class RoomTypeReviewA145Tests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private long LastLogId() => _rig.Count("SELECT IFNULL(MAX(Id), 0) FROM \"Log\"");

    private List<string> LogsAfter(long lastId) => _rig.Rows($"SELECT ObjectId, Action FROM \"Log\" WHERE Id > {lastId} ORDER BY Id");

    private static EditRoomTypeCommand Edit(int id, string code, string name, int guestNumber, int order, bool status)
        => new() { Id = id, Code = code, Name = name, GuestNumber = guestNumber, Order = order, Status = status };

    /// <summary>«Đặt Ngừng sử dụng» hàng loạt: phòng được BẬT chen vào sau Validate ⇒ phép đếm lại trong giao dịch PerRow chặn CHILD_ACTIVE, loại phòng vẫn Sử dụng; dòng khác vẫn ngừng; mỗi dòng MỘT giao dịch SERIALIZABLE. Bế tắc ⇒ CONCURRENT_WRITE.</summary>
    [Fact]
    public async Task NgungLo_PhongBatChenVao_DemLaiTrongPerRowChan_BeTatConcurrentWrite()
    {
        var blocked = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        var free = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX", "Deluxe", 2);
        _rig.SeedRoom(1, blocked, "101", active: false);   // Validate: 0 phòng đang Sử dụng ⇒ cho qua

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET Status = 1 WHERE RoomTypeId = {blocked}");
        var batch = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked, free] });

        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == "CHILD_ACTIVE" && f.Message == "Loại phòng còn 1 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows("SELECT Code, Status FROM \"RoomType\" ORDER BY Code").Should().Equal("DLX|0", "STD|1");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng MỘT giao dịch SERIALIZABLE (khuôn ServiceService.BatchDeactivate)");

        _rig.Execute($"UPDATE \"Room\" SET Status = 0 WHERE RoomTypeId = {blocked}");
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var deadlock = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked] });
        deadlock.Data!.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {blocked}").Should().Equal("1");
    }

    /// <summary>(A-140 C5) Sửa đổi HAI trường (Tên, Sức chứa) ⇒ đúng HAI dòng nhật ký «trường: cũ → mới» gắn ObjectId của loại phòng; gửi lại y nguyên ⇒ 0 dòng, không UPDATE.</summary>
    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNao()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");

        var last = LastLogId();
        var changed = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(Edit(type, "STD", "Standard 2", 4, 1, status: true));
        changed.Status.Should().BeTrue(changed.Message);
        LogsAfter(last).Should().Equal($"{type}|Tên: 'Standard' → 'Standard 2'", $"{type}|Sức chứa: 2 → 4");

        last = LastLogId();
        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"RoomType\" WHERE Id = {type}");
        var same = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(Edit(type, "STD", "Standard 2", 4, 1, status: true));
        same.Status.Should().BeTrue(same.Message);
        LogsAfter(last).Should().BeEmpty("không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"RoomType\" WHERE Id = {type}").Should().Equal(before, "không đổi gì ⇒ không UPDATE");
    }

    /// <summary>Xoá: người khác SỬA chen giữa lúc nạp và lúc xoá (đã commit) ⇒ hàng CÒN ⇒ ERR-STATE, không xoá; người khác XOÁ chen ⇒ «Dữ liệu không tồn tại».</summary>
    [Fact]
    public async Task Xoa_HangBiSuaChen_ERR_STATE_HangBiXoaChen_NotFound()
    {
        var edited = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        var deleted = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX", "Deluxe", 2);

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"RoomType\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {edited}");
        var raced = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(edited);
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage), "hàng CÒN ⇒ ERR-STATE, giao diện nạp lại");
        _rig.Rows($"SELECT Name FROM \"RoomType\" WHERE Id = {edited}").Should().Equal("Nguoi khac");

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"RoomType\" WHERE Id = {deleted}");
        var gone = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(deleted);
        (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
    }
}
