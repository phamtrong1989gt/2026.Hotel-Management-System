using System.Data;
using App.Modules.PMS.Application;
using App.Tests.PMS.Modules.Complaint;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// Đợt sửa A-145 cho kho (#14 — review toàn bộ danh mục 2026-12-03, lô 4):
/// (1) Sửa (tắt kho) đếm dịch vụ đang dùng kho TRONG giao dịch SERIALIZABLE; bế tắc 1205 ở Sửa / Xoá đơn ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>, không ghi;
/// (2) lô «Đặt Ngừng sử dụng» ĐẾM LẠI dịch vụ đang dùng kho trong giao dịch SERIALIZABLE của TỪNG dòng (PRD 9.19) — dịch vụ chen vào SAU bước Validate của lô vẫn chặn được;
/// (3) cả 3 lô khai <c>MapFailure</c> (bế tắc ⇒ CONCURRENT_WRITE) và mốc lô = <c>CatalogEditStamp.Next(…, ctx.Now)</c> (không lùi khi mốc đang lưu ở tương lai).
/// «Người khác» = câu SQL thô / ngoại lệ giả chạy qua <c>CatalogTransactionProbe.BeforeTransaction</c> (ngay trước giao dịch đầu tiên — tức SAU bước nạp / kiểm ngoài giao dịch).
/// </summary>
public sealed class WarehouseDeactivateRaceTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Sửa tắt kho: dịch vụ ĐANG Sử dụng trỏ vào kho được ghi SAU bước kiểm ngoài giao dịch ⇒ phép đếm trong giao dịch thấy ⇒ USED_BY_ACTIVE_SERVICE dưới ô Trạng thái, kho vẫn Sử dụng; giao dịch xin SERIALIZABLE.</summary>
    [Fact]
    public async Task SuaTatKho_DichVuChenTruocGiaoDich_VanChan_GiaoDichSerializable()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var request = _rig.Request(WarehouseServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SeedService(1, "DV01", id);

        var result = await request.Service.Edit(_rig.EditOf(id, "KHO-A", "Kho A", isActive: false));

        (result.Status, result.Field).Should().Be((false, "IsActive"));
        result.Message.Should().Be("Kho đang là kho xuất của dịch vụ DV01; hãy đổi kho của dịch vụ trước");
        _rig.Rows($"SELECT IsActive FROM \"Warehouse\" WHERE Id = {id}").Should().Equal("1");
        request.Transactions.Requested.Should().Equal([IsolationLevel.Serializable], "đếm + ghi của Sửa chạy SERIALIZABLE (A-145)");
    }

    /// <summary>Sửa đổi tên (không tắt) cũng chạy SERIALIZABLE và lưu được — mốc mới lớn hơn mốc cũ.</summary>
    [Fact]
    public async Task SuaDoiTen_GiaoDichSerializable_LuuDuoc()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var before = _rig.StampOf(id);
        var request = _rig.Request(WarehouseServiceRig.Dept1);

        var result = await request.Service.Edit(_rig.EditOf(id, "KHO-A", "Kho A moi"));

        result.Status.Should().BeTrue(request.Errors);
        request.Transactions.Requested.Should().Equal([IsolationLevel.Serializable]);
        _rig.StampOf(id).Should().BeAfter(before!.Value);
    }

    /// <summary>Bế tắc 1205 ở Sửa và Xoá đơn ⇒ «ghi cùng lúc» (ConcurrentWrite), KHÔNG phải lỗi hệ thống; kho giữ nguyên.</summary>
    [Fact]
    public async Task SuaXoaDon_BeTac_ConcurrentWrite_KhongGhi()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");

        var edit = _rig.Request(WarehouseServiceRig.Dept1);
        edit.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var edited = await edit.Service.Edit(_rig.EditOf(id, "KHO-A", "Kho B", isActive: false));
        (edited.Status, edited.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));

        var delete = _rig.Request(WarehouseServiceRig.Dept1);
        delete.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var deleted = await delete.Service.Delete(id);
        (deleted.Status, deleted.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));

        _rig.Rows($"SELECT Name, IsActive FROM \"Warehouse\" WHERE Id = {id}").Should().Equal("Kho A|1");
    }

    /// <summary>
    /// Lô «Đặt Ngừng sử dụng»: dịch vụ ĐANG Sử dụng trỏ vào kho A được ghi SAU bước Validate của lô (trước giao dịch của dòng) ⇒ lần đếm lại trong PerRow thấy ⇒ dòng A thất bại USED_BY_ACTIVE_SERVICE, kho A vẫn Sử dụng;
    /// kho B vẫn ngừng; mỗi dòng một giao dịch SERIALIZABLE. (Trước A-145 PerRow không đếm lại ⇒ ca này đỏ.)
    /// </summary>
    [Fact]
    public async Task LoNgung_DichVuChenSauValidate_DongBiChan_DongKhacVanNgung()
    {
        var busy = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var free = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        var request = _rig.Request(WarehouseServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SeedService(1, "DV01", busy);

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [busy, free] });

        result.Data!.SuccessIds.Should().Equal(free);
        result.Data.Failed.Should().ContainSingle(f => f.Id == busy && f.Code == "USED_BY_ACTIVE_SERVICE" && f.Message == "Kho đang là kho xuất của dịch vụ DV01; hãy đổi kho của dịch vụ trước");
        _rig.Rows($"SELECT Code, IsActive FROM \"Warehouse\" WHERE Id IN ({busy}, {free}) ORDER BY Code").Should().Equal("KHO-A|1", "KHO-B|0");
        request.Transactions.Requested.Should().Equal([IsolationLevel.Serializable, IsolationLevel.Serializable], "mỗi dòng một giao dịch SERIALIZABLE (A-145)");
    }

    /// <summary>Bế tắc 1205 ở lô «Đặt Ngừng sử dụng» và lô Xoá ⇒ dòng lỗi CONCURRENT_WRITE (MapFailure — A-145), không phải «Lỗi xử lý bản ghi» chung; kho giữ nguyên.</summary>
    [Fact]
    public async Task LoNgungVaLoXoa_BeTac_DongConcurrentWrite()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");

        var off = _rig.Request(WarehouseServiceRig.Dept1);
        off.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var deactivated = await off.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] });
        deactivated.Data!.Failed.Should().ContainSingle(f => f.Id == id && f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite && f.Message == ResponseMessages.ConcurrentWrite);

        var del = _rig.Request(WarehouseServiceRig.Dept1);
        del.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var deleted = await del.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
        deleted.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);

        _rig.Rows($"SELECT IsActive FROM \"Warehouse\" WHERE Id = {id}").Should().Equal("1");
    }

    /// <summary>Mốc lô KHÔNG lùi: mốc đang lưu ở tương lai (2099) ⇒ Ngừng / Sử dụng hàng loạt đặt mốc = mốc cũ + 1 tick (ctx.Now nhỏ hơn) — khoá lạc quan của hộp Sửa đang mở vẫn thấy «đã đổi».</summary>
    [Fact]
    public async Task BatTatHangLoat_MocKhongLui_KhiMocDangLuuOTuongLai()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var future = new DateTime(2099, 1, 1);
        _rig.Execute($"UPDATE \"Warehouse\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");

        (await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        var afterOff = _rig.StampOf(id);
        afterOff.Should().BeAfter(future, "ctx.Now (hôm nay) nhỏ hơn mốc đang lưu ⇒ mốc cũ + 1 tick, KHÔNG lùi");

        (await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        _rig.StampOf(id).Should().BeAfter(afterOff!.Value);
    }
}
