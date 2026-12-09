using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// (A-140 C2) Khoá lạc quan của Sửa khu vực: mốc = <c>UpdatedDate ?? CreatedDate</c>, lệch theo tick ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi; «Lưu» giữ hộp mở dùng mốc của bản vừa lưu ⇒ lưu lần hai được.
/// (A-140 C3, lessons #26) Đếm tham chiếu của Xoá đơn / Xoá hàng loạt / Sửa nằm TRONG giao dịch SERIALIZABLE — đo bằng mức cô lập dịch vụ / bộ chạy lô xin.
/// </summary>
public sealed class ZoneStampAndIsolationTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp được; bật / tắt hàng loạt đổi mốc ⇒ hộp đang mở với mốc cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var opened = (await _rig.Request(ZoneServiceRig.Dept1).Service.GetById(zone)).Data!;
        var stamp0 = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var missing = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A1", Type = EZoneType.Hotel, Status = true });
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.ExpectedRequiredMessage));

        var first = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A1", Type = EZoneType.Hotel, Status = true, ExpectedUpdatedDate = stamp0 });
        first.Status.Should().BeTrue(first.Message);
        first.Data!.UpdatedDate!.Value.Ticks.Should().BeGreaterThan(stamp0.Ticks, "mốc mới luôn lớn hơn mốc cũ");

        // Người khác (hoặc hộp còn giữ mốc lúc mở) gửi lại mốc cũ ⇒ ERR-STATE, không ghi, không nhật ký.
        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");
        var stale = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu B", Type = EZoneType.Hotel, Status = true, ExpectedUpdatedDate = stamp0 });
        (stale.Status, stale.Field, stale.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Zone\" WHERE Id = {zone}").Should().Equal("Khu A1");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsBefore);

        // «Lưu» giữ hộp mở: giao diện thay dto bằng bản trả về ⇒ lần lưu thứ hai dùng mốc MỚI và được.
        var second = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A2", Type = EZoneType.Hotel, Status = true, ExpectedUpdatedDate = first.Data.UpdatedDate });
        second.Status.Should().BeTrue(second.Message);

        // Bật / tắt hàng loạt đổi mốc ⇒ hộp đang mở (mốc của «second») bị ERR-STATE thay vì lặng lẽ bật lại.
        (await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [zone] })).Data!.SuccessIds.Should().Equal(zone);
        var reopen = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = zone, Code = "KV01", Name = "Khu A2", Type = EZoneType.Hotel, Status = true, ExpectedUpdatedDate = second.Data!.UpdatedDate });
        reopen.Field.Should().Be("ExpectedUpdatedDate");
        _rig.Rows($"SELECT Status FROM \"Zone\" WHERE Id = {zone}").Should().Equal("0");
    }

    /// <summary>Xoá đơn, Xoá hàng loạt (ValidateInTransaction) và Sửa có đổi chạy giao dịch SERIALIZABLE; lượt Xoá bị từ chối không ghi dòng nào.</summary>
    [Fact]
    public async Task XoaDon_XoaLo_Sua_DeuSerializable()
    {
        var used = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        var free = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        _rig.SeedRoom(1, used, "101", active: true);

        _rig.Isolations.Clear();
        (await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = free, Code = "KV02", Name = "Khu B moi", Type = EZoneType.Hotel, Status = true })).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Sửa đếm / ghi trong giao dịch SERIALIZABLE");

        _rig.Isolations.Clear();
        (await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(used)).Status.Should().BeFalse();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Xoá đơn đếm trong giao dịch SERIALIZABLE");
        _rig.Count($"SELECT COUNT(*) FROM \"Zone\" WHERE Id = {used}").Should().Be(1);

        // Lô: một tầng của «free» được thêm NGAY ĐẦU giao dịch lô (sau bước kiểm trước giao dịch của bộ chạy lô) — đếm TRONG giao dịch (ValidateInTransaction) phải thấy nó ⇒ cả hai dòng IN_USE, không xoá dòng nào.
        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"Floor\" (HotelId, ZoneId, Code, Name, \"Order\", Status, CreatedDate, CreatedUser) VALUES (1, {free}, 'TX', 'Tang chen', 0, 1, '2026-01-01 00:00:00', 0)");
        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("tầng chen vào giữa bị phép đếm TRONG giao dịch bắt (lessons #26)");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == used && f.Code == "IN_USE");
        batch.Data.Failed.Should().ContainSingle(f => f.Id == free && f.Code == "IN_USE");
        _rig.Count("SELECT COUNT(*) FROM \"Zone\"").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable, "giao dịch lô chạy SERIALIZABLE");
    }

    /// <summary>(review N4) Người khác ghi chen SAU bước so mốc (UPDATE UpdatedDate ngay đầu giao dịch ghi) ⇒ concurrency token chạm 0 dòng ⇒ ERR-STATE, không ghi. (N1) Deadlock 1205 ở Sửa / Xoá / Xoá lô ⇒ «ghi cùng lúc», không ghi, không lỗi hệ thống.</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_VaDeadlock_ConcurrentWrite()
    {
        var zone = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Zone\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {zone}");
        var raced = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = zone, Code = "KV01", Name = "Khu chen", Type = EZoneType.Hotel, Status = true });
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Zone\" WHERE Id = {zone}").Should().Equal("Khu A");

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var edit = await _rig.Request(ZoneServiceRig.Dept1).EditStamped(new() { Id = zone, Code = "KV01", Name = "Khu B", Type = EZoneType.Hotel, Status = false });
        (edit.Status, edit.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(zone)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(ZoneServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [zone], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty();
        batch.Data.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite && f.Message == ResponseMessages.ConcurrentWrite);
        _rig.Rows($"SELECT Name, Status FROM \"Zone\" WHERE Id = {zone}").Should().Equal("Khu A|1");
    }
}
