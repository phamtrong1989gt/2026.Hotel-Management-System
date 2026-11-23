using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// (a) CÔ LẬP KHÁCH SẠN (A-10, test M15 số 4 của SRS): người dùng khách sạn A KHÔNG đọc / sửa / xoá / đếm tham chiếu được kho của khách sạn B. Hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ghi vào <c>IHotelContext.Violation</c>
/// (bộ lọc <c>HotelScopeViolationFilter</c> đổi thành 403 kể cả khi dịch vụ đã bắt ngoại lệ); danh sách chỉ LỌC. Dịch vụ thật + <c>OperationalContext</c> thật + SQLite; hàng của khách sạn B nguyên vẹn sau mỗi thao tác.
/// </summary>
public sealed class WarehouseHotelIsolationTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn 1 gọi GetById / Edit / Delete với Id kho của khách sạn 2 ⇒ thất bại + vi phạm 403, hàng của khách sạn 2 không đổi; SearchPaged / Count của khách sạn 1 không thấy kho của khách sạn 2.</summary>
    [Fact]
    public async Task KhachSanA_KhongDocSuaXoaDuocKhoCuaKhachSanB()
    {
        var warehouseB = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept2, "KHO-B", "Kho B");
        await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");

        var read = _rig.Request(WarehouseServiceRig.Dept1);
        var got = await read.Service.GetById(warehouseB);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id kho khách sạn khác ⇒ 403 (HOTEL_ACCESS_DENIED)");

        var edit = _rig.Request(WarehouseServiceRig.Dept1);
        var edited = await edit.Service.Edit(WarehouseServiceRig.EditOf(warehouseB, "KHO-B", "Bi doi ten", isActive: false));
        edited.Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa kho khách sạn khác ⇒ 403");

        var remove = _rig.Request(WarehouseServiceRig.Dept1);
        var removed = await remove.Service.Delete(warehouseB);
        removed.Status.Should().BeFalse();
        remove.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("xoá kho khách sạn khác ⇒ 403");

        _rig.Rows($"SELECT Code, Name, HotelId, IsActive, IFNULL(UpdatedUser, '') FROM \"Warehouse\" WHERE Id = {warehouseB}")
            .Should().Equal(["KHO-B|Kho B|2|1|"], "hàng của khách sạn B không bị đổi / xoá (Code|Name|HotelId|IsActive|UpdatedUser rỗng)");
        _rig.Count("SELECT COUNT(*) FROM \"Warehouse\"").Should().Be(2);

        var list = await _rig.Request(WarehouseServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("KHO-A");   // hàm theo điều kiện chỉ LỌC
        var chips = await _rig.Request(WarehouseServiceRig.Dept1).Service.Count(new());
        chips.Data!.Single(c => c.Status is null).Count.Should().Be(1, "hàng chip chỉ đếm kho của khách sạn đang làm việc");
    }

    /// <summary>CountReferences / CountReferencesBatch gặp Id kho của khách sạn KHÁC ⇒ 403 (không trả số đếm, không trả một phần); Id không còn ⇒ danh sách rỗng / bỏ qua; Id của mình đếm bình thường, và bốn bảng có phạm vi chỉ tính hàng của khách sạn của vai trò.</summary>
    [Fact]
    public async Task CountReferences_VaCountReferencesBatch_IdKhachSanKhac_403_IdLaRong_VaDemChiTrongKhachSanCuaMinh()
    {
        var own = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var foreign = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept2, "KHO-B", "Kho B");
        _rig.SeedStockCount(hotelId: 1, warehouseId: own);
        _rig.SeedStockCount(hotelId: 2, warehouseId: foreign);
        _rig.SeedStockCount(hotelId: 2, warehouseId: own);   // hàng của khách sạn KHÁC trỏ cùng Id — bảng có phạm vi nên KHÔNG tính

        var single = _rig.Request(WarehouseServiceRig.Dept1);
        var singleResult = await single.Service.CountReferences(foreign);
        singleResult.Status.Should().BeFalse();
        singleResult.Data.Should().BeNull("không trả số đếm của khách sạn khác");
        single.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var batch = _rig.Request(WarehouseServiceRig.Dept1);
        var batchResult = await batch.Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [own, foreign] });
        batchResult.Status.Should().BeFalse();
        batchResult.Data.Should().BeNull("không trả một phần");
        batch.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var gone = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferences(9999);
        gone.Status.Should().BeTrue();
        gone.Data.Should().BeEmpty("Id không còn ⇒ không có gì để đếm");

        var ok = await _rig.Request(WarehouseServiceRig.Dept1).Service.CountReferences(own);
        var row = ok.Data!.Should().ContainSingle().Subject;
        (row.TableName, row.Count, row.ActiveCount).Should().Be(("StockCount", 1, 0), "chỉ phiếu kiểm kê của khách sạn 1 được tính");
    }

    /// <summary>Hàng loạt: BatchActivate / BatchDeactivate / BatchDelete gặp Id kho của khách sạn KHÁC ⇒ NOT_FOUND từng dòng (executor đọc qua <c>OperationalContext</c> có bộ lọc phạm vi), hàng của khách sạn B nguyên vẹn; dòng của mình trong cùng lô vẫn xử lý.</summary>
    [Fact]
    public async Task HangLoat_IdKhachSanKhac_TungDongNotFound_HangCuaKhachSanBNguyenVen()
    {
        var own = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var foreign = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept2, "KHO-B", "Kho B");
        var before = _rig.Rows($"SELECT Code, Name, IsActive, IFNULL(UpdatedUser, '') FROM \"Warehouse\" WHERE Id = {foreign}");

        var deactivate = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        deactivate.Data!.SuccessIds.Should().Equal(own);
        deactivate.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        var activate = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [own, foreign] });
        activate.Data!.SuccessIds.Should().Equal(own);
        activate.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        var delete = await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [foreign], ConfirmIrreversible = true });
        delete.Data!.SuccessIds.Should().BeEmpty();
        delete.Data.Failed.Should().ContainSingle(f => f.Id == foreign && f.Code == "NOT_FOUND");

        _rig.Rows($"SELECT Code, Name, IsActive, IFNULL(UpdatedUser, '') FROM \"Warehouse\" WHERE Id = {foreign}").Should().Equal(before, "hàng của khách sạn B không bị đụng");
    }
}
