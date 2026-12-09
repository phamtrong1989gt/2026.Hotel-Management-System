using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Dịch vụ vào chuẩn A-140 / A-141 (review danh mục đợt 2 — dev chốt theo đề xuất reviewer 2026-12-03, A-142):
/// khoá lạc quan của Sửa VÀ Đổi giá (thiếu / lệch mốc ⇒ ERR-STATE; ghi chen sau bước so mốc ⇒ concurrency token ⇒ ERR-STATE); Sửa nạp + kiểm chốt (BILL_TYPE_LOCKED / BOUND_TO_CONFIG…) TRONG giao dịch SERIALIZABLE;
/// Xoá đơn / Xoá lô đếm trong giao dịch SERIALIZABLE; bế tắc 1205 ⇒ ConcurrentWrite / CONCURRENT_WRITE; lô ghi cột đặt mốc bằng <c>Next(…, ctx.Now)</c>; «Đặt Sử dụng» đọc lại loại cha trong giao dịch của từng dòng.
/// </summary>
public sealed class ServiceStampAndIsolationTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _type;

    /// <summary>Đơn vị + loại dịch vụ Revenue của khách sạn 1.</summary>
    public ServiceStampAndIsolationTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<App.Modules.PMS.Application.DTO.ServiceDTO> OpenAsync(int id) => (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;

    private static ChangeServicePricingCommand Pricing(int id, decimal price, DateTime? stamp) => new() { Id = id, Price = price, TaxRate = 10, ServiceCharge = 5, IsNET = true, ExpectedUpdatedDate = stamp };

    /// <summary>Sửa: thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp cũ KHÔNG lặng lẽ bật lại.</summary>
    [Fact]
    public async Task Sua_MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        var opened = await OpenAsync(id);

        var missing = ServiceServiceRig.EditOf(opened);
        missing.ExpectedUpdatedDate = null;
        var noStamp = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(missing);
        (noStamp.Status, noStamp.Field, noStamp.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.ExpectedRequiredMessage));

        var first = ServiceServiceRig.EditOf(opened);
        first.Name = "Tien phong 1";
        var saved = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(first);
        saved.Status.Should().BeTrue(saved.Message);

        var stale = ServiceServiceRig.EditOf(opened);
        stale.Name = "Ten cua nguoi khac";
        var rejected = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Service\" WHERE Id = {id}").Should().Equal("Tien phong 1");

        var second = ServiceServiceRig.EditOf(saved.Data!);
        second.Name = "Tien phong 2";
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(second)).Status.Should().BeTrue("«Lưu» giữ hộp: lần hai dùng mốc của bản vừa lưu");

        var beforeBatch = await OpenAsync(id);
        (await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(ServiceServiceRig.EditOf(beforeBatch))).Field.Should().Be(CatalogEditStamp.Field);
        _rig.Rows($"SELECT Status FROM \"Service\" WHERE Id = {id}").Should().Equal("0");
    }

    /// <summary>Đổi giá (tiền): thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE; người khác ghi chen SAU bước so mốc (đầu giao dịch ghi) ⇒ concurrency token ⇒ ERR-STATE; giá giữ của người lưu trước.</summary>
    [Fact]
    public async Task DoiGia_MocLechVaGhiChen_ERR_STATE_KhongDeGia()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        var stamp0 = _rig.StampOf(id);

        (await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 120000, null))).Field.Should().Be(CatalogEditStamp.Field);
        (await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 120000, stamp0))).Status.Should().BeTrue();
        var stale = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 1000, stamp0));
        (stale.Status, stale.Field, stale.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Service\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
        var raced = await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 2000, _rig.StampOf(id)));
        (raced.Status, raced.Field, raced.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage), "ghi chen sau bước so mốc ⇒ UPDATE chạm 0 dòng ⇒ ERR-STATE");
        _rig.Rows($"SELECT Price FROM \"Service\" WHERE Id = {id}").Should().Equal("120000");
    }

    /// <summary>Sửa: BILL_TYPE_LOCKED và BOUND_TO_CONFIG được kiểm TRONG giao dịch SERIALIZABLE — liên kết sản phẩm / dòng gán chen vào ĐẦU giao dịch bị bắt, không ghi (dev chốt Q3, A-142).</summary>
    [Fact]
    public async Task Sua_ChotKhoaKiemTrongGiaoDichSerializable()
    {
        var items = _rig.SeedService(1, _type, "ITEMS", _unit, billType: 1);
        var bound = _rig.SeedService(1, _type, "BOUND", _unit);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"ProductsService\" (ProductId, ServiceId) VALUES (999, {items})");
        var toDefault = ServiceServiceRig.EditOf(await OpenAsync(items));
        toDefault.BillType = EBillType.Default;
        var billLocked = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(toDefault);
        (billLocked.Status, billLocked.Field).Should().Be((false, "BillType"), "liên kết sản phẩm chen vào ĐẦU giao dịch bị phép đếm TRONG giao dịch bắt (BILL_TYPE_LOCKED)");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"HotelServiceBinding\" (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser) VALUES (1, 'ROOM_DAY', {bound}, '2026-01-01 00:00:00', 0)");
        var stop = ServiceServiceRig.EditOf(await OpenAsync(bound));
        stop.Status = false;
        var boundLocked = await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(stop);
        (boundLocked.Status, boundLocked.Field).Should().Be((false, "Status"), "dòng gán chen vào ĐẦU giao dịch bị bản đọc lại TRONG giao dịch bắt (BOUND_TO_CONFIG)");
        _rig.Rows("SELECT Code, BillType, Status FROM \"Service\" ORDER BY Code").Should().Equal("BOUND|0|1", "ITEMS|1|1");
    }

    /// <summary>Xoá đơn SERIALIZABLE, nạp lại trong giao dịch; Xoá lô đếm / đọc dòng gán TRONG giao dịch lô SERIALIZABLE (dòng gán chen vào bị bắt ⇒ BOUND_TO_CONFIG, không xoá).</summary>
    [Fact]
    public async Task XoaDon_XoaLo_DemTrongGiaoDichSerializable()
    {
        var used = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "CO_GD");
        var free = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TRONG");
        _rig.SeedTransaction(1, used);

        _rig.Isolations.Clear();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(used)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"HotelServiceBinding\" (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser) VALUES (1, 'ROOM_DAY', {free}, '2026-01-01 00:00:00', 0)");
        var batch = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used, free], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("dòng gán chen vào giữa bị phép đọc TRONG giao dịch lô bắt (lessons #26)");
        batch.Data.Failed.Should().Contain(f => f.Id == free && f.Code == "BOUND_TO_CONFIG");
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Bế tắc 1205 ở Sửa / Đổi giá / Xoá ⇒ ConcurrentWrite, không ghi; ở Xoá lô / Đặt Sử dụng lô ⇒ mã CONCURRENT_WRITE (MapFailure).</summary>
    [Fact]
    public async Task BeTac_ConcurrentWrite_KhongGhi()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        var opened = await OpenAsync(id);

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var edit = ServiceServiceRig.EditOf(opened);
        edit.Name = "Doi ten";
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.ChangePricing(Pricing(id, 1, _rig.StampOf(id)))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(id)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);

        _rig.Execute($"UPDATE \"Service\" SET Status = 0 WHERE Id = {id}");
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var activate = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] });
        activate.Data!.Failed.Should().Contain(f => f.Id == id && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows("SELECT Name, Price, Status FROM \"Service\"").Should().Equal("Dich vu TP|100000|0");
    }

    /// <summary>«Đặt Sử dụng» hàng loạt: loại cha bị Ngừng sử dụng CHEN VÀO sau bước Validate ⇒ bản đọc lại trong giao dịch của dòng chặn (PARENT_INACTIVE_REENABLE), dịch vụ vẫn Ngừng (dev chốt Q2, A-142).</summary>
    [Fact]
    public async Task DatSuDungLo_LoaiChaNgungChenVao_BanDocLaiTrongPerRowChan()
    {
        var id = _rig.SeedService(1, _type, "TP", _unit, active: false);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"ServiceType\" SET Status = 0 WHERE Id = {_type}");
        var batch = await _rig.Request(ServiceServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] });
        batch.Data!.SuccessIds.Should().BeEmpty();
        batch.Data.Failed.Should().ContainSingle(f => f.Id == id && f.Code == "PARENT_INACTIVE_REENABLE");
        _rig.Rows($"SELECT Status FROM \"Service\" WHERE Id = {id}").Should().Equal("0");
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Bật / Ngừng / Đổi thuế suất hàng loạt: mốc đang lưu Ở TƯƠNG LAI ⇒ mốc mới vẫn tăng nghiêm ngặt (+1 tick) — <c>Next(…, ctx.Now)</c>; hộp Sửa mở trước bị ERR-STATE.</summary>
    /// <param name="action">0 = Đặt Sử dụng, 1 = Đặt Ngừng sử dụng, 2 = Đổi thuế suất.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Lo_MocCuTuongLai_MocMoiVanTangNghiemNgat(int action)
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        _rig.Execute($"UPDATE \"Service\" SET Status = {(action == 0 ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");
        var opened = await OpenAsync(id);
        var openedStamp = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var service = _rig.Request(ServiceServiceRig.Dept1).Service;
        var batch = action switch
        {
            0 => await service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] }),
            1 => await service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] }),
            _ => await service.BatchSetTaxRateAsync(new ServiceBatchRateRequest { SelectedIds = [id], Value = 8 }),
        };
        batch.Data!.SuccessIds.Should().Equal(id);

        _rig.StampOf(id).Should().Be(openedStamp.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi / không đứng yên");
        (await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(ServiceServiceRig.EditOf(opened))).Field.Should().Be(CatalogEditStamp.Field);
    }
}
