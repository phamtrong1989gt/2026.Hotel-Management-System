using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (e) THAO TÁC HÀNG LOẠT (R-02-16-8/11/13/14; PRD 5.8–5.11, 9.17, 9.18): xử lý TỪNG dòng độc lập qua <c>BatchActionExecutor</c> THẬT — dòng bị chặn (Kho chính, kho xuất của dịch vụ đang Sử dụng, còn tham chiếu) nằm ở danh sách lỗi và các dòng khác vẫn chạy;
/// BatchDelete đòi <c>ConfirmIrreversible</c> + trần 100 dòng; BatchActivate bỏ qua dòng đã Sử dụng; nhật ký lô = MỘT dòng tổng kết; <c>CountReferencesBatch</c> nuôi hộp M6 (gồm cả dòng sẽ bị chặn).
/// </summary>
public sealed class WarehouseBatchTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>BatchDeactivate: dòng là kho xuất của dịch vụ đang Sử dụng thất bại USED_BY_ACTIVE_SERVICE nêu mã dịch vụ, dòng chỉ còn tham chiếu khác / dòng sạch / dòng đã ngừng vẫn xử lý, Id không còn ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchDeactivate_TungDongDocLap_DongKhoXuatDichVuBiChan_DongKhacVanXuLy()
    {
        var busy = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        var referenced = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-TANG", "Kho tầng");
        var clean = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-SACH", "Kho sạch");
        var stopped = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-NGUNG", "Kho ngừng");
        await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(stopped, "KHO-NGUNG", "Kho ngừng", isActive: false));
        _rig.SeedService(1, "DV-MINIBAR", busy, active: true);
        _rig.SeedService(1, "DV-GIAT-LA", busy, active: true);
        _rig.SeedTransactionItem(1, referenced);   // chỉ còn tham chiếu khác — không chặn ở máy chủ

        var result = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [busy, referenced, clean, stopped, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([referenced, clean, stopped], "dòng đã ngừng tính là xong (idempotent)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "USED_BY_ACTIVE_SERVICE" && f.Message == "Kho đang là kho xuất của dịch vụ DV-GIAT-LA, DV-MINIBAR; hãy đổi kho của dịch vụ trước");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code, IsActive FROM \"Warehouse\" ORDER BY Code").Should().Equal("KHO-BAR|1", "KHO-NGUNG|0", "KHO-SACH|0", "KHO-TANG|0");
        _rig.Rows($"SELECT UpdatedUser FROM \"Warehouse\" WHERE Id = {clean}").Should().Equal([WarehouseServiceRig.ActorId.ToString(System.Globalization.CultureInfo.InvariantCulture)], "dòng đổi được điền người sửa từ ctx.ActorId");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDeactivate Warehouse:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
    }

    /// <summary>BatchActivate: bật dòng Ngừng, dòng đã Sử dụng tính xong nhưng KHÔNG ghi lại (người sửa vẫn trống), Id không còn ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchActivate_BatDongNgung_BoQuaDongDaSuDung_IdLaNotFound_MotDongNhatKy()
    {
        var stopped = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var active = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(stopped, "KHO-A", "Kho A", isActive: false));

        var result = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active], "dòng đã Sử dụng cũng tính là xong (idempotent)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows($"SELECT IsActive FROM \"Warehouse\" WHERE Id = {stopped}").Should().Equal("1");
        _rig.Rows($"SELECT IsActive, IFNULL(UpdatedUser, '') FROM \"Warehouse\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate Warehouse:%'").Should().Be(1);
    }

    /// <summary>BatchDelete: thiếu <c>ConfirmIrreversible</c> / quá 100 dòng ⇒ từ chối, không xoá; dòng còn tham chiếu ở năm bảng ⇒ IN_USE đúng tổng, dòng sạch vẫn xoá (từng dòng độc lập), Id không còn ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran_DongConThamChieuInUse_DongSachVanXoa()
    {
        var withService = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var withTransfer = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        var clean = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-C", "Kho C");
        _rig.SeedService(1, "DV-1", withService, active: false);
        _rig.SeedStockMovement(1, withService);
        _rig.SeedStockTransfer(1, fromWarehouseId: withTransfer, toWarehouseId: withService);   // withService là ĐÍCH (+1), withTransfer là NGUỒN (1)

        var unconfirmed = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [clean] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");
        var tooMany = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(3, "hai lượt bị từ chối ⇒ không xoá gì");

        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete Warehouse:%'");   // hai lượt bị từ chối cũng được ghi một dòng mỗi lượt (executor)
        var result = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [withService, withTransfer, clean, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(clean);
        result.Data.Failed.Should().ContainSingle(f => f.Id == withService && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 3 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == withTransfer && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"Warehouse\" ORDER BY Code").Should().Equal("KHO-A", "KHO-B");
        (_rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete Warehouse:%'") - logsBefore).Should().Be(1, "MỘT dòng nhật ký tổng kết cho cả lô 4 Id (không từng dòng — A-67 chỉ cho thao tác đơn)");
    }

    /// <summary>CountReferencesBatch nuôi M6: chỉ dòng ĐANG Sử dụng, trả dòng có tham chiếu HOẶC là Kho chính HOẶC có dịch vụ đang dùng làm kho xuất (kèm cờ <c>IsMain</c> / <c>ActiveCount</c>), sắp theo Id; dòng sạch / dòng đã ngừng / Id không còn vắng mặt; rỗng hoặc quá trần ⇒ từ chối.</summary>
    [Fact]
    public async Task CountReferencesBatch_DongDangSuDung_ThamChieuHoacKhoChinhHoacKhoXuat_SapTheoId()
    {
        var main = _rig.SeedMainWarehouse(hotelId: 1);
        var busy = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        var referenced = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-TANG", "Kho tầng");
        var clean = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-SACH", "Kho sạch");
        var stopped = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-NGUNG", "Kho ngừng");
        _rig.SeedService(1, "DV-1", busy, active: true);
        _rig.SeedService(1, "DV-2", busy, active: false);
        _rig.SeedStockCount(1, referenced);
        _rig.SeedStockCount(1, stopped);
        await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(stopped, "KHO-NGUNG", "Kho ngừng", isActive: false));

        var counts = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [stopped, clean, referenced, busy, main, 9999] });

        counts.Data!.Select(x => (x.Code, x.Count, x.ActiveCount, x.IsMain)).Should().Equal(
            ("KHO_CHINH", 0, 0, true), ("KHO-BAR", 2, 1, false), ("KHO-TANG", 1, 0, false));   // KHO-SACH, KHO-NGUNG (đã ngừng), 9999 vắng mặt

        var empty = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [] });
        empty.Status.Should().BeFalse();
        var tooMany = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)] });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
    }
}
