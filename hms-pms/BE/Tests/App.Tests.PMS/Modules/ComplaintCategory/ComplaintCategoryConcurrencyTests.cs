using App.Modules.PMS.Application;
using App.Tests.PMS.Modules.Complaint;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.ComplaintCategory;

/// <summary>
/// Review sau A-140 (nhóm 2) cho loại khiếu nại: (3) Xoá đơn bị người khác SỬA chen giữa lúc nạp và lúc xoá ⇒ ERR-STATE (concurrency token <c>UpdatedDate</c>), bị XOÁ chen ⇒ «Dữ liệu không tồn tại»;
/// (5) nạn nhân deadlock 1205 ở Xoá đơn / Xoá hàng loạt ⇒ «ghi cùng lúc» (<see cref="ResponseMessages.ConcurrentWrite"/> · <c>CONCURRENT_WRITE</c>), không ghi gì;
/// (4) bật / tắt hàng loạt đặt mốc LUÔN tăng (mốc đang lưu ở tương lai vẫn không lùi); (6) bật / tắt hàng loạt gặp ghi chen ⇒ dòng ERR-STATE với câu của <see cref="CatalogEditStamp"/>, không «Lỗi xử lý bản ghi».
/// </summary>
public sealed class ComplaintCategoryConcurrencyTests : IDisposable
{
    private readonly ComplaintCategoryServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task XoaDon_SuaChen_ERR_STATE_XoaChen_NotFound()
    {
        var edited = await _rig.CreateAsync(ComplaintCategoryServiceRig.Dept1, "A01", "Ban A");
        var editRequest = _rig.Request(ComplaintCategoryServiceRig.Dept1);
        await editRequest.Repository.GetByIdAsync(edited, asNoTracking: false);   // dịch vụ Xoá sẽ nạp lại ĐÚNG bản mốc cũ đang được theo dõi
        Exec($"UPDATE \"ComplaintCategory\" SET Name = 'Nguoi khac', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {edited}");   // người khác SỬA chen (đã commit)
        var raced = await editRequest.Service.Delete(edited);
        (raced.Status, raced.Message).Should().Be((false, CatalogEditStamp.StateChangedMessage), "DELETE … WHERE UpdatedDate = mốc đã nạp chạm 0 dòng, hàng CÒN ⇒ ERR-STATE");
        _rig.Rows($"SELECT Name FROM \"ComplaintCategory\" WHERE Id = {edited}").Should().Equal(["Nguoi khac"], "không xoá bản người khác vừa sửa");

        var deleted = await _rig.CreateAsync(ComplaintCategoryServiceRig.Dept1, "A02", "Ban B");
        var deleteRequest = _rig.Request(ComplaintCategoryServiceRig.Dept1);
        await deleteRequest.Repository.GetByIdAsync(deleted, asNoTracking: false);
        Exec($"DELETE FROM \"ComplaintCategory\" WHERE Id = {deleted}");   // người khác XOÁ chen (đã commit)
        var gone = await deleteRequest.Service.Delete(deleted);
        (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
    }

    [Fact]
    public async Task Deadlock_XoaDonVaXoaLo_ConcurrentWrite_KhongXoaGi()
    {
        var id = await _rig.CreateAsync(ComplaintCategoryServiceRig.Dept1, "A01", "Ban A");
        _rig.InsideNextTransaction = _ => throw new FakeDeadlockException();
        var single = await _rig.Request(ComplaintCategoryServiceRig.Dept1).Service.Delete(id);
        (single.Status, single.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));

        _rig.InsideNextTransaction = _ => throw new FakeDeadlockException();
        var batch = await _rig.Request(ComplaintCategoryServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
        batch.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);
        _rig.Rows($"SELECT COUNT(*) FROM \"ComplaintCategory\" WHERE Id = {id}").Should().Equal("1");
    }

    [Fact]
    public async Task BatTatHangLoat_MocKhongLui_KhiMocDangLuuOTuongLai()
    {
        var id = await _rig.CreateAsync(ComplaintCategoryServiceRig.Dept1, "A01", "Ban A");
        var future = new DateTime(2099, 1, 1);
        Exec($"UPDATE \"ComplaintCategory\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");

        (await _rig.Request(ComplaintCategoryServiceRig.Dept1).Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        var afterOff = _rig.Stamp(id);
        afterOff.Should().BeAfter(future, "ctx.Now (2026) nhỏ hơn mốc đang lưu ⇒ mốc cũ + 1 tick, KHÔNG lùi");

        (await _rig.Request(ComplaintCategoryServiceRig.Dept1).Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [id] })).Data!.SuccessIds.Should().Equal(id);
        _rig.Stamp(id).Should().BeAfter(afterOff);
    }

    [Fact]
    public async Task BatTatHangLoat_GhiChen_DongERR_STATE_CauCuaCatalogEditStamp()
    {
        var id = await _rig.CreateAsync(ComplaintCategoryServiceRig.Dept1, "A01", "Ban A");
        var request = _rig.Request(ComplaintCategoryServiceRig.Dept1);
        await request.Repository.GetByIdAsync(id, asNoTracking: false);   // context đã theo dõi bản mốc cũ ⇒ lô dùng đúng bản này
        Exec($"UPDATE \"ComplaintCategory\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var result = await request.Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] });

        result.Data!.Failed.Should().ContainSingle(f => f.Id == id && f.Code == HotelCatalogWriteErrors.CodeErrState && f.Message == CatalogEditStamp.StateChangedMessage);
        _rig.Rows($"SELECT Status FROM \"ComplaintCategory\" WHERE Id = {id}").Should().Equal("1");
    }

    private void Exec(string sql)
    {
        using var command = _rig.Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
