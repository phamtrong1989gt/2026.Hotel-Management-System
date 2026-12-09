using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (A-140 C2) Khoá lạc quan của Sửa loại phòng: thiếu / lệch mốc ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi; «Lưu» giữ hộp mở dùng mốc của bản vừa lưu.
/// (A-140 C3, lessons #26) Sửa / Xoá đơn SERIALIZABLE; Xoá hàng loạt đếm tham chiếu TRONG giao dịch lô (bản ghi chen vào giữa bị bắt).
/// </summary>
public sealed class RoomTypeStampAndIsolationTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static EditRoomTypeCommand Edit(int id, string code, string name, bool status, DateTime? stamp) => new() { Id = id, Code = code, Name = name, GuestNumber = 2, Order = 1, Status = status, ExpectedUpdatedDate = stamp };

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        var opened = (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetById(type)).Data!;
        var stamp0 = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var missing = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Standard 1", true, null));
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.ExpectedRequiredMessage));

        var saved = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Standard 1", true, stamp0));
        saved.Status.Should().BeTrue(saved.Message);

        var rejected = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Khac", true, stamp0));
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"RoomType\" WHERE Id = {type}").Should().Equal("Standard 1");

        var second = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Standard 2", true, saved.Data!.UpdatedDate));
        second.Status.Should().BeTrue(second.Message);

        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [type] })).Data!.SuccessIds.Should().Equal(type);
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Standard 2", true, second.Data!.UpdatedDate))).Field.Should().Be("ExpectedUpdatedDate");
        _rig.Rows($"SELECT Status FROM \"RoomType\" WHERE Id = {type}").Should().Equal("0");
    }

    /// <summary>Sửa / Xoá đơn SERIALIZABLE; Xoá hàng loạt: phòng thêm NGAY ĐẦU giao dịch lô bị phép đếm TRONG giao dịch bắt ⇒ IN_USE, không xoá.</summary>
    [Fact]
    public async Task Sua_XoaDon_XoaLo_DemTrongGiaoDichSerializable()
    {
        var used = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        var free = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX", "Deluxe");
        _rig.SeedRoom(1, used, "101", active: true);

        _rig.Isolations.Clear();
        (await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(Edit(free, "DLX", "Deluxe moi", true, null))).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(used)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES (1, 1, 1, {free}, '202', 0, 0, 1, '2026-01-01 00:00:00', 0)");
        var batch = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("phòng chen vào giữa bị phép đếm TRONG giao dịch lô bắt (lessons #26)");
        batch.Data.Failed.Should().Contain(f => f.Id == free && f.Code == "IN_USE");
        _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>(review N4) Người khác ghi chen SAU bước so mốc ⇒ concurrency token ⇒ ERR-STATE, không ghi. (N1) Deadlock 1205 ở Sửa / Xoá / Xoá lô ⇒ «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_VaDeadlock_ConcurrentWrite()
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"RoomType\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {type}");
        var raced = await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(Edit(type, "STD", "Chen", true, null));
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"RoomType\" WHERE Id = {type}").Should().Equal("Standard");

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(RoomTypeServiceRig.Dept1).EditStamped(Edit(type, "STD", "Standard B", false, null))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(type)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [type], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows("SELECT Name, Status FROM \"RoomType\"").Should().Equal("Standard|1");
    }

    /// <summary>
    /// Bật / Ngừng hàng loạt dùng <c>CatalogEditStamp.Next(…, ctx.Now)</c> (review RoomType 2026-12-02 mục 5): mốc đang lưu Ở TƯƠNG LAI (≥ giờ lô) ⇒ mốc mới VẪN tăng nghiêm ngặt (+1 tick),
    /// nên hộp Sửa mở trước (mốc cũ) bị ERR-STATE; gán <c>ctx.Now</c> trần sẽ làm mốc lùi và khoá lạc quan hỏng.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatchActivateVaDeactivate_MocCuTuongLai_MocMoiVanTangNghiemNgat_HopSuaCuBiERR_STATE(bool activate)
    {
        var type = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        _rig.Execute($"UPDATE \"RoomType\" SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {type}");
        var openedStamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.RoomType>(_rig.Request(RoomTypeServiceRig.Dept1).Db, type)!.Value;

        var request = new BatchActionRequest { SelectedIds = [type] };
        var batch = activate
            ? await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchActivateAsync(request)
            : await _rig.Request(RoomTypeServiceRig.Dept1).Service.BatchDeactivateAsync(request);
        batch.Data!.SuccessIds.Should().Equal(type);

        var newStamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.RoomType>(_rig.Request(RoomTypeServiceRig.Dept1).Db, type)!.Value;
        newStamp.Should().Be(openedStamp.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi / không đứng yên");

        var rejected = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(Edit(type, "STD", "Standard 2", activate, openedStamp));
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
    }
}
