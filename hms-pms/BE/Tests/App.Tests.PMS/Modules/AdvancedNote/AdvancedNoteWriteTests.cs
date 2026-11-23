using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.AdvancedNote;

/// <summary>
/// Thêm / Sửa / Xoá ghi chú nâng cao (R-01-05-1…11, PRD 5.4–5.6): trùng Mã / Tên không phân biệt hoa thường kể cả bản ghi Ngừng sử dụng, miền Loại, Ngừng sử dụng khi còn <c>RoomAdvancedNote</c> (KHÔNG chặn — decisions #11),
/// Xoá chặn IN_USE kèm đúng số hàng nối, nhật ký MỘT dòng mỗi trường, vá cache danh mục (R51). Dịch vụ + repository + <c>OperationalContext</c> THẬT trên SQLite (<see cref="AdvancedNoteServiceRig"/>).
/// </summary>
public sealed class AdvancedNoteWriteTests : IDisposable
{
    private readonly AdvancedNoteServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Trùng Mã / Tên (khác hoa thường, thừa khoảng trắng, kể cả ghi chú Ngừng sử dụng) bị chặn dưới ĐÚNG ô, không ghi; Sửa loại trừ chính bản ghi nhưng trùng bản ghi KHÁC thì bị chặn; xoá thật rồi dùng lại được.</summary>
    [Fact]
    public async Task TrungMaTen_KhongPhanBietHoaThuong_TinhCaNgungSuDung_DungOChuaLoi()
    {
        var first = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");

        var sameCode = await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("gn01", "Tên khác"));
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Contain("đã tồn tại");

        var sameName = await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("GN99", "  PHÒNG HƯỚNG BIỂN  "));   // khác hoa thường + khoảng trắng đầu / cuối đã cắt
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(1, "hai lượt bị từ chối ⇒ không ghi gì");

        var stop = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(first, "GN01", "Phòng hướng biển", status: false));
        stop.Status.Should().BeTrue();
        var stillHeld = await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("GN01", "Tên mới"));
        stillHeld.Status.Should().BeFalse("ghi chú chỉ Ngừng sử dụng vẫn giữ chỗ Mã / Tên (R-01-05-4)");
        stillHeld.Field.Should().Be("Code");

        var other = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        var takeCode = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(other, "gn01", "Cần dọn kỹ"));
        takeCode.Status.Should().BeFalse("Sửa sang Mã của ghi chú khác ⇒ trùng");
        takeCode.Field.Should().Be("Code");
        var keepSelf = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(other, "GN02", "Cần dọn kỹ hơn"));
        keepSelf.Status.Should().BeTrue("kiểm trùng LOẠI TRỪ chính bản ghi đang sửa");

        var removed = await _rig.Request().Service.Delete(first);
        removed.Status.Should().BeTrue();
        var reuse = await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("GN01", "Phòng hướng biển"));
        reuse.Status.Should().BeTrue("Mã / Tên của ghi chú đã xoá THẬT dùng lại được (R-01-05-4)");
        _rig.Rows("SELECT Code FROM \"AdvancedNote\" ORDER BY Code").Should().Equal("GN01", "GN02");
    }

    /// <summary>Loại ngoài miền {trống, 0, 1} bị từ chối dưới ô Loại ở cả Thêm lẫn Sửa và không ghi; Loại trống và 0 / 1 hợp lệ — trống lưu NULL (R-01-05-10).</summary>
    [Fact]
    public async Task Loai_NgoaiMien_BiTuChoiDuoiOLoai_TrongVaGiaTriHopLe_DuocLuu()
    {
        var bad = await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("GN01", type: (EAdvancedNoteType)5));
        bad.Status.Should().BeFalse();
        bad.Field.Should().Be("Type");
        bad.Message.Should().Be("Loại không hợp lệ");
        _rig.Count("SELECT COUNT(*) FROM \"AdvancedNote\"").Should().Be(0);

        var unclassified = await _rig.CreateNoteAsync("GN02");
        var guest = await _rig.CreateNoteAsync("GN03", type: EAdvancedNoteType.GuestFacing);
        var internalOnly = await _rig.CreateNoteAsync("GN04", type: EAdvancedNoteType.InternalOnly);
        _rig.Rows("SELECT Code, IFNULL(Type, 'NULL') FROM \"AdvancedNote\" ORDER BY Id").Should().Equal("GN02|NULL", "GN03|0", "GN04|1");

        var badEdit = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(unclassified, "GN02", "Ghi chu GN02", type: (EAdvancedNoteType)9));
        badEdit.Status.Should().BeFalse();
        badEdit.Field.Should().Be("Type");
        _rig.Rows($"SELECT IFNULL(Type, 'NULL') FROM \"AdvancedNote\" WHERE Id = {unclassified}").Should().Equal("NULL");

        var toInternal = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(unclassified, "GN02", "Ghi chu GN02", type: EAdvancedNoteType.InternalOnly));
        toInternal.Status.Should().BeTrue();
        toInternal.Data!.Type.Should().Be(EAdvancedNoteType.InternalOnly);

        var clear = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(guest, "GN03", "Ghi chu GN03", type: null));
        clear.Status.Should().BeTrue("bỏ chọn Loại ⇒ quay về «Chưa phân loại» (NULL)");
        _rig.Rows($"SELECT IFNULL(Type, 'NULL') FROM \"AdvancedNote\" WHERE Id = {guest}").Should().Equal("NULL");
        _rig.Rows($"SELECT Type FROM \"AdvancedNote\" WHERE Id = {internalOnly}").Should().Equal("1");
    }

    /// <summary>Ngừng sử dụng một ghi chú CÒN <c>RoomAdvancedNote</c> tham chiếu KHÔNG bị máy chủ chặn (cảnh báo M4 là của giao diện — decisions #11, R-01-05-8); ghi người sửa; nhật ký đúng một dòng mỗi trường đổi; Sửa không đổi gì ⇒ không ghi.</summary>
    [Fact]
    public async Task NgungSuDung_KhiConRoomAdvancedNote_KhongChan_GhiNhatKyMotDongMoiTruong_KhongDoiThiKhongGhi()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        _rig.SeedRoomLink(roomId: 101, advancedNoteId: id);
        _rig.SeedRoomLink(roomId: 102, advancedNoteId: id);
        _rig.LogActions().Should().Equal(
            "Mã: (trống) → 'GN01'", "Tên: (trống) → 'Phòng hướng biển'", "Loại: (trống) → Chưa phân loại", "Trạng thái: (trống) → Sử dụng");

        var stop = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(id, "GN01", "Phòng hướng biển", status: false));

        stop.Status.Should().BeTrue("máy chủ KHÔNG ép xác nhận khi còn tham chiếu");
        _rig.Rows($"SELECT Status, UpdatedUser FROM \"AdvancedNote\" WHERE Id = {id}").Should().Equal($"0|{AdvancedNoteServiceRig.ActorId}");
        _rig.LogActions().Skip(4).Should().Equal(["Trạng thái: Sử dụng → Ngừng sử dụng"]);

        var multi = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(id, "GN01-B", "Phòng hướng biển", EAdvancedNoteType.GuestFacing, status: false));
        multi.Status.Should().BeTrue();
        _rig.LogActions().Skip(5).Should().Equal(["Mã: 'GN01' → 'GN01-B'", "Loại: Chưa phân loại → Khách thấy được"]);

        var logsBefore = _rig.LogActions().Count;
        var noChange = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(id, "GN01-B", "Phòng hướng biển", EAdvancedNoteType.GuestFacing, status: false));
        noChange.Status.Should().BeTrue();
        _rig.LogActions().Count.Should().Be(logsBefore, "không trường nào đổi ⇒ không ghi nhật ký");

        var gone = await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(9999, "XX", "Không còn"));
        gone.Status.Should().BeFalse();
        gone.Message.Should().Be("Dữ liệu không tồn tại");
    }

    /// <summary>Xoá: còn <c>RoomAdvancedNote</c> ⇒ chặn IN_USE kèm đúng số hàng nối, giữ bản ghi, không ghi nhật ký xoá; hết tham chiếu ⇒ xoá THẬT + một dòng nhật ký; không còn ⇒ «Dữ liệu không tồn tại». Hàng nối của ghi chú KHÁC không bị tính.</summary>
    [Fact]
    public async Task Xoa_KhiConRoomAdvancedNote_IN_USE_ConKhongThamChieu_XoaThat()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        var other = await _rig.CreateNoteAsync("GN02", "Cần dọn kỹ");
        _rig.SeedRoomLink(101, id);
        _rig.SeedRoomLink(102, id);
        _rig.SeedRoomLink(101, other);   // ghi chú khác — không tính vào GN01

        var blocked = await _rig.Request().Service.Delete(id);
        blocked.Status.Should().BeFalse();
        blocked.Message.Should().Be("Không thể xoá vì đã có 2 bản ghi khác sử dụng");
        _rig.Count($"SELECT COUNT(*) FROM \"AdvancedNote\" WHERE Id = {id}").Should().Be(1, "giữ bản ghi khi còn tham chiếu");
        _rig.LogActions().Should().NotContain(a => a.StartsWith("Xóa ghi chú nâng cao"));

        _rig.Execute($"DELETE FROM \"RoomAdvancedNote\" WHERE AdvancedNoteId = {id}");
        var removed = await _rig.Request().Service.Delete(id);
        removed.Status.Should().BeTrue();
        removed.Data!.Code.Should().Be("GN01");
        _rig.Count($"SELECT COUNT(*) FROM \"AdvancedNote\" WHERE Id = {id}").Should().Be(0);
        _rig.LogActions().Should().Contain("Xóa ghi chú nâng cao: 'Phòng hướng biển' (mã 'GN01')");

        var gone = await _rig.Request().Service.Delete(id);
        gone.Status.Should().BeFalse();
        gone.Message.Should().Be("Dữ liệu không tồn tại");
    }

    /// <summary>Mỗi thao tác ghi vá cache danh mục (R51): Thêm → <c>Create</c>, Sửa → <c>Edit</c>, Xoá → <c>Delete</c>; thao tác bị từ chối (trùng Mã) KHÔNG vá.</summary>
    [Fact]
    public async Task GhiDanhMuc_VaCacheDanhMucMoiThaoTac_KhiThanhCong()
    {
        var id = await _rig.CreateNoteAsync("GN01");
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Create, It.Is<App.Modules.PMS.Domain.AdvancedNote?>(n => n != null && n.Id == id), It.IsAny<CancellationToken>()), Times.Once);

        (await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(id, "GN01", "Tên mới"))).Status.Should().BeTrue();
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Edit, It.IsAny<App.Modules.PMS.Domain.AdvancedNote?>(), It.IsAny<CancellationToken>()), Times.Once);

        (await _rig.Request().Service.Create(AdvancedNoteServiceRig.NewNote("gn01"))).Status.Should().BeFalse();
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Create, It.IsAny<App.Modules.PMS.Domain.AdvancedNote?>(), It.IsAny<CancellationToken>()), Times.Once, "Thêm bị từ chối ⇒ không vá cache");

        (await _rig.Request().Service.Delete(id)).Status.Should().BeTrue();
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Delete, It.IsAny<App.Modules.PMS.Domain.AdvancedNote?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>GỌI THẲNG dịch vụ Sửa (không qua MVC) với <c>Status = null</c> ⇒ bị từ chối ngay dưới ô Trạng thái ("Trạng thái không được để trống"), KHÔNG lặng lẽ bật lại ghi chú đang Ngừng sử dụng; hàng không đổi, không nhật ký mới, không vá cache (guard của dịch vụ che đường không qua DataAnnotations).</summary>
    [Fact]
    public async Task Sua_GoiThangDichVu_ThieuStatus_BiTuChoiDuoiOTrangThai_HangKhongDoi()
    {
        var id = await _rig.CreateNoteAsync("GN01", "Phòng hướng biển");
        (await _rig.Request().Service.Edit(AdvancedNoteServiceRig.EditNote(id, "GN01", "Phòng hướng biển", status: false))).Status.Should().BeTrue();
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.Request().Service.Edit(new EditAdvancedNoteCommand { Id = id, Code = "GN01-X", Name = "Tên mới", Type = EAdvancedNoteType.GuestFacing, Status = null });

        response.Status.Should().BeFalse();
        response.Field.Should().Be("Status");
        response.Message.Should().Be("Trạng thái không được để trống");
        _rig.Rows($"SELECT Code, Name, IFNULL(Type, 'NULL'), Status FROM \"AdvancedNote\" WHERE Id = {id}").Should().Equal(["GN01|Phòng hướng biển|NULL|0"], "hàng nguyên vẹn, vẫn Ngừng sử dụng");
        _rig.LogActions().Count.Should().Be(logsBefore, "bị từ chối ⇒ không nhật ký mới");
        _rig.Cache.Verify(c => c.ExecuteAsync(ECacheAction.Edit, It.IsAny<App.Modules.PMS.Domain.AdvancedNote?>(), It.IsAny<CancellationToken>()), Times.Once, "chỉ lần Sửa hợp lệ ở đầu ca vá cache");
    }
}
