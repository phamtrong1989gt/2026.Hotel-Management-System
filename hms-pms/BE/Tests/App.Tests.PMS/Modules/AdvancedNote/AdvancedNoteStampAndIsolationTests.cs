using System.Data;
using App.Modules.PMS.Application;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using AdvancedNoteEntity = App.Modules.PMS.Domain.AdvancedNote;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Đợt sửa A-140 cho ghi chú nâng cao: (C2) lệnh Sửa mang mốc <c>ExpectedUpdatedDate</c> — lệch theo tick (bị Sửa / bật-tắt hàng loạt chen) ⇒ ERR-STATE, không ghi, không nhật ký; mốc của bản vừa lưu (giao diện «Lưu» giữ hộp) dùng tiếp được;
/// ghi chen giữa lúc nạp và lúc lưu bị concurrency token <c>UpdatedDate</c> chặn. (C3) đếm tham chiếu <c>RoomAdvancedNote</c> của Xoá đơn và Xoá hàng loạt nằm TRONG giao dịch ghi mức <c>Serializable</c> (lessons #26).
/// </summary>
public sealed class AdvancedNoteStampAndIsolationTests : IDisposable
{
    private readonly AdvancedNoteServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Mốc cũ (người khác đã Sửa, hoặc bật / tắt hàng loạt) ⇒ ERR-STATE đúng câu + <c>Field = ExpectedUpdatedDate</c>, hàng không đổi, không nhật ký; mốc của bản vừa lưu dùng cho lần lưu kế tiếp («Lưu» giữ hộp).</summary>
    [Fact]
    public async Task Sua_MocCu_ERR_STATE_KhongGhi_MocCuaBanVuaLuu_DungTiepDuoc()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var opened = _rig.Stamp(id);   // người A mở hộp

        var first = await _rig.Request().Service.Edit(_rig.EditNote(id, "GN01", "Tên của B", stamp: opened));   // người B lưu trước
        first.Status.Should().BeTrue(first.Message);
        var logs = _rig.LogActions().Count;

        var stale = await _rig.Request().Service.Edit(_rig.EditNote(id, "GN01", "Tên của A", stamp: opened));
        stale.Status.Should().BeFalse();
        (stale.Message, stale.Field).Should().Be((CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field));
        _rig.Rows($"SELECT Name FROM \"AdvancedNote\" WHERE Id = {id}").Should().Equal("Tên của B");
        _rig.LogActions().Count.Should().Be(logs, "bị từ chối ⇒ không nhật ký");

        // «Lưu» giữ hộp: giao diện thay dto bằng bản vừa lưu ⇒ lần lưu sau gửi mốc MỚI và được nhận.
        var again = await _rig.Request().Service.Edit(_rig.EditNote(id, "GN01", "Tên của B 2", stamp: first.Data!.UpdatedDate));
        again.Status.Should().BeTrue(again.Message);
        again.Data!.UpdatedDate!.Value.Should().BeAfter(first.Data.UpdatedDate!.Value, "mốc mới luôn lớn hơn mốc cũ");

        var beforeBatch = _rig.Stamp(id);
        (await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [id] })).Status.Should().BeTrue();
        var afterBatch = await _rig.Request().Service.Edit(_rig.EditNote(id, "GN01", "Tên cũ", status: true, stamp: beforeBatch));
        (afterBatch.Status, afterBatch.Field).Should().Be((false, CatalogEditStamp.Field), "tắt hàng loạt đổi mốc ⇒ hộp mở từ trước không được lặng lẽ bật lại");
        _rig.Rows($"SELECT Status FROM \"AdvancedNote\" WHERE Id = {id}").Should().Equal("0");
    }

    /// <summary>Thiếu mốc (gọi thẳng dịch vụ) ⇒ từ chối dưới khoá <c>ExpectedUpdatedDate</c>; Id không còn ⇒ «Dữ liệu không tồn tại» (không phải ERR-STATE).</summary>
    [Fact]
    public async Task Sua_ThieuMoc_BiTuChoi_IdKhongCon_NotFound()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var command = _rig.EditNote(id, "GN01", "Tên mới");
        command.ExpectedUpdatedDate = null;

        var missing = await _rig.Request().Service.Edit(command);
        (missing.Status, missing.Message, missing.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var gone = await _rig.Request().Service.Edit(_rig.EditNote(9999, "XX", "Không còn"));
        (gone.Status, gone.Message).Should().Be((false, ResponseMessages.NotFound));
    }

    /// <summary>Người khác ghi CHEN giữa lúc dịch vụ nạp bản ghi và lúc lưu (bản đã nạp còn mốc cũ) ⇒ UPDATE … WHERE UpdatedDate = mốc cũ chạm 0 dòng ⇒ ERR-STATE, không ghi, không nhật ký (concurrency token — bỏ cấu hình ⇒ đỏ).</summary>
    [Fact]
    public async Task Sua_GhiChenGiuaNapVaLuu_ConcurrencyToken_ERR_STATE()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var opened = _rig.Stamp(id);
        var request = _rig.Request();
        await request.Db.Set<AdvancedNoteEntity>().FirstAsync(x => x.Id == id);   // context đã theo dõi bản mốc cũ ⇒ dịch vụ nạp lại đúng bản này
        _rig.Execute($"UPDATE \"AdvancedNote\" SET Name = 'Người khác', UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
        var logs = _rig.LogActions().Count;

        var result = await request.Service.Edit(_rig.EditNote(id, "GN01", "Tên của tôi", stamp: opened));

        (result.Status, result.Message, result.Field).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field), request.Errors);
        _rig.Rows($"SELECT Name FROM \"AdvancedNote\" WHERE Id = {id}").Should().Equal("Người khác");
        _rig.LogActions().Count.Should().Be(logs);
    }

    /// <summary>Xoá đơn: đếm <c>RoomAdvancedNote</c> TRONG giao dịch xoá mức Serializable (lượt bị chặn và lượt xoá được đều vậy); lượt bị chặn không ghi dòng nào.</summary>
    [Fact]
    public async Task XoaDon_DemThamChieu_TrongGiaoDichSerializable_BiChanKhongGhi()
    {
        var referenced = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var free = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        _rig.SeedRoomLink(101, referenced);
        var logs = _rig.LogActions().Count;

        var blocked = await _rig.Request().Service.Delete(referenced);
        blocked.Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");
        _rig.References.Reads.Last().Should().Be(((IsolationLevel?)IsolationLevel.Serializable, true), "đếm lại nằm TRONG giao dịch xoá Serializable (A-140 C3)");
        _rig.LogActions().Count.Should().Be(logs, "lượt bị chặn không ghi");

        (await _rig.Request().Service.Delete(free)).Status.Should().BeTrue();
        _rig.References.Reads.Last().Should().Be(((IsolationLevel?)IsolationLevel.Serializable, true));
    }

    /// <summary>Xoá hàng loạt: phép đếm chạy TRONG giao dịch của lô mức Serializable (ValidateInTransaction) — đổi về <c>Validate</c> (ngoài giao dịch) ⇒ đỏ; dòng còn tham chiếu giữ nguyên, dòng tự do vẫn xoá.</summary>
    [Fact]
    public async Task XoaHangLoat_DemThamChieu_TrongGiaoDichSerializableCuaLo()
    {
        var referenced = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var free = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        _rig.SeedRoomLink(101, referenced);
        _rig.References.Reads.Clear();

        var result = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [referenced, free], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(free);
        result.Data.Failed.Should().ContainSingle(f => f.Id == referenced && f.Code == "IN_USE");
        _rig.References.Reads.Should().Equal([((IsolationLevel?)IsolationLevel.Serializable, true)], "MỘT lần đếm gom cả lô, TRONG giao dịch Serializable của lô");
        _rig.Rows("SELECT Code FROM \"AdvancedNote\" ORDER BY Id").Should().Equal("GN01");
    }
}
