using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Đợt sửa A-145 (review toàn bộ danh mục — Lô 3, dev chốt 2026-12-03) cho Tầng:
/// (1) lô «Đặt Sử dụng» / «Đặt Ngừng sử dụng» chạy MỖI dòng một giao dịch SERIALIZABLE trong PerRow, ĐỌC LẠI khu vực cha / ĐẾM LẠI phòng đang Sử dụng — khu vực bị ngừng / phòng được bật CHEN VÀO giữa Validate và lúc ghi vẫn bị chặn;
/// (2) mốc của lô = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (luôn tăng); (3) nhật ký Sửa từng trường đúng chữ (A-140 C5); (4) Xoá gặp concurrency token: hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại».
/// </summary>
public sealed class FloorReviewA145Tests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private long LastLogId() => _rig.Count("SELECT IFNULL(MAX(Id), 0) FROM \"Log\"");

    private List<string> LogsAfter(long lastId) => _rig.Rows($"SELECT ObjectId, Action FROM \"Log\" WHERE Id > {lastId} ORDER BY Id");

    /// <summary>«Đặt Sử dụng» hàng loạt: khu vực cha bị Ngừng CHEN VÀO sau Validate (đầu giao dịch PerRow) ⇒ bản đọc lại trong giao dịch chặn PARENT_INACTIVE, tầng vẫn Ngừng; dòng khác vẫn bật; mỗi dòng MỘT giao dịch SERIALIZABLE.</summary>
    [Fact]
    public async Task DatSuDungLo_KhuVucChaNgungChenVao_BanDocLaiTrongPerRowChan()
    {
        var zoneA = _rig.SeedZone(1, "KV01", "Khu A");
        var zoneB = _rig.SeedZone(1, "KV02", "Khu B");
        var blocked = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "T01", "Tang 1", 1);
        var free = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneB, "T02", "Tang 2", 2);
        _rig.Execute($"UPDATE \"Floor\" SET Status = 0 WHERE Id IN ({blocked}, {free})");

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET Status = 0 WHERE Id = {zoneA}");
        var batch = await _rig.Request(FloorServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [blocked, free] });

        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == "PARENT_INACTIVE" && f.Message == "Hãy dùng lại khu vực KV01 trước");
        _rig.Rows("SELECT Code, Status FROM \"Floor\" ORDER BY Code").Should().Equal("T01|0", "T02|1");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng MỘT giao dịch SERIALIZABLE (khuôn ServiceService.BatchActivate)");
    }

    /// <summary>«Đặt Ngừng sử dụng» hàng loạt: phòng được BẬT chen vào sau Validate ⇒ phép đếm lại trong giao dịch PerRow chặn CHILD_ACTIVE, tầng vẫn Sử dụng; dòng khác vẫn ngừng. Bế tắc trong PerRow ⇒ CONCURRENT_WRITE, không ghi.</summary>
    [Fact]
    public async Task NgungLo_PhongBatChenVao_DemLaiTrongPerRowChan_BeTatConcurrentWrite()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var blocked = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        var free = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T02", "Tang 2", 2);
        _rig.SeedRoom(1, zone, blocked, "101", active: false);   // Validate: 0 phòng đang Sử dụng ⇒ cho qua

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Room\" SET Status = 1 WHERE FloorId = {blocked}");
        var batch = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked, free] });

        batch.Data!.SuccessIds.Should().Equal(free);
        batch.Data.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == "CHILD_ACTIVE" && f.Message == "Tầng còn 1 phòng đang Sử dụng, không thể ngừng sử dụng");
        _rig.Rows("SELECT Code, Status FROM \"Floor\" ORDER BY Code").Should().Equal("T01|1", "T02|0");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable]);

        _rig.Execute($"UPDATE \"Room\" SET Status = 0 WHERE FloorId = {blocked}");
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var deadlock = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [blocked] });
        deadlock.Data!.Failed.Should().ContainSingle(f => f.Id == blocked && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows($"SELECT Status FROM \"Floor\" WHERE Id = {blocked}").Should().Equal("1");
    }

    /// <summary>Bật / Ngừng hàng loạt: mốc đang lưu Ở TƯƠNG LAI ⇒ mốc mới = mốc cũ + 1 tick (<c>Next(…, ctx.Now)</c>, không lùi về ctx.Now); hộp Sửa mở trước bị ERR-STATE.</summary>
    /// <param name="activate">true = Đặt Sử dụng; false = Đặt Ngừng sử dụng.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatTatLo_MocCuTuongLai_MocMoiVanTangNghiemNgat_HopSuaCuBiERR_STATE(bool activate)
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        _rig.Execute($"UPDATE \"Floor\" SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {floor}");
        var openedStamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Floor>(_rig.Request(FloorServiceRig.Dept1).Db, floor)!.Value;

        var request = new BatchActionRequest { SelectedIds = [floor] };
        var batch = activate
            ? await _rig.Request(FloorServiceRig.Dept1).Service.BatchActivateAsync(request)
            : await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(request);
        batch.Data!.SuccessIds.Should().Equal(floor);

        var newStamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Floor>(_rig.Request(FloorServiceRig.Dept1).Db, floor)!.Value;
        newStamp.Should().Be(openedStamp.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi / không đứng yên");

        var stale = FloorServiceRig.Edit(floor, "T01", "Tang 1b", 1, status: activate);
        stale.ExpectedUpdatedDate = openedStamp;
        var rejected = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
    }

    /// <summary>(A-140 C5) Sửa đổi HAI trường (Tên, Thứ tự) ⇒ đúng HAI dòng nhật ký «trường: cũ → mới» gắn ObjectId của tầng; gửi lại y nguyên ⇒ 0 dòng, không UPDATE (mốc giữ nguyên).</summary>
    [Fact]
    public async Task NhatKySua_DoiHaiTruong_DungHaiDong_KhongDoi_KhongDongNao()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);

        var last = LastLogId();
        var changed = await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T01", "Tang 1b", 5, status: true));
        changed.Status.Should().BeTrue(changed.Message);
        LogsAfter(last).Should().Equal($"{floor}|Tên: 'Tang 1' → 'Tang 1b'", $"{floor}|Thứ tự: 1 → 5");

        last = LastLogId();
        var before = _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id = {floor}");
        var same = await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T01", "Tang 1b", 5, status: true));
        same.Status.Should().BeTrue(same.Message);
        LogsAfter(last).Should().BeEmpty("không trường nào đổi ⇒ 0 dòng nhật ký");
        _rig.Rows($"SELECT UpdatedDate, UpdatedUser FROM \"Floor\" WHERE Id = {floor}").Should().Equal(before, "không đổi gì ⇒ không UPDATE");
    }

    /// <summary>Xoá: người khác SỬA chen giữa lúc nạp và lúc xoá (đã commit) ⇒ DELETE chạm 0 dòng, hàng CÒN ⇒ ERR-STATE, không xoá; người khác XOÁ chen ⇒ «Dữ liệu không tồn tại».</summary>
    [Fact]
    public async Task Xoa_HangBiSuaChen_ERR_STATE_HangBiXoaChen_NotFound()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var edited = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        var deleted = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T02", "Tang 2", 2);

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Floor\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {edited}");
        var raced = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(edited);
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage), "hàng CÒN ⇒ ERR-STATE, giao diện nạp lại");
        _rig.Rows($"SELECT Name FROM \"Floor\" WHERE Id = {edited}").Should().Equal("Nguoi khac");

        _rig.BeforeNextTransaction = db => db.Database.ExecuteSqlRaw($"DELETE FROM \"Floor\" WHERE Id = {deleted}");
        var gone = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(deleted);
        (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
    }
}
