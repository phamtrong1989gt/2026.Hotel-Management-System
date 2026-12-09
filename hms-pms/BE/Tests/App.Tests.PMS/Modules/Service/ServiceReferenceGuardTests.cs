using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Chặn theo tham chiếu (DC-12): xoá chặn khi còn giao dịch / phiếu thu / đang gán cấu hình (R-02-10-36/37), ngừng sử dụng chặn khi đang gán nhưng cho phép khi chỉ còn giao dịch (R-02-10-35),
/// khoá thuộc tính IsCash / BillType (R-02-10-20/26), bật Discount khi đang gán (R-02-10-23). Mỗi ca có cạnh biên: đếm 0, chỉ còn liên kết sản phẩm.
/// </summary>
public sealed class ServiceReferenceGuardTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();
    private readonly int _unit;
    private readonly int _type;

    public ServiceReferenceGuardTests()
    {
        _unit = _rig.SeedUnit("DEM", "Dem");
        _type = _rig.SeedType(1, "PHONG", 0, requireRoom: true);
    }

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_ChanKhiConGiaoDichHoacPhieuThu_NeuSoLuong_ChoXoaKhiDemBangKhong()
    {
        var withTransactions = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "CO_GD");
        var withReceipt = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "CO_PT");
        var free = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TRONG");
        _rig.SeedTransaction(1, withTransactions);
        _rig.SeedTransaction(1, withTransactions);
        _rig.SeedReceipt(1, withReceipt);

        var a = await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(withTransactions);
        var b = await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(withReceipt);
        var c = await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(free);

        (a.Status, a.Message).Should().Be((false, "Không thể xoá vì đã có 2 bản ghi khác sử dụng"));
        (b.Status, b.Message).Should().Be((false, "Không thể xoá vì đã có 1 bản ghi khác sử dụng"));
        c.Status.Should().BeTrue(c.Message);
        _rig.Rows("SELECT Code FROM \"Service\" ORDER BY Code").Should().Equal("CO_GD", "CO_PT");
    }

    [Fact]
    public async Task Xoa_ChanKhiDangGanCauHinh_NeuMaCauHinh()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, id);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(id);

        (response.Status, response.Message).Should().Be((false, "Dịch vụ đang được gán cho cấu hình ROOM_DAY; hãy bỏ gán trước"));
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(1);
    }

    [Fact]
    public async Task Xoa_ChiConLienKetSanPham_VanXoaDuoc_XoaCungDongProductsService()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        var other = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP2");
        _rig.SeedProductLink(1, id);
        _rig.SeedProductLink(2, id);
        _rig.SeedProductLink(1, other);

        var response = await _rig.Request(ServiceServiceRig.Dept1).Service.Delete(id);

        response.Status.Should().BeTrue(response.Message);
        _rig.Count("SELECT COUNT(*) FROM \"ProductsService\" WHERE ServiceId = " + id).Should().Be(0, "xoá thật thì các dòng ProductsService của dịch vụ bị xoá cùng (R-02-10-37)");
        _rig.Count("SELECT COUNT(*) FROM \"ProductsService\" WHERE ServiceId = " + other).Should().Be(1, "dòng của dịch vụ khác không bị đụng");
    }

    [Fact]
    public async Task NgungSuDung_ChanKhiDangGan_NhungChoPhepKhiChiConGiaoDich()
    {
        var bound = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "DANG_GAN");
        var used = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "DA_DUNG");
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, bound);
        _rig.SeedTransaction(1, used);

        var deactivateBound = await EditStatus(bound, false);
        var deactivateUsed = await EditStatus(used, false);

        (deactivateBound.Status, deactivateBound.Field, deactivateBound.Message).Should().Be((false, "Status", "Dịch vụ đang được gán cho cấu hình ROOM_DAY; hãy bỏ gán trước"));
        deactivateUsed.Status.Should().BeTrue("còn giao dịch ⇒ ngừng được (cảnh báo xác nhận là bước giao diện — R-02-10-35)");
        _rig.Rows("SELECT Code, Status FROM \"Service\" ORDER BY Code").Should().Equal("DANG_GAN|1", "DA_DUNG|0");
    }

    private async Task<PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.ServiceDTO>> EditStatus(int id, bool status)
    {
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var edit = ServiceServiceRig.EditOf(current);
        edit.Status = status;
        return await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit);
    }

    [Fact]
    public async Task DoiIsCash_ChanKhiDaCoThamChieu_ChoPhepKhiChuaCo()
    {
        var payment = _rig.SeedType(1, "TIEN", 1, paymentKind: 0);
        var used = await _rig.CreatePaymentAsync(ServiceServiceRig.Dept1, payment, "DA_DUNG", isCash: true);
        var free = await _rig.CreatePaymentAsync(ServiceServiceRig.Dept1, payment, "CHUA_DUNG", isCash: true);
        _rig.SeedTransaction(1, used);

        var blocked = await FlipCash(used);
        var allowed = await FlipCash(free);

        (blocked.Status, blocked.Field, blocked.Message).Should().Be((false, "IsCash", "Không thể đổi vì đã có 1 bản ghi khác sử dụng"));
        allowed.Status.Should().BeTrue(allowed.Message);
        _rig.Rows("SELECT Code, IsCash, RequirePaymentRef FROM \"Service\" ORDER BY Code").Should().Equal("CHUA_DUNG|0|0", "DA_DUNG|1|0");   // đổi IsCash đổi điều kiện của RequirePaymentRef (R-02-10-28)
    }

    private async Task<PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.ServiceDTO>> FlipCash(int id)
    {
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var edit = ServiceServiceRig.EditOf(current);
        edit.IsCash = false;
        edit.RequirePaymentRef = null;
        return await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit);
    }

    [Fact]
    public async Task DoiBillType_1Sang0ChanKhiConSanPham_0Sang1ChanKhiDangGan_BatDiscountChanKhiDangGan()
    {
        var items = _rig.SeedService(1, _type, "ITEMS", _unit, billType: 1);
        var plain = _rig.SeedService(1, _type, "PLAIN", _unit);
        var bound = _rig.SeedService(1, _type, "BOUND", _unit);
        _rig.SeedProductLink(1, items);
        _rig.SeedProductLink(2, items);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, bound);

        var toDefault = await Edit(items, e => e.BillType = EBillType.Default);
        var toItemsBound = await Edit(bound, e => e.BillType = EBillType.BillItems);
        var discountBound = await Edit(bound, e => e.IsDiscountTrans = true);
        var toItemsFree = await Edit(plain, e => e.BillType = EBillType.BillItems);

        (toDefault.Status, toDefault.Message).Should().Be((false, "Không thể đổi vì còn 2 sản phẩm liên kết; hãy gỡ liên kết ở sản phẩm trước"));
        (toItemsBound.Status, toItemsBound.Field).Should().Be((false, "BillType"));
        (discountBound.Status, discountBound.Message).Should().Be((false, "Dịch vụ đang được gán cho cấu hình ROOM_DAY nên không thể là giao dịch giảm giá"));
        toItemsFree.Status.Should().BeTrue(toItemsFree.Message);

        _rig.Execute($"DELETE FROM \"ProductsService\" WHERE ServiceId = {items}");
        var toDefaultFree = await Edit(items, e => e.BillType = EBillType.Default);
        toDefaultFree.Status.Should().BeTrue("đếm 0 sản phẩm ⇒ đổi 1 sang 0 được", toDefaultFree.Message);
    }

    private async Task<PTCore.Domain.Core.APIResponse<App.Modules.PMS.Application.DTO.ServiceDTO>> Edit(int id, Action<App.Modules.PMS.Application.Command.EditServiceCommand> change)
    {
        var current = (await _rig.Request(ServiceServiceRig.Dept1).Service.GetById(id)).Data!;
        var edit = ServiceServiceRig.EditOf(current);
        change(edit);
        return await _rig.Request(ServiceServiceRig.Dept1).Service.Edit(edit);
    }

    [Fact]
    public async Task DoiDiscount_GhiNhatKy_BillTypeVeDefaultXoaKho_BatLaiCanKhoXuatDangSuDung()
    {
        var warehouse = _rig.SeedWarehouse(1, "KHO");
        var id = _rig.SeedService(1, _type, "ITEMS", _unit, billType: 1, warehouseId: warehouse);

        (await Edit(id, e => e.IsDiscountTrans = true)).Status.Should().BeFalse("đang BillItems ⇒ không bật Discount được (R-02-10-23a)");
        (await Edit(id, e => e.BillType = EBillType.Default)).Status.Should().BeTrue();
        _rig.Count($"SELECT COUNT(*) FROM \"Service\" WHERE Id = {id} AND WarehouseId IS NULL").Should().Be(1, "đổi 1 → 0 ⇒ WarehouseId về trống (R-02-10-20)");
        (await Edit(id, e => e.IsDiscountTrans = true)).Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Giao dịch Discount: Không → Có'").Should().Be(1, "đổi IsDiscountTrans ghi nhật ký (R-02-10-22)");

        var withWarehouse = _rig.SeedService(1, _type, "ITEMS2", _unit, billType: 1, warehouseId: warehouse, active: false);
        _rig.Execute($"UPDATE \"Warehouse\" SET IsActive = 0 WHERE Id = {warehouse}");
        var reenable = await Edit(withWarehouse, e => e.Status = true);
        (reenable.Status, reenable.Field, reenable.Message).Should().Be((false, "WarehouseId", "Hãy đổi kho xuất của dịch vụ trước"));
        var otherWarehouse = _rig.SeedWarehouse(1, "KHO2");
        (await Edit(withWarehouse, e => { e.Status = true; e.WarehouseId = otherWarehouse; })).Status.Should().BeTrue("đổi kho xuất sang kho đang Sử dụng trong cùng lần Lưu thì bật lại được (R-02-10-31)");
    }

    [Fact]
    public async Task CountReferences_GomBaBang_VaDongGanCoActiveCountChan()
    {
        var id = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TP");
        _rig.SeedTransaction(1, id);
        _rig.SeedReceipt(1, id);
        _rig.SeedBinding(1, HotelServiceBindingCodes.RoomDay, id);
        _rig.SeedProductLink(1, id);   // ProductsService KHÔNG tính (R-02-10-37)

        var items = (await _rig.Request(ServiceServiceRig.Dept1).Service.CountReferences(id)).Data!;
        var batch = (await _rig.Request(ServiceServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [id] })).Data!;

        items.Select(i => (i.TableName, i.Count, i.ActiveCount, i.BindingCode)).Should().Equal(
            ("Transaction", 1, 0, (string?)null), ("PartnerReceipt", 1, 0, null), ("HotelServiceBinding", 1, 1, "ROOM_DAY"));
        var row = batch.Should().ContainSingle().Subject;
        (row.Count, row.ActiveCount, row.BindingCode).Should().Be((3, 1, "ROOM_DAY"));

        var free = await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, _type, _unit, "TRONG");
        (await _rig.Request(ServiceServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [free] })).Data.Should().BeEmpty("dòng đếm 0 ⇒ danh sách rỗng ⇒ giao diện gọi thẳng BatchDeactivate");
    }
}
