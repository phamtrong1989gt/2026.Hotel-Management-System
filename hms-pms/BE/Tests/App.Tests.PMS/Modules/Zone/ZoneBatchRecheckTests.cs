using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// A-145 (review toàn bộ danh mục, lô 2 — Zone): (1) lô «Đặt Ngừng sử dụng» đếm LẠI tầng / phòng đang Sử dụng trong giao dịch SERIALIZABLE của TỪNG dòng (PerRow tự bọc) — đóng nợ «Ngừng hàng loạt ↔ thêm con»;
/// (2) lô Bật / Ngừng đặt mốc bằng <c>CatalogEditStamp.Next(…, ctx.Now)</c> — mốc không lùi khi đồng hồ lệch; (3) Xoá gặp <c>DbUpdateConcurrencyException</c> đọc lại: còn ⇒ ERR-STATE (không còn báo «không tồn tại» sai).
/// </summary>
public sealed class ZoneBatchRecheckTests : IDisposable
{
    private const string FutureStamp = "2099-01-01 00:00:00";

    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Tầng đang Sử dụng được thêm SAU bước Validate (ngay đầu giao dịch của dòng) ⇒ phép đếm lại trong PerRow bắt được ⇒ CHILD_ACTIVE, khu vực vẫn Sử dụng; giao dịch của dòng là SERIALIZABLE.</summary>
    [Fact]
    public async Task NgungHangLoat_TangChenSauValidate_DemLaiTrongSerializable_CHILD_ACTIVE_KhongNgung()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var free = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"Floor\" (HotelId, ZoneId, Code, Name, \"Order\", Status, CreatedDate, CreatedUser) VALUES (1, {zone}, 'TX', 'Tang chen', 0, 1, '2026-01-01 00:00:00', 0)");

        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [zone, free] });

        batch.Data!.Failed.Should().ContainSingle(f => f.Id == zone && f.Code == "CHILD_ACTIVE" && f.Message == "Khu vực còn 1 tầng và 0 phòng đang Sử dụng, không thể ngừng sử dụng");
        batch.Data.SuccessIds.Should().Equal(free);
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id IN ({zone}, {free}) ORDER BY Id").Should().Equal("1", "0");
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable, "PerRow tự bọc giao dịch SERIALIZABLE (A-145)");
    }

    /// <summary>Bế tắc 1205 trong giao dịch của dòng ⇒ CONCURRENT_WRITE «ghi cùng lúc», khu vực giữ nguyên.</summary>
    [Fact]
    public async Task NgungHangLoat_Deadlock_ConcurrentWrite_KhongDoi()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();

        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [zone] });

        batch.Data!.SuccessIds.Should().BeEmpty();
        batch.Data.Failed.Should().ContainSingle(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite && f.Message == ResponseMessages.ConcurrentWrite);
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id = {zone}").Should().Equal("1");
    }

    /// <summary>Mốc đang lưu ở TƯƠNG LAI (đồng hồ máy khác lệch) ⇒ Ngừng / Bật hàng loạt vẫn làm mốc TĂNG (≥ mốc cũ + 1 tick), không lùi về <c>ctx.Now</c> — hộp Sửa đang mở với mốc cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task BatHangLoat_NgungHangLoat_MocKhongLui_KhiMocCuOTuongLai()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.Execute($"UPDATE \"Zone\" SET UpdatedDate = '{FutureStamp}' WHERE Id = {zone}");
        var future = new DateTime(2099, 1, 1);

        (await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [zone] })).Data!.SuccessIds.Should().Equal(zone);
        var afterDeactivate = Stamp(zone);
        afterDeactivate.Should().BeAfter(future, "Next(…, ctx.Now) không lùi mốc về giờ hiện tại");

        (await _rig.Request(ZoneServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [zone] })).Data!.SuccessIds.Should().Equal(zone);
        Stamp(zone).Should().BeAfter(afterDeactivate, "mỗi lần ghi lô mốc tăng ít nhất 1 tick");

        var stale = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = false, ExpectedUpdatedDate = future });
        (stale.Status, stale.Field).Should().Be((false, CatalogEditStamp.Field));
    }

    /// <summary>Người khác sửa khu vực giữa lúc Xoá nạp bản ghi và lúc DELETE (concurrency token) ⇒ đọc lại: còn ⇒ ERR-STATE, KHÔNG báo «Dữ liệu không tồn tại»; bản ghi còn nguyên. Id không có ⇒ «Dữ liệu không tồn tại».</summary>
    [Fact]
    public async Task Xoa_BiSuaChen_DocLai_Con_ERR_STATE_KhongPhaiKhongTonTai()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {zone}");

        var raced = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone);

        (raced.Status, raced.Message).Should().Be((false, CatalogEditStamp.StateChangedMessage));
        _rig.Count($"SELECT COUNT(*) FROM \"Zone\" WHERE Id = {zone}").Should().Be(1);

        var gone = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone + 1000);
        (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
    }

    private DateTime Stamp(int zone) => EditStampReader.Of<App.Modules.PMS.Domain.Zone>(_rig.Request(ZoneServiceRig.Dept1).Db, zone)!.Value;
}
