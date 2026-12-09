using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (A-140 C2) Khoá lạc quan của Sửa tầng: thiếu / lệch mốc ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi; «Lưu» giữ hộp mở dùng mốc của bản vừa lưu.
/// (A-140 C3, decisions #15, lessons #26) Thêm tầng đọc lại Status khu vực TRONG giao dịch SERIALIZABLE; Sửa / Xoá đơn SERIALIZABLE; Xoá hàng loạt đếm phòng TRONG giao dịch lô.
/// </summary>
public sealed class FloorStampAndIsolationTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        var opened = (await _rig.Request(FloorServiceRig.Dept1).Service.GetById(floor)).Data!;
        var stamp0 = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var missing = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01", "Tang 1b", 1, status: true));
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.ExpectedRequiredMessage));

        var first = FloorServiceRig.Edit(floor, "T01", "Tang 1b", 1, status: true);
        first.ExpectedUpdatedDate = stamp0;
        var saved = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(first);
        saved.Status.Should().BeTrue(saved.Message);

        var stale = FloorServiceRig.Edit(floor, "T01", "Tang khac", 1, status: true);
        stale.ExpectedUpdatedDate = stamp0;
        var rejected = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Floor\" WHERE Id = {floor}").Should().Equal("Tang 1b");

        var again = FloorServiceRig.Edit(floor, "T01", "Tang 1c", 1, status: true);
        again.ExpectedUpdatedDate = saved.Data!.UpdatedDate;
        var second = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(again);
        second.Status.Should().BeTrue(second.Message);

        (await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [floor] })).Data!.SuccessIds.Should().Equal(floor);
        var reopen = FloorServiceRig.Edit(floor, "T01", "Tang 1c", 1, status: true);
        reopen.ExpectedUpdatedDate = second.Data!.UpdatedDate;
        (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(reopen)).Field.Should().Be("ExpectedUpdatedDate");
        _rig.Rows($"SELECT Status FROM \"Floor\" WHERE Id = {floor}").Should().Equal("0");
    }

    /// <summary>Thêm tầng: khu vực bị ngừng NGAY ĐẦU giao dịch ghi ⇒ bản đọc lại trong giao dịch chặn PARENT_INACTIVE, không ghi; giao dịch SERIALIZABLE (decisions #15).</summary>
    [Fact]
    public async Task Them_DocLaiKhuVucTrongGiaoDichSerializable()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET Status = 0 WHERE Id = {zone}");

        var created = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zone, "T01", "Tang 1"));

        created.Status.Should().BeFalse("khu vực ngừng chen vào giữa lúc kiểm và lúc ghi bị bản đọc lại TRONG giao dịch bắt");
        (created.Field, created.Message).Should().Be(("ZoneId", "Khu vực KV01 đã ngừng sử dụng"));
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(0);
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);
    }

    /// <summary>Sửa / Xoá đơn SERIALIZABLE; Xoá hàng loạt: phòng thêm NGAY ĐẦU giao dịch lô bị phép đếm TRONG giao dịch bắt ⇒ IN_USE, không xoá.</summary>
    [Fact]
    public async Task Sua_XoaDon_XoaLo_DemTrongGiaoDichSerializable()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var used = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        var free = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T02", "Tang 2", 2);
        _rig.SeedRoom(1, zone, used, "101", active: true);

        _rig.Isolations.Clear();
        (await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(free, "T02", "Tang 2 moi", 2, status: true))).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        (await _rig.Request(FloorServiceRig.Dept1).Service.Delete(used)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES (1, {zone}, {free}, 1, '202', 0, 0, 1, '2026-01-01 00:00:00', 0)");
        var batch = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("phòng chen vào giữa bị phép đếm TRONG giao dịch lô bắt (lessons #26)");
        batch.Data.Failed.Should().Contain(f => f.Id == free && f.Code == "IN_USE");
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>(review N4) Người khác ghi chen SAU bước so mốc ⇒ concurrency token ⇒ ERR-STATE, không ghi. (N1) Deadlock 1205 ở Thêm / Sửa / Xoá / Xoá lô ⇒ «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_VaDeadlock_ConcurrentWrite()
    {
        var zone = _rig.SeedZone(1, "KV01", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", 1);
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Floor\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {floor}");
        var raced = await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T01", "Tang chen", 1, status: true));
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Floor\" WHERE Id = {floor}").Should().Equal("Tang 1");

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zone, "T02", "Tang 2"))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(FloorServiceRig.Dept1).EditStamped(FloorServiceRig.Edit(floor, "T01", "Tang B", 1, status: false))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(FloorServiceRig.Dept1).Service.Delete(floor)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(FloorServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [floor], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows("SELECT Code, Name, Status FROM \"Floor\"").Should().Equal("T01|Tang 1|1");
    }
}
