namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// THÊM / SỬA + NHẬT KÝ (R-03-01-9/10/16/18/19; A-67): mặc định khi thêm (OTA = không, Sử dụng); cột kiểm toán; Mã sửa được; cờ <c>IsOta</c> sửa mọi lúc và ghi MỘT dòng nhật ký «Nhóm OTA: Không → Có» (kể cả cờ này); không trường nào đổi ⇒ không ghi;
/// lệnh Sửa thiếu cờ bắt buộc bị từ chối đúng trường (lessons #13). Dịch vụ + <c>LogService</c> + <c>OperationalContext</c> THẬT trên SQLite.
/// </summary>
public sealed class PartnerGroupEditAndLogTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thêm: mặc định OTA = không, Trạng thái = Sử dụng, HotelId = khách sạn của vai trò, CreatedUser = người đăng nhập, cột sửa trống; nhật ký MỘT dòng mỗi trường.</summary>
    [Fact]
    public async Task Them_MacDinhKhongOtaVaSuDung_HotelIdTuVaiTro_NhatKyMotDongMoiTruong()
    {
        var request = _rig.Request(PartnerGroupServiceRig.Dept2);
        var created = await request.Service.Create(new() { Code = "OTA", Name = "Khach OTA" });
        created.Status.Should().BeTrue(created.Message + " " + request.Errors);

        _rig.Rows("SELECT HotelId, Code, Name, IsOta, Status, CreatedUser, IFNULL(UpdatedUser, ''), IFNULL(UpdatedDate, '') FROM \"PartnerGroup\"")
            .Should().Equal(["2|OTA|Khach OTA|0|1|7||"], "HotelId suy từ vai trò (đơn vị 22 → khách sạn 2); Status mặc định true, IsOta mặc định false");
        _rig.Rows("SELECT Action FROM \"Log\" ORDER BY Id").Should().Equal(
            "Mã: (trống) → 'OTA'", "Tên: (trống) → 'Khach OTA'", "Nhóm OTA: (trống) → Không", "Trạng thái: (trống) → Sử dụng");
    }

    /// <summary>Sửa: đổi Mã (R-03-01-9), cờ OTA, Trạng thái ⇒ MỘT dòng nhật ký «trường: cũ → mới» mỗi trường đổi + UpdatedDate / UpdatedUser; HotelId KHÔNG đổi dù lệnh mang HotelId của chính mình; không trường nào đổi ⇒ không ghi, không thêm nhật ký.</summary>
    [Fact]
    public async Task Sua_MaVaCoOtaSuaDuoc_MotDongNhatKyMoiTruongDoi_KhongDoiThiKhongGhi()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");
        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var request = _rig.Request(PartnerGroupServiceRig.Dept1);
        var edited = await request.Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), HotelId = 1, Code = "OTA2", Name = "Khach OTA", IsOta = true, Status = false });
        edited.Status.Should().BeTrue(edited.Message + " " + request.Errors);
        _rig.Rows($"SELECT HotelId, Code, Name, IsOta, Status, UpdatedUser, UpdatedDate IS NOT NULL FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("1|OTA2|Khach OTA|1|0|7|1");
        _rig.Rows($"SELECT Action FROM \"Log\" WHERE Id > {logsBefore} ORDER BY Id").Should().Equal(
            ["Mã: 'OTA' → 'OTA2'", "Nhóm OTA: Không → Có", "Trạng thái: Sử dụng → Ngừng sử dụng"], "đúng MỘT dòng cho mỗi trường đổi; Tên không đổi ⇒ không có dòng");

        var again = _rig.Request(PartnerGroupServiceRig.Dept1);
        var logsMid = _rig.Count("SELECT COUNT(*) FROM \"Log\"");
        var same = await again.Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA2", Name = "Khach OTA", IsOta = true, Status = false });
        same.Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsMid, "không trường nào đổi ⇒ không thêm nhật ký");

        var onlyOta = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA2", Name = "Khach OTA", IsOta = false, Status = false });
        onlyOta.Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Nhóm OTA: Có → Không'").Should().Be(1, "đổi RIÊNG cờ OTA cũng ghi một dòng, nhóm đã dùng vẫn sửa được mọi lúc (R-03-01-16)");
    }

    /// <summary>Sửa gọi thẳng dịch vụ (không qua MVC) thiếu <c>IsOta</c> hoặc <c>Status</c> ⇒ từ chối đúng trường, KHÔNG ghi (không lặng lẽ tắt cờ / bật lại nhóm Ngừng sử dụng); Id không còn ⇒ «Dữ liệu không tồn tại».</summary>
    [Fact]
    public async Task Sua_ThieuIsOtaHoacStatus_BiTuChoi_IdKhongConLaNotFound()
    {
        var id = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA", isOta: true);

        var noOta = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA", Name = "Khach OTA", IsOta = null, Status = true });
        (noOta.Status, noOta.Field).Should().Be((false, "IsOta"));
        var noStatus = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = id, ExpectedUpdatedDate = _rig.StampOf(id), Code = "OTA", Name = "Khach OTA", IsOta = true, Status = null });
        (noStatus.Status, noStatus.Field).Should().Be((false, "Status"));
        _rig.Rows($"SELECT IsOta, Status FROM \"PartnerGroup\" WHERE Id = {id}").Should().Equal("1|1");

        var gone = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = 9999, ExpectedUpdatedDate = _rig.StampOf(9999), Code = "X", Name = "X", IsOta = false, Status = true });
        gone.Status.Should().BeFalse();
        gone.Message.Should().Be("Dữ liệu không tồn tại");
        (await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Delete(9999)).Message.Should().Be("Dữ liệu không tồn tại");
    }
}
