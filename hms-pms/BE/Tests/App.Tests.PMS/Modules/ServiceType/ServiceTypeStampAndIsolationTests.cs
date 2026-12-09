using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ServiceType;

/// <summary>
/// (A-140 C2) Khoá lạc quan của Sửa loại dịch vụ: thiếu / lệch mốc ⇒ ERR-STATE (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi; «Lưu» giữ hộp mở dùng mốc của bản vừa lưu.
/// (A-140 C3, lessons #26) Sửa (KEY_ATTRIBUTE_LOCKED / HAS_ACTIVE_CHILD) / Xoá đơn SERIALIZABLE; Xoá hàng loạt đếm dịch vụ TRONG giao dịch lô.
/// </summary>
public sealed class ServiceTypeStampAndIsolationTests : IDisposable
{
    private readonly ServiceTypeRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        using var setup = _rig.As(ServiceTypeRig.Dept1);
        var id = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu"));

        using var a = _rig.As(ServiceTypeRig.Dept1);
        var opened = (await a.Service.GetById(id)).Data!;
        var stamp0 = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);
        var edit = await a.UnchangedEditAsync(id);
        edit.Name = "Doanh thu 1";

        var missing = await a.Service.Edit(edit);
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.ExpectedRequiredMessage));

        edit.ExpectedUpdatedDate = stamp0;
        var saved = await a.Service.Edit(edit);
        saved.Status.Should().BeTrue(saved.Message + " " + a.Errors);

        using var b = _rig.As(ServiceTypeRig.Dept1);
        var stale = await b.UnchangedEditAsync(id);
        stale.Name = "Khac";
        stale.ExpectedUpdatedDate = stamp0;
        var rejected = await b.Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, "ExpectedUpdatedDate", CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM ServiceType WHERE Id = {id}").Should().Equal("Doanh thu 1");

        using var c = _rig.As(ServiceTypeRig.Dept1);
        var again = await c.UnchangedEditAsync(id);
        again.Name = "Doanh thu 2";
        again.ExpectedUpdatedDate = saved.Data!.UpdatedDate;
        var second = await c.Service.Edit(again);
        second.Status.Should().BeTrue(second.Message);

        using (var batch = _rig.As(ServiceTypeRig.Dept1))
            (await batch.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        using var d = _rig.As(ServiceTypeRig.Dept1);
        var reopen = await d.UnchangedEditAsync(id);
        reopen.Status = true;
        reopen.ExpectedUpdatedDate = second.Data!.UpdatedDate;
        (await d.Service.Edit(reopen)).Field.Should().Be("ExpectedUpdatedDate");
        _rig.Rows($"SELECT Status FROM ServiceType WHERE Id = {id}").Should().Equal("0");
    }

    /// <summary>Sửa / Xoá đơn SERIALIZABLE; Xoá hàng loạt: dịch vụ thêm NGAY ĐẦU giao dịch lô bị phép đếm TRONG giao dịch bắt ⇒ IN_USE, không xoá.</summary>
    [Fact]
    public async Task Sua_XoaDon_XoaLo_DemTrongGiaoDichSerializable()
    {
        int used, free;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
        {
            used = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu 1"));
            free = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT02", "Doanh thu 2"));
        }
        _rig.AddService(ServiceTypeRig.Hotel1, used, "S1", active: true);

        _rig.Isolations.Clear();
        using (var edit = _rig.As(ServiceTypeRig.Dept1))
        {
            var command = await edit.UnchangedEditAsync(free);
            command.Name = "Doanh thu 2 moi";
            (await edit.EditStamped(command)).Status.Should().BeTrue();
        }
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        using (var remove = _rig.As(ServiceTypeRig.Dept1))
            (await remove.Service.Delete(used)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw(
            "INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, Status, CreatedDate, CreatedUser) " +
            $"VALUES ({ServiceTypeRig.Hotel1}, {free}, 'S2', 'S2', 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, '2026-01-01 00:00:00', 0)");
        using var request = _rig.As(ServiceTypeRig.Dept1);
        var batch = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("dịch vụ chen vào giữa bị phép đếm TRONG giao dịch lô bắt (lessons #26)");
        batch.Data.Failed.Should().Contain(f => f.Id == free && f.Code == "IN_USE");
        _rig.Count("SELECT COUNT(*) FROM ServiceType").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>(review N4) Người khác ghi chen SAU bước so mốc ⇒ concurrency token ⇒ ERR-STATE, không ghi. (N1) Deadlock 1205 ở Sửa / Xoá / Xoá lô ⇒ «ghi cùng lúc», không ghi.</summary>
    [Fact]
    public async Task GhiChenSauKhiSoMoc_ERR_STATE_VaDeadlock_ConcurrentWrite()
    {
        int id;
        using (var setup = _rig.As(ServiceTypeRig.Dept1))
            id = await setup.CreateAsync(ServiceTypeRequest.Revenue("DT01", "Doanh thu"));

        using (var a = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await a.UnchangedEditAsync(id);
            edit.Name = "Chen";
            _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE ServiceType SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
            var raced = await a.EditStamped(edit);
            (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        }
        _rig.Rows($"SELECT Name FROM ServiceType WHERE Id = {id}").Should().Equal("Doanh thu");

        using (var b = _rig.As(ServiceTypeRig.Dept1))
        {
            var edit = await b.UnchangedEditAsync(id);
            edit.Status = false;
            _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
            (await b.EditStamped(edit)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        }
        using (var c = _rig.As(ServiceTypeRig.Dept1))
        {
            _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
            (await c.Service.Delete(id)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        }
        using (var d = _rig.As(ServiceTypeRig.Dept1))
        {
            _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
            var batch = await d.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
            batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        }
        _rig.Rows("SELECT Name, Status FROM ServiceType").Should().Equal("Doanh thu|1");
    }
}
