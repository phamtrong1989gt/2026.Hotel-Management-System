using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (c) KHO CHÍNH <c>KHO_CHINH</c> (R-02-16-5/6/8; decisions.md #5 / #6): mã DÀNH RIÊNG — kho thường KHÔNG được dùng (kể cả «kho_chinh», kể cả khi khách sạn CHƯA có dòng Kho chính); Kho chính KHOÁ Mã (kể cả chỉ đổi hoa thường), sửa được Tên,
/// KHÔNG ngừng sử dụng, KHÔNG xoá (kể cả khi chưa có tham chiếu) — ở Sửa / Xoá đơn lẻ VÀ hàng loạt. Kho chính do K77 của module Hotel tạo (ở đây nạp bằng SQL thô); module Warehouse KHÔNG tạo Kho chính.
/// </summary>
public sealed class WarehouseMainWarehouseTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Mã dành riêng: Thêm kho thường mang mã KHO_CHINH / kho_chinh bị từ chối như trùng Mã dưới ô Mã — kể cả khi khách sạn CHƯA có dòng Kho chính; Sửa kho thường sang mã đó cũng bị từ chối; khách sạn khác dùng mã khác bình thường.</summary>
    [Fact]
    public async Task MaDanhRieng_KhoChinh_ChanKhoThuong_KeCaKhiKhachSanChuaCoKhoChinh()
    {
        var plain = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");   // khách sạn 1 CHƯA có Kho chính

        var upper = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("KHO_CHINH", "Kho khác"));
        upper.Status.Should().BeFalse();
        (upper.Field, upper.Message).Should().Be(("Code", "Mã kho 'KHO_CHINH' đã tồn tại"));
        var lower = await _rig.Request(WarehouseServiceRig.Dept1).Service.Create(WarehouseServiceRig.NewWarehouse("kho_chinh", "Kho khác 2"));
        lower.Status.Should().BeFalse();
        (lower.Field, lower.Message).Should().Be(("Code", "Mã kho 'kho_chinh' đã tồn tại"));

        var rename = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(plain, "Kho_Chinh", "Kho quầy bar"));
        rename.Status.Should().BeFalse("kho thường không được đổi sang mã dành riêng");
        rename.Field.Should().Be("Code");
        _rig.Rows($"SELECT Code FROM \"Warehouse\" WHERE Id = {plain}").Should().Equal("KHO-BAR");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(1, "không có dòng Kho chính nào được tạo bởi module này");

        var other = await _rig.Request(WarehouseServiceRig.Dept2).Service.Create(WarehouseServiceRig.NewWarehouse("KHO-TANG-2", "Kho tầng 2"));
        other.Status.Should().BeTrue("mã thường dùng được ở khách sạn khác");
    }

    /// <summary>Kho chính: đổi Mã (kể cả chỉ đổi hoa thường) ⇒ MAIN_WAREHOUSE_CODE_LOCKED dưới ô Mã — kiểm TRƯỚC trùng và TRƯỚC ngừng sử dụng; đổi Tên được và ghi một dòng nhật ký; giữ nguyên ⇒ không ghi.</summary>
    [Fact]
    public async Task KhoChinh_KhoaMa_SuaTenDuoc_ThuTuKiemMaTruocNgungSuDung()
    {
        var main = _rig.SeedMainWarehouse(hotelId: 1);
        await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        _rig.Execute("DELETE FROM \"Log\"");   // bỏ nhật ký của lần Thêm kho phụ — chỉ đo nhật ký của lần Sửa

        var changeCode = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "KHO-MOI", "Kho chính"));
        changeCode.Status.Should().BeFalse();
        (changeCode.Field, changeCode.Message).Should().Be(("Code", "Mã của Kho chính không đổi được"));

        var caseOnly = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "kho_chinh", "Kho chính"));
        (caseOnly.Status, caseOnly.Field).Should().Be((false, "Code"), "ĐỔI Mã kể cả chỉ đổi hoa thường ⇒ vẫn khoá");

        var codeAndDeactivate = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "KHO-MOI", "Kho chính", isActive: false));
        codeAndDeactivate.Field.Should().Be("Code", "thứ tự kiểm: khoá Mã Kho chính TRƯỚC ngừng sử dụng (api.yaml Edit)");

        var rename = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "KHO_CHINH", "Kho trung tâm"));
        rename.Status.Should().BeTrue("Name của Kho chính sửa được");
        _rig.Rows($"SELECT Code, Name, IsActive, UpdatedUser FROM \"Warehouse\" WHERE Id = {main}").Should().Equal($"KHO_CHINH|Kho trung tâm|1|{WarehouseServiceRig.ActorId}");
        _rig.Rows("SELECT Action FROM \"Log\" WHERE Action LIKE 'Tên:%'").Should().Equal("Tên: 'Kho chính' → 'Kho trung tâm'");

        var unchanged = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "KHO_CHINH", "Kho trung tâm"));
        unchanged.Status.Should().BeTrue("không trường nào đổi ⇒ trả bản ghi hiện có, không ghi");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Tên:%'").Should().Be(1);
    }

    /// <summary>Kho chính không ngừng sử dụng được (MAIN_WAREHOUSE_NO_DEACTIVATE dưới ô Trạng thái, không đếm gì thêm) và không xoá được KỂ CẢ khi chưa có tham chiếu (MAIN_WAREHOUSE_NO_DELETE); bật lại Kho chính (dữ liệu nạp sai) không điều kiện.</summary>
    [Fact]
    public async Task KhoChinh_KhongNgungSuDung_KhongXoa_KeCaKhiChuaCoThamChieu()
    {
        var main = _rig.SeedMainWarehouse(hotelId: 1);

        var deactivate = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(WarehouseServiceRig.EditOf(main, "KHO_CHINH", "Kho chính", isActive: false));
        deactivate.Status.Should().BeFalse();
        (deactivate.Field, deactivate.Message).Should().Be(("IsActive", "Kho chính là kho mặc định, không ngừng sử dụng được"));

        var remove = await _rig.Request(WarehouseServiceRig.Dept1).Service.Delete(main);
        remove.Status.Should().BeFalse();
        remove.Message.Should().Be("Kho chính là kho mặc định, không xoá được");
        _rig.Rows($"SELECT IsActive FROM \"Warehouse\" WHERE Id = {main}").Should().Equal(["1"], "Kho chính nguyên vẹn");

        // Dữ liệu nạp sai: Kho chính đang Ngừng sử dụng — bật lại không điều kiện (R-02-16-13).
        var stoppedMain = _rig.SeedMainWarehouse(hotelId: 2, active: false);
        var reactivate = await _rig.Request(WarehouseServiceRig.Dept2).Service.Edit(WarehouseServiceRig.EditOf(stoppedMain, "KHO_CHINH", "Kho chính", isActive: true));
        reactivate.Status.Should().BeTrue();
    }

    /// <summary>Hàng loạt: BatchDeactivate / BatchDelete bỏ QUA Kho chính bằng lỗi từng dòng (MAIN_WAREHOUSE_NO_DEACTIVATE / MAIN_WAREHOUSE_NO_DELETE), các dòng khác trong lô vẫn xử lý; BatchActivate coi Kho chính là xong (đã Sử dụng).</summary>
    [Fact]
    public async Task HangLoat_KhoChinhBiChan_DongKhacVanXuLy()
    {
        var main = _rig.SeedMainWarehouse(hotelId: 1);
        var bar = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-BAR", "Kho quầy bar");
        var floor = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-TANG", "Kho tầng");

        var deactivate = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [main, bar, floor] });
        deactivate.Data!.SuccessIds.Should().BeEquivalentTo([bar, floor]);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == main && f.Code == "MAIN_WAREHOUSE_NO_DEACTIVATE" && f.Message == "Kho chính là kho mặc định, không ngừng sử dụng được");
        _rig.Rows("SELECT Code, IsActive FROM \"Warehouse\" ORDER BY Code").Should().Equal("KHO-BAR|0", "KHO-TANG|0", "KHO_CHINH|1");

        var activate = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [main, bar] });
        activate.Data!.SuccessIds.Should().BeEquivalentTo([main, bar], "Kho chính đã Sử dụng ⇒ xong (idempotent)");
        activate.Data.Failed.Should().BeEmpty();

        var delete = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [main, floor], ConfirmIrreversible = true });
        delete.Data!.SuccessIds.Should().Equal(floor);
        delete.Data.Failed.Should().ContainSingle(f => f.Id == main && f.Code == "MAIN_WAREHOUSE_NO_DELETE" && f.Message == "Kho chính là kho mặc định, không xoá được");
        _rig.Rows("SELECT Code FROM \"Warehouse\" ORDER BY Code").Should().Equal("KHO-BAR", "KHO_CHINH");
    }
}
