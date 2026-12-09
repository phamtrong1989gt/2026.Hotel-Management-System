using System.Data;
using App.Modules.PMS.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// Đợt sửa A-140 cho kho (#14): (C2) lệnh Sửa mang <c>ExpectedUpdatedDate</c> — lệch mốc / người khác ghi chen ⇒ ERR-STATE, KHÔNG ghi; (C3) xoá đơn SERIALIZABLE,
/// xoá hàng loạt đếm tham chiếu TRONG giao dịch của lô — bản ghi tham chiếu chen vào sau bước nạp nhưng trước giao dịch vẫn chặn được.
/// «Người khác» = câu SQL thô chạy qua <c>CatalogTransactionProbe.BeforeTransaction</c>.
/// </summary>
public sealed class WarehouseConcurrencyTests : IDisposable
{
    private readonly WarehouseServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Mở hộp ⇒ người khác Ngừng hàng loạt ⇒ lưu bằng mốc cũ ⇒ ERR-STATE, kho KHÔNG bị bật lại / đổi tên; thiếu mốc ⇒ từ chối; mốc mới ⇒ lưu, lần hai dùng mốc của phản hồi.</summary>
    [Fact]
    public async Task Sua_MocCu_ErrState_KhongGhi_MocMoiLuuDuocHaiLan()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var opened = _rig.StampOf(id);
        (await _rig.Request(WarehouseServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);

        var stale = _rig.EditOf(id, "KHO-A", "Kho A moi");
        stale.ExpectedUpdatedDate = opened;
        var rejected = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(stale);
        (rejected.Status, rejected.Message, rejected.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name, IsActive FROM \"Warehouse\" WHERE Id = {id}").Should().Equal(["Kho A|0"], "lệch mốc ⇒ không bật lại kho người khác vừa ngừng");

        var missing = _rig.EditOf(id, "KHO-A", "Kho A moi");
        missing.ExpectedUpdatedDate = null;
        var noStamp = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(missing);
        (noStamp.Status, noStamp.Message, noStamp.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var first = await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(_rig.EditOf(id, "KHO-A", "Kho A moi"));
        first.Status.Should().BeTrue(first.Message);
        var second = _rig.EditOf(id, "KHO-A", "Kho A moi nua");
        second.ExpectedUpdatedDate = first.Data!.UpdatedDate;
        (await _rig.Request(WarehouseServiceRig.Dept1).Service.Edit(second)).Status.Should().BeTrue("«Lưu» giữ hộp: lần hai dùng mốc của phản hồi lần một");
    }

    /// <summary>Người khác đổi tên CHEN giữa bước kiểm mốc và lần lưu ⇒ concurrency token ⇒ ERR-STATE, tên của người khác giữ nguyên.</summary>
    [Fact]
    public async Task Sua_NguoiKhacGhiChenTruocGiaoDich_ErrState_KhongGhiDe()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var request = _rig.Request(WarehouseServiceRig.Dept1);
        var command = _rig.EditOf(id, "KHO-A", "Ten cua toi");
        request.Transactions.BeforeTransaction = () => _rig.Execute($"UPDATE \"Warehouse\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var result = await request.Service.Edit(command);

        (result.Status, result.Message, result.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name FROM \"Warehouse\" WHERE Id = {id}").Should().Equal("Nguoi khac");
    }

    /// <summary>Xoá đơn: đếm + xoá trong MỘT giao dịch SERIALIZABLE (lessons #26).</summary>
    [Fact]
    public async Task XoaDon_GiaoDichSerializable()
    {
        var id = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-XOA", "Kho xoa");
        var request = _rig.Request(WarehouseServiceRig.Dept1);

        (await request.Service.Delete(id)).Status.Should().BeTrue();

        request.Transactions.Requested.Should().Equal(IsolationLevel.Serializable);
    }

    /// <summary>
    /// Xoá hàng loạt: dòng hàng hoá dùng kho được ghi SAU bước nạp lô nhưng TRƯỚC giao dịch ⇒ phép đếm TRONG giao dịch thấy ⇒ IN_USE, kho còn nguyên; kho kia vẫn xoá; lô SERIALIZABLE.
    /// (Đếm ở <c>Validate</c> ngoài giao dịch như trước ⇒ ca này đỏ.)
    /// </summary>
    [Fact]
    public async Task XoaLo_ThamChieuChenTruocGiaoDich_VanChan_InUse()
    {
        var busy = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-A", "Kho A");
        var free = await _rig.CreateWarehouseAsync(WarehouseServiceRig.Dept1, "KHO-B", "Kho B");
        var request = _rig.Request(WarehouseServiceRig.Dept1);
        request.Transactions.BeforeTransaction = () => _rig.SeedTransactionItem(1, busy);

        var result = await request.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [busy, free], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(free);
        result.Data.Failed.Select(f => (f.Id, f.Code)).Should().Equal((busy, "IN_USE"));
        _rig.Count($"SELECT COUNT(*) FROM \"Warehouse\" WHERE Id = {busy}").Should().Be(1, "kho đã có dòng hàng hoá không được xoá");
        request.Transactions.Requested.Should().Contain(IsolationLevel.Serializable);
    }
}
