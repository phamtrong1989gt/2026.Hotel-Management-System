using App.Modules.PMS.Application;
using App.Tests.PMS.Modules.Complaint;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// (A-145, review toàn bộ danh mục — PartnerGroupService.Batch.cs + .cs Delete) Ba lô có <c>MapFailure = HotelCatalogWriteErrors.MapBatchFailure</c> và mốc <c>CatalogEditStamp.Next(…, ctx.Now)</c>:
/// mốc đang lưu ở TƯƠNG LAI ⇒ mốc mới vẫn tăng (hộp Sửa mở trước bị ERR-STATE); người khác ghi chen ⇒ dòng ERR-STATE với câu của <see cref="CatalogEditStamp"/>; bế tắc 1205 ở Xoá đơn / Xoá lô ⇒ CONCURRENT_WRITE, không xoá gì.
/// «Người khác» = SQL thô / ngoại lệ giả chạy qua <c>CatalogTransactionProbe.BeforeTransaction</c> của giàn <see cref="PartnerGroupServiceRig"/>.
/// </summary>
public sealed class PartnerGroupBatchStampAndDeadlockTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Bật / Ngừng hàng loạt khi mốc đang lưu ở năm 2099 (lớn hơn ctx.Now) ⇒ mốc mới = mốc cũ + 1 tick (KHÔNG lùi về ctx.Now); hộp Sửa mở với mốc cũ bị ERR-STATE.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatTatHangLoat_MocTuongLai_MocMoiVanTang_HopSuaCuBiErrState(bool activate)
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        _rig.Execute($"UPDATE \"PartnerGroup\" SET Status = {(activate ? 0 : 1)}, UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");
        var opened = _rig.StampOf(id)!.Value;

        var request = new BatchActionRequest { SelectedIds = [id] };
        var service = _rig.Request(PartnerGroupServiceRig.Dept1).Service;
        var batch = activate ? await service.BatchActivateAsync(request) : await service.BatchDeactivateAsync(request);

        batch.Data!.SuccessIds.Should().Equal(id);
        _rig.StampOf(id).Should().Be(opened.AddTicks(1), "mốc cũ ≥ ctx.Now ⇒ Next cộng đúng 1 tick, không lùi (ctx.Now trần sẽ làm mốc LÙI về 2026)");
        var stale = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = id, ExpectedUpdatedDate = opened, Code = "OTA", Name = "Ten moi", IsOta = false, Status = !activate });
        (stale.Status, stale.Field, stale.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.StateChangedMessage));
    }

    /// <summary>Người khác đổi mốc SAU khi lô đã nạp dòng ⇒ concurrency token chạm 0 dòng ⇒ dòng ERR-STATE với câu của CatalogEditStamp (MapFailure), không «Lỗi xử lý bản ghi»; trạng thái giữ nguyên.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BatTatHangLoat_GhiChen_DongErrState_CauCuaCatalogEditStamp(bool activate)
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        if (activate) _rig.Execute($"UPDATE \"PartnerGroup\" SET Status = 0 WHERE Id = {id}");
        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        await request.Db.Set<App.Modules.PMS.Domain.PartnerGroup>().FirstAsync(x => x.Id == id);   // context đã theo dõi bản mốc cũ ⇒ lô dùng đúng bản này
        _rig.Execute($"UPDATE \"PartnerGroup\" SET UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");

        var batchRequest = new BatchActionRequest { SelectedIds = [id] };
        var result = activate ? await request.Service.BatchActivateAsync(batchRequest) : await request.Service.BatchDeactivateAsync(batchRequest);

        result.Data!.Failed.Should().ContainSingle(f => f.Id == id && f.Code == HotelCatalogWriteErrors.CodeErrState && f.Message == CatalogEditStamp.StateChangedMessage);
        _rig.Rows($"SELECT Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal(activate ? "0" : "1");
    }

    /// <summary>Bế tắc 1205 ở Xoá đơn (giao dịch SERIALIZABLE) ⇒ «ghi cùng lúc», không lỗi hệ thống; ở Xoá lô (Atomic) ⇒ dòng CONCURRENT_WRITE qua MapFailure. Nhóm còn nguyên.</summary>
    [Fact]
    public async Task BeTac_XoaDonVaXoaLo_ConcurrentWrite_KhongXoaGi()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "XOA", "Nhom xoa");

        var single = _rig.Request(PartnerGroupServiceRig.Dept1);
        single.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var deleted = await single.Service.Delete(id);
        (deleted.Status, deleted.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        single.ServiceLog.Entries.Should().NotContain(e => e.Level >= Microsoft.Extensions.Logging.LogLevel.Error, "bế tắc không phải lỗi hệ thống");

        var batch = _rig.Request(PartnerGroupServiceRig.Dept1);
        batch.Transactions.BeforeTransaction = () => throw new FakeDeadlockException();
        var result = await batch.Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [id], ConfirmIrreversible = true });
        result.Data!.Failed.Should().Contain(f => f.Code == HotelCatalogWriteErrors.CodeConcurrentWrite);

        _rig.Count($"SELECT COUNT(*) FROM \"PartnerGroup\" WHERE Id = {id}").Should().Be(1);
    }
}
