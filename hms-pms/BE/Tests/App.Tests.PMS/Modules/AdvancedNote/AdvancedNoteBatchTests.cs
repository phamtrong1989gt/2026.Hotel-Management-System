using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Thao tác hàng loạt trên ghi chú nâng cao (R-01-05-21…23; PRD 5.9–5.11, 9.14, 9.15): <c>BatchActionExecutor</c> THẬT nạp dòng bằng <c>Set&lt;AdvancedNote&gt;()</c> của <c>OperationalContext</c>. BatchDelete đòi <c>ConfirmIrreversible</c> và trần 100 dòng,
/// loại dòng còn <c>RoomAdvancedNote</c> (IN_USE) nhưng dòng khác vẫn xoá; BatchActivate / BatchDeactivate bỏ qua dòng đã ở đúng trạng thái (không ghi lại), KHÔNG chặn dòng còn tham chiếu; nhật ký lô = MỘT dòng tổng kết; sau lô làm mới cache danh mục.
/// </summary>
public sealed class AdvancedNoteBatchTests : IDisposable
{
    private readonly AdvancedNoteServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>BatchDelete: thiếu <c>ConfirmIrreversible</c> ⇒ từ chối, không xoá; quá trần 100 ⇒ từ chối; lô lẫn dòng còn tham chiếu / dòng tự do / Id không có ⇒ dòng còn tham chiếu giữ nguyên IN_USE, dòng tự do vẫn xoá, Id lạ NOT_FOUND; MỘT dòng nhật ký tổng kết; cache được làm mới.</summary>
    [Fact]
    public async Task BatchDelete_ThieuXacNhan_QuaTran_DongConThamChieuBiLoaiIN_USE_DongKhacVanXoa()
    {
        var referenced = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var free = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        await _rig.CreateNoteAsync("GN03", "Yên tĩnh");   // dòng KHÔNG đưa vào lô — phải còn nguyên
        _rig.SeedRoomLink(101, referenced);
        _rig.SeedRoomLink(102, referenced);

        var unconfirmed = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [referenced, free] });
        unconfirmed.Status.Should().BeFalse();
        unconfirmed.Message.Should().Contain("xác nhận");

        var tooMany = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [.. Enumerable.Range(1000, 101)], ConfirmIrreversible = true });
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("100 dòng/lần");
        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(3, "hai lượt bị từ chối ⇒ không xoá gì");

        var result = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [referenced, free, 9999], ConfirmIrreversible = true });

        result.Data!.SuccessIds.Should().Equal(free);
        result.Data.Failed.Should().ContainSingle(f => f.Id == referenced && f.Code == "IN_USE" && f.Message == "Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows("SELECT Code FROM \"AdvancedNote\" ORDER BY Code").Should().Equal("GN01", "GN03");
        _rig.Rows($"SELECT COUNT(*) FROM \"RoomAdvancedNote\" WHERE AdvancedNoteId = {referenced}").Should().Equal("2");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete AdvancedNote:%' AND Action NOT LIKE '%bị từ chối%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô đã chạy");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDelete AdvancedNote: bị từ chối%'").Should().Be(2, "hai lô bị từ chối (thiếu xác nhận, quá trần) cũng được ghi MỘT dòng mỗi lô — executor của lõi");
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Reload, null, It.IsAny<CancellationToken>()), Times.Once, "đúng MỘT lô có dòng commit ⇒ làm mới cache MỘT lần; hai lô bị từ chối không làm mới");
    }

    /// <summary>BatchDeactivate: dòng đang Sử dụng ⇒ tắt (kể cả dòng CÒN tham chiếu — máy chủ không chặn, decisions #11), điền người sửa; dòng đã Ngừng ⇒ tính xong nhưng KHÔNG ghi lại; Id không có ⇒ NOT_FOUND; MỘT dòng nhật ký tổng kết.</summary>
    [Fact]
    public async Task BatchDeactivate_TatDongDangSuDung_KhongChanDongConThamChieu_BoQuaDongDaNgung()
    {
        var referenced = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var plain = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        var stopped = _rig.SeedNote("GN03", active: false);
        _rig.SeedRoomLink(101, referenced);

        var result = await _rig.Request().Service.BatchDeactivateAsync(new BatchActionRequest { SelectedIds = [referenced, plain, stopped, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([referenced, plain, stopped], "dòng đã Ngừng cũng tính là xong (idempotent)");
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows($"SELECT Status, UpdatedUser FROM \"AdvancedNote\" WHERE Id IN ({referenced}, {plain}) ORDER BY Id").Should().Equal($"0|{AdvancedNoteServiceRig.ActorId}", $"0|{AdvancedNoteServiceRig.ActorId}");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"AdvancedNote\" WHERE Id = {stopped}").Should().Equal(["0|"], "đã Ngừng ⇒ không ghi lại, người sửa vẫn trống");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchDeactivate AdvancedNote:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");
        _rig.Count("SELECT COUNT(*) FROM \"RoomAdvancedNote\"").Should().Be(1, "hàng nối không bị đụng");
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Reload, null, It.IsAny<CancellationToken>()), Times.Once, "lô có dòng commit ⇒ làm mới cache danh mục MỘT lần (R53.I)");
    }

    /// <summary>BatchActivate: dòng Ngừng ⇒ bật + điền người sửa; dòng đã Sử dụng ⇒ tính xong nhưng KHÔNG ghi lại; Id không có ⇒ NOT_FOUND; danh sách rỗng ⇒ từ chối.</summary>
    [Fact]
    public async Task BatchActivate_BatDongNgung_BoQuaDongDaSuDung_IdLaNotFound_DanhSachRongBiTuChoi()
    {
        var stopped = _rig.SeedNote("GN01", active: false);
        var active = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");

        var result = await _rig.Request().Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [stopped, active, 9999] });

        result.Data!.SuccessIds.Should().BeEquivalentTo([stopped, active]);
        result.Data.Failed.Should().ContainSingle(f => f.Id == 9999 && f.Code == "NOT_FOUND");
        _rig.Rows($"SELECT Status, UpdatedUser FROM \"AdvancedNote\" WHERE Id = {stopped}").Should().Equal($"1|{AdvancedNoteServiceRig.ActorId}");
        _rig.Rows($"SELECT Status, IFNULL(UpdatedUser, '') FROM \"AdvancedNote\" WHERE Id = {active}").Should().Equal(["1|"], "đã Sử dụng ⇒ không ghi lại");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'BatchActivate AdvancedNote:%'").Should().Be(1, "MỘT dòng nhật ký tổng kết của lô");

        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Reload, null, It.IsAny<CancellationToken>()), Times.Once, "lô có dòng commit ⇒ làm mới cache danh mục MỘT lần (R53.I)");

        var empty = await _rig.Request().Service.BatchActivateAsync(new BatchActionRequest { SelectedIds = [] });
        empty.Status.Should().BeFalse("không chọn dòng nào ⇒ từ chối");
    }

    /// <summary>Lô KHÔNG có dòng nào commit (BatchDelete toàn dòng còn <c>RoomAdvancedNote</c> ⇒ IN_USE hết; lô thiếu xác nhận; lô rỗng) ⇒ KHÔNG làm mới cache danh mục (R53.I: chỉ khi có dòng đã commit), dữ liệu nguyên vẹn.</summary>
    [Fact]
    public async Task BatchDelete_KhongDongNaoCommit_KhongLamMoiCacheDanhMuc()
    {
        var a = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var b = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        _rig.SeedRoomLink(101, a);
        _rig.SeedRoomLink(102, b);

        var allBlocked = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [a, b], ConfirmIrreversible = true });
        allBlocked.Data!.SuccessIds.Should().BeEmpty();
        allBlocked.Data.Failed.Select(f => (f.Id, f.Code)).Should().BeEquivalentTo([(a, "IN_USE"), (b, "IN_USE")]);

        var unconfirmed = await _rig.Request().Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [a] });
        unconfirmed.Status.Should().BeFalse();

        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(2, "không dòng nào bị xoá");
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Reload, null, It.IsAny<CancellationToken>()), Times.Never, "không có dòng commit ⇒ không làm mới cache");
    }
}
