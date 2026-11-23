using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (d) CHẶN THEO THAM CHIẾU (R-02-16-11/12/14; DC-12): (b) kho là kho xuất của dịch vụ ĐANG Sử dụng ⇒ Ngừng sử dụng bị chặn USED_BY_ACTIVE_SERVICE, nêu TỐI ĐA 10 mã (+ «và N dịch vụ khác»), dịch vụ đã ngừng KHÔNG chặn;
/// (c) DC-12 đếm NĂM bảng (Service · TransactionItem · StockMovement · StockCount · StockTransfer — hai cột kho nguồn / đích, cột NULL không tính) — chỉ cảnh báo ở giao diện nên Sửa KHÔNG bị chặn ở máy chủ, nhưng Xoá bị chặn IN_USE kèm đúng tổng.
/// Đếm qua repository CÓ PHẠM VI nên bốn bảng chi-doc chỉ tính hàng của khách sạn của vai trò. Dữ liệu nạp bằng SQL thô (module #15 / MOD-08 / MOD-12 chưa có).
/// </summary>
public sealed class WarehouseReferenceGuardTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Kho xuất của dịch vụ đang Sử dụng: Sửa tắt bị chặn dưới ô Trạng thái nêu mã dịch vụ theo Mã tăng dần, ≤ 10 mã kèm «và N dịch vụ khác»; dịch vụ ĐÃ NGỪNG không chặn; bật lại làm được ngay.</summary>
    [Fact]
    public async Task NgungSuDung_LaKhoXuatCuaDichVuDangSuDung_USED_BY_ACTIVE_SERVICE_NeuToiDa10Ma()
    {
        var busy = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        var quiet = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-TANG", "Kho tầng");
        var small = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-NHO", "Kho nhỏ");
        for (var i = 12; i >= 1; i--)   // 12 dịch vụ đang Sử dụng — nạp NGƯỢC để kiểm sắp theo Mã
            _rig.SeedService(1, "DV" + i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture), busy, active: true);
        _rig.SeedService(1, "DV-NGUNG", quiet, active: false);   // dịch vụ đã ngừng — chỉ tính vào tổng tham chiếu, KHÔNG chặn
        _rig.SeedService(1, "DV-A", small, active: true);
        _rig.SeedService(1, "DV-B", small, active: true);

        var blocked = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(busy, "KHO-BAR", "Kho quầy bar", isActive: false));
        blocked.Status.Should().BeFalse();
        blocked.Field.Should().Be("IsActive");
        blocked.Message.Should().Be("Kho đang là kho xuất của dịch vụ DV01, DV02, DV03, DV04, DV05, DV06, DV07, DV08, DV09, DV10 và 2 dịch vụ khác; hãy đổi kho của dịch vụ trước");
        _rig.Rows($"SELECT IsActive FROM \"Warehouse\" WHERE Id = {busy}").Should().Equal("1");

        var fewCodes = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(small, "KHO-NHO", "Kho nhỏ", isActive: false));
        fewCodes.Message.Should().Be("Kho đang là kho xuất của dịch vụ DV-A, DV-B; hãy đổi kho của dịch vụ trước", "≤ 10 mã ⇒ không có «và N dịch vụ khác»");

        var stoppedServiceOnly = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(quiet, "KHO-TANG", "Kho tầng", isActive: false));
        stoppedServiceOnly.Status.Should().BeTrue("chỉ còn dịch vụ ĐÃ NGỪNG ⇒ máy chủ không chặn (cảnh báo M4 là của giao diện)");

        var reactivate = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(quiet, "KHO-TANG", "Kho tầng", isActive: true));
        reactivate.Status.Should().BeTrue("bật lại làm được ngay, không điều kiện");
    }

    /// <summary>DC-12 đếm năm bảng: CountReferences nêu đúng bảng + số theo thứ tự cố định, StockTransfer tính theo HÀNG (kho là nguồn HOẶC đích), TransactionItem.WarehouseId NULL không tính, hàng khách sạn khác không tính; Service mang ActiveCount + ActiveCodes.</summary>
    [Fact]
    public async Task CountReferences_NamBang_StockTransferTheoHang_CotNullKhongTinh_ServiceKemActiveCodes()
    {
        var target = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var peer = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        _rig.SeedService(1, "DV-2", target, active: true);
        _rig.SeedService(1, "DV-1", target, active: true);
        _rig.SeedService(1, "DV-3", target, active: false);
        _rig.SeedService(1, "DV-KHAC", null, active: true);   // dịch vụ không khai kho xuất — không tính
        _rig.SeedTransactionItem(1, target);
        _rig.SeedTransactionItem(1, null);                    // WarehouseId NULL — không tính
        _rig.SeedTransactionItem(2, target);                  // khách sạn khác — không tính
        _rig.SeedStockMovement(1, target);
        _rig.SeedStockMovement(1, target);
        _rig.SeedStockCount(1, target);
        _rig.SeedStockTransfer(1, fromWarehouseId: target, toWarehouseId: peer);   // target là NGUỒN
        _rig.SeedStockTransfer(1, fromWarehouseId: peer, toWarehouseId: target);   // target là ĐÍCH
        _rig.SeedStockTransfer(1, fromWarehouseId: peer, toWarehouseId: peer + 100);   // không liên quan target

        var refs = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferences(target);

        refs.Data!.Select(r => (r.TableName, r.Count, r.ActiveCount)).Should().Equal(
            ("Service", 3, 2), ("TransactionItem", 1, 0), ("StockMovement", 2, 0), ("StockCount", 1, 0), ("StockTransfer", 2, 0));
        refs.Data[0].ActiveCodes.Should().Equal("DV-1", "DV-2");
        refs.Data.Skip(1).Should().OnlyContain(r => r.ActiveCodes.Count == 0);

        var peerRefs = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferences(peer);
        peerRefs.Data!.Select(r => (r.TableName, r.Count)).Should().Equal([("StockTransfer", 3)], "kho phụ chỉ có phiếu chuyển kho: là đích của một phiếu và nguồn của hai phiếu — bảng không có hàng vắng mặt");
    }

    /// <summary>Xoá: còn tham chiếu ở BẤT KỲ bảng nào (kể cả chỉ là phiếu chuyển kho ở cột kho ĐÍCH) ⇒ IN_USE kèm đúng TỔNG các bảng, giữ bản ghi; sau khi hết tham chiếu thì xoá thật được; chỉ còn dịch vụ đã ngừng vẫn chặn xoá (mọi trạng thái).</summary>
    [Fact]
    public async Task Xoa_ConThamChieu_IN_USE_DungTongNamBang_HetThamChieuThiXoaDuoc()
    {
        var target = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var peer = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        var free = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-C", "Kho C");
        _rig.SeedService(1, "DV-1", target, active: false);   // đã ngừng — vẫn chặn xoá
        _rig.SeedTransactionItem(1, target);
        _rig.SeedStockMovement(1, target);
        _rig.SeedStockCount(1, target);
        _rig.SeedStockTransfer(1, fromWarehouseId: peer, toWarehouseId: target);   // chỉ là kho ĐÍCH

        var blocked = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(target);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 5 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"Warehouse\" WHERE Id = {target}").Should().Be(1, "giữ bản ghi khi còn tham chiếu");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Xóa kho%'").Should().Be(0, "chặn ⇒ không ghi nhật ký xoá");

        var onlyTransfer = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(peer);
        onlyTransfer.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng", "kho NGUỒN của phiếu chuyển cũng được đếm");

        var removeFree = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(free);
        removeFree.Status.Should().BeTrue();
        _rig.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'Xóa kho%'").Should().Equal("Xóa kho: 'Kho C' (mã 'KHO-C')");

        _rig.Execute("DELETE FROM \"Service\"; DELETE FROM \"TransactionItem\"; DELETE FROM \"StockMovement\"; DELETE FROM \"StockCount\"; DELETE FROM \"StockTransfer\";");
        var removeTarget = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(target);
        removeTarget.Status.Should().BeTrue("hết tham chiếu ⇒ xoá thật");
        _rig.Rows("SELECT Code FROM \"Warehouse\" ORDER BY Code").Should().Equal("KHO-B");
    }

    /// <summary>Sửa tắt kho chỉ còn tham chiếu KHÁC (giao dịch / sổ kho / kiểm kê / chuyển kho, không có dịch vụ đang dùng) KHÔNG bị máy chủ chặn — không ép cờ xác nhận (decisions.md #13; Q2) — và ghi nhật ký trạng thái cũ → mới.</summary>
    [Fact]
    public async Task NgungSuDung_ChiConThamChieuKhac_KhongEpXacNhan_GhiNhatKy()
    {
        var target = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        _rig.SeedTransactionItem(1, target);
        _rig.SeedStockMovement(1, target);
        _rig.SeedStockCount(1, target);
        _rig.Execute("DELETE FROM \"Log\"");   // bỏ nhật ký của lần Thêm — chỉ đo nhật ký của lần Sửa

        var stop = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(target, "KHO-A", "Kho A", isActive: false));

        stop.Status.Should().BeTrue("cảnh báo M4 là bước của giao diện; máy chủ chỉ chặn Kho chính và kho xuất của dịch vụ đang Sử dụng");
        _rig.Rows($"SELECT IsActive, UpdatedUser FROM \"Warehouse\" WHERE Id = {target}").Should().Equal($"0|{WarehouseServiceRig.ActorId}");
        _rig.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'Trạng thái:%'").Should().Equal("Trạng thái: Sử dụng → Ngừng sử dụng");
    }
}
