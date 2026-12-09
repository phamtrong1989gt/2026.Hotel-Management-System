using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Product;

/// <summary>
/// Sản phẩm vào chuẩn A-140 / A-141 (review danh mục đợt 2 — dev chốt theo đề xuất reviewer 2026-12-03, A-142):
/// khoá lạc quan của Sửa VÀ Đổi giá (thiếu / lệch mốc ⇒ ERR-STATE, không ghi; «Lưu» lần hai dùng mốc của bản vừa lưu); Sửa / Xoá đơn SERIALIZABLE, đếm TRONG giao dịch; Xoá lô đếm trong giao dịch lô;
/// bế tắc 1205 ⇒ ConcurrentWrite / CONCURRENT_WRITE; lô bật / tắt đặt mốc bằng <c>Next(…, ctx.Now)</c>; «Đặt Sử dụng» đọc lại dịch vụ liên kết trong giao dịch của từng dòng.
/// </summary>
public sealed class ProductStampAndIsolationTests : IDisposable
{
    private readonly ProductServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<App.Modules.PMS.Application.DTO.ProductDTO> OpenAsync(int id) => (await _rig.Request(ProductServiceRig.Dept1).Service.GetById(id)).Data!;

    /// <summary>Sửa: thiếu mốc ⇒ từ chối; mốc cũ ⇒ ERR-STATE không ghi; mốc của bản vừa lưu ⇒ lưu tiếp; Ngừng hàng loạt đổi mốc ⇒ hộp cũ bị ERR-STATE.</summary>
    [Fact]
    public async Task Sua_MocLech_ERR_STATE_KhongGhi_LuuHaiLanDungMocMoi()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var opened = await OpenAsync(product.Id);

        var missing = ProductServiceRig.EditOf(opened);
        missing.ExpectedUpdatedDate = null;
        var noStamp = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(missing);
        (noStamp.Status, noStamp.Field, noStamp.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.ExpectedRequiredMessage));

        var first = ProductServiceRig.EditOf(opened);
        first.Name = "Bia 1";
        var saved = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(first);
        saved.Status.Should().BeTrue(saved.Message);

        var stale = ProductServiceRig.EditOf(opened);
        stale.Name = "Bia cua nguoi khac";
        var rejected = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Field, rejected.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Name FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("Bia 1");

        var second = ProductServiceRig.EditOf(saved.Data!);
        second.Name = "Bia 2";
        (await _rig.Request(ProductServiceRig.Dept1).Service.Edit(second)).Status.Should().BeTrue("«Lưu» giữ hộp: lần hai dùng mốc của bản vừa lưu");

        var beforeBatch = await OpenAsync(product.Id);
        (await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [product.Id] })).Data!.SuccessIds.Should().Equal(product.Id);
        var reenable = ProductServiceRig.EditOf(beforeBatch);
        (await _rig.Request(ProductServiceRig.Dept1).Service.Edit(reenable)).Field.Should().Be(CatalogEditStamp.Field, "hộp mở trước lô Ngừng KHÔNG được lặng lẽ bật lại sản phẩm");
        _rig.Rows($"SELECT Status FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("0");
    }

    /// <summary>Đổi giá (tiền): thiếu mốc ⇒ từ chối; mốc cũ sau khi người khác đổi giá ⇒ ERR-STATE, giá giữ của người lưu trước.</summary>
    [Fact]
    public async Task DoiGia_MocLech_ERR_STATE_KhongDeGia()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var opened = await OpenAsync(product.Id);

        var missing = ProductServiceRig.PricingOf(opened, 30000, 20000, false);
        missing.ExpectedUpdatedDate = null;
        (await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(missing)).Field.Should().Be(CatalogEditStamp.Field);

        (await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(opened, 30000, 20000, false))).Status.Should().BeTrue();
        var stale = await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(opened, 1000, 500, false));
        (stale.Status, stale.Field, stale.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
        _rig.Rows($"SELECT Price, ImportPrice FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("30000|20000");
    }

    /// <summary>Sửa / Xoá đơn SERIALIZABLE; UNIT_LOCKED đếm TRONG giao dịch (tham chiếu chen vào đầu giao dịch bị bắt); Xoá lô đếm TRONG giao dịch lô (IN_USE).</summary>
    [Fact]
    public async Task Sua_XoaDon_XoaLo_DemTrongGiaoDichSerializable()
    {
        var unit = _rig.SeedUnit("LON");
        var other = _rig.SeedUnit("CHAI");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var used = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var free = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "NUOC", false, minibar));

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES (1, {used.Id}, 1, 0, 1, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");
        var changeUnit = ProductServiceRig.EditOf(await OpenAsync(used.Id));
        changeUnit.UnitId = other;
        var locked = await _rig.Request(ProductServiceRig.Dept1).Service.Edit(changeUnit);
        (locked.Status, locked.Field).Should().Be((false, "UnitId"), "tham chiếu chen vào ĐẦU giao dịch bị phép đếm TRONG giao dịch bắt (UNIT_LOCKED)");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.SeedStockMovement(1, used.Id);   // tham chiếu chắc chắn (lượt Sửa bị chặn ở trên có thể đã rollback dòng chen vào)
        _rig.Isolations.Clear();
        (await _rig.Request(ProductServiceRig.Dept1).Service.Delete(used.Id)).Message.Should().StartWith("Không thể xoá vì đã có");
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable]);

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES (1, {free.Id}, 1, 0, 1, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");
        var batch = await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [used.Id, free.Id], ConfirmIrreversible = true });
        batch.Data!.SuccessIds.Should().BeEmpty("tham chiếu chen vào giữa bị phép đếm TRONG giao dịch lô bắt (lessons #26)");
        batch.Data.Failed.Should().Contain(f => f.Id == free.Id && f.Code == "IN_USE");
        _rig.Count("SELECT COUNT(*) FROM \"Product\"").Should().Be(2);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Bế tắc 1205 ở Sửa / Đổi giá / Xoá ⇒ «ghi cùng lúc» (ConcurrentWrite), không ghi; ở Xoá lô ⇒ mã CONCURRENT_WRITE (MapFailure).</summary>
    [Fact]
    public async Task BeTac_ConcurrentWrite_KhongGhi()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        var opened = await OpenAsync(product.Id);

        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var edit = ProductServiceRig.EditOf(opened);
        edit.Name = "Doi ten";
        (await _rig.Request(ProductServiceRig.Dept1).Service.Edit(edit)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ProductServiceRig.Dept1).Service.EditPricing(ProductServiceRig.PricingOf(opened, 1, 1, false))).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        (await _rig.Request(ProductServiceRig.Dept1).Service.Delete(product.Id)).Message.Should().Be(ResponseMessages.ConcurrentWrite);
        _rig.InsideNextTransaction = _ => throw new App.Tests.PMS.Modules.Complaint.FakeDeadlockException();
        var batch = await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [product.Id], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows("SELECT Name, Price FROM \"Product\"").Should().Equal("San pham BIA|25000");
    }

    /// <summary>«Đặt Sử dụng» hàng loạt: dịch vụ liên kết bị Ngừng sử dụng CHEN VÀO sau bước Validate ⇒ bản đọc lại trong giao dịch của dòng chặn (SERVICE_INVALID), sản phẩm vẫn Ngừng (dev chốt Q2, A-142).</summary>
    [Fact]
    public async Task DatSuDungLo_DichVuNgungChenVao_BanDocLaiTrongPerRowChan()
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        _rig.Execute($"UPDATE \"Product\" SET Status = 0 WHERE Id = {product.Id}");

        _rig.Isolations.Clear();
        _rig.InsideNextTransaction = db => db.Database.ExecuteSqlRaw($"UPDATE \"Service\" SET Status = 0 WHERE Id = {minibar}");
        var batch = await _rig.Request(ProductServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [product.Id] });
        batch.Data!.SuccessIds.Should().BeEmpty();
        batch.Data.Failed.Should().ContainSingle(f => f.Id == product.Id && f.Code == "SERVICE_INVALID");
        _rig.Rows($"SELECT Status FROM \"Product\" WHERE Id = {product.Id}").Should().Equal("0");
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable);
    }

    /// <summary>Bật / Ngừng hàng loạt: mốc đang lưu Ở TƯƠNG LAI ⇒ mốc mới vẫn tăng nghiêm ngặt (+1 tick) — <c>Next(…, ctx.Now)</c>, không gán <c>ctx.Now</c> trần; hộp Sửa mở trước bị ERR-STATE.</summary>
    /// <param name="activate">true = Đặt Sử dụng, false = Đặt Ngừng sử dụng.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatLo_MocCuTuongLai_MocMoiVanTangNghiemNgat(bool activate)
    {
        var unit = _rig.SeedUnit("LON");
        var minibar = _rig.SeedService(1, "MINIBAR");
        var product = await _rig.CreateAsync(ProductServiceRig.Dept1, ProductServiceRig.New(unit, "BIA", false, minibar));
        _rig.Execute($"UPDATE \"Product\" SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {product.Id}");
        var opened = await OpenAsync(product.Id);
        var openedStamp = CatalogEditStamp.Of(opened.UpdatedDate, opened.CreatedDate);

        var request = new BatchActionRequest { SelectedIds = [product.Id] };
        var batch = activate
            ? await _rig.Request(ProductServiceRig.Dept1).Service.BatchActivateAsync(request)
            : await _rig.Request(ProductServiceRig.Dept1).Service.BatchDeactivateAsync(request);
        batch.Data!.SuccessIds.Should().Equal(product.Id);

        var newStamp = App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Product>(_rig.Request(ProductServiceRig.Dept1).Db, product.Id)!.Value;
        newStamp.Should().Be(openedStamp.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi / không đứng yên");
        (await _rig.Request(ProductServiceRig.Dept1).Service.Edit(ProductServiceRig.EditOf(opened))).Field.Should().Be(CatalogEditStamp.Field);
    }
}
