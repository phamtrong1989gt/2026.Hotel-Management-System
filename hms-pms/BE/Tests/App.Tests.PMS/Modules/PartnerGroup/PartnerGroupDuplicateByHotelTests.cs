namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// TRÙNG MÃ / TÊN THEO KHÁCH SẠN (R-03-01-5/6/7/8; A-60): duy nhất theo cặp <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> — cùng mã / tên ở HAI khách sạn được; cùng khách sạn bị chặn dưới ĐÚNG ô (khoá trường <c>Code</c> / <c>Name</c>),
/// KHÔNG phân biệt hoa thường, sau khi bỏ khoảng trắng đầu / cuối, tính cả nhóm Ngừng sử dụng; của nhóm đã XOÁ THẬT thì dùng lại được; Sửa loại trừ chính bản ghi. <c>DuplicateValidator</c> chạy trên repository có phạm vi nên so trong khách sạn của vai trò.
/// </summary>
public sealed class PartnerGroupDuplicateByHotelTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Cùng Mã + Tên ở khách sạn 2 được; ở khách sạn 1 trùng Mã / Tên (khác hoa thường + khoảng trắng, kể cả nhóm Ngừng sử dụng) bị chặn đúng ô; xoá thật rồi dùng lại được; Sửa không tự trùng với chính nó, Sửa sang Mã của nhóm khác bị chặn.</summary>
    [Fact]
    public async Task TrungMaTen_TheoKhachSan_CungMaOHaiKhachSanDuoc_CungKhachSanBiChan_KeCaNgungSuDung()
    {
        var first = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA", isOta: true);
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "OTA", "Khach OTA");   // khách sạn KHÁC dùng lại cùng Mã / Tên ⇒ được
        _rig.Rows("SELECT HotelId FROM \"PartnerGroup\" WHERE Code = 'OTA' ORDER BY HotelId").Should().Equal("1", "2");

        var sameCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("  ota ", "Ten khac"));   // khác hoa thường + khoảng trắng đầu / cuối
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Contain("đã tồn tại");

        var sameName = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("DAI_LY", "  KHACH ota  "));
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");

        var stop = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = first, ExpectedUpdatedDate = _rig.StampOf(first), Code = "OTA", Name = "Khach OTA", IsOta = true, Status = false });
        stop.Status.Should().BeTrue("Ngừng sử dụng KHÔNG bị chặn (R-03-01-12)");
        var stillHeld = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("OTA", "Ten moi"));
        stillHeld.Status.Should().BeFalse("nhóm chỉ Ngừng sử dụng vẫn giữ chỗ Mã / Tên (R-03-01-5, R-03-01-7)");
        stillHeld.Field.Should().Be("Code");

        var other = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "KHACH_LE", "Khach le");
        var takeCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = other, ExpectedUpdatedDate = _rig.StampOf(other), Code = "ota", Name = "Khach le", IsOta = false, Status = true });
        takeCode.Status.Should().BeFalse();
        takeCode.Field.Should().Be("Code");
        takeCode.Message.Should().Be("Mã không đổi được sau khi tạo", "Mã khoá sau khi tạo (R-03-01-9) ⇒ không còn đường 'sửa sang Mã của nhóm khác'; chặn trước kiểm trùng");
        var takeName = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = other, ExpectedUpdatedDate = _rig.StampOf(other), Code = "KHACH_LE", Name = "khach ota", IsOta = false, Status = true });
        takeName.Status.Should().BeFalse();
        takeName.Field.Should().Be("Name");
        var self = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Edit(new() { Id = other, ExpectedUpdatedDate = _rig.StampOf(other), Code = "KHACH_LE", Name = "Khach le", IsOta = true, Status = true });   // giữ nguyên Mã của CHÍNH NÓ + bật OTA ⇒ không tự trùng
        self.Status.Should().BeTrue(self.Message + " " + _rig.Request(PartnerGroupServiceRig.Dept1).Errors);

        var removed = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Delete(first);
        removed.Status.Should().BeTrue("nhóm không còn tham chiếu ⇒ xoá thật");
        var reuse = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("OTA", "Khach OTA"));
        reuse.Status.Should().BeTrue("Mã / Tên của nhóm đã xoá thật dùng lại được (R-03-01-7)");
    }

    /// <summary>Mã / Tên bỏ khoảng trắng đầu cuối khi lưu; rỗng (kể cả toàn khoảng trắng) hoặc vượt 50 / 200 ký tự bị từ chối dưới đúng ô, KHÔNG ghi (R-03-01-3/4).</summary>
    [Fact]
    public async Task MaTen_CatKhoangTrang_RongHoacQuaDai_BiTuChoiDuoiDungO()
    {
        var created = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("  DAI_LY  ", "  Dai ly  "));
        created.Data!.Code.Should().Be("DAI_LY");
        created.Data.Name.Should().Be("Dai ly");

        var blankCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("   ", "Ten"));
        (blankCode.Status, blankCode.Field).Should().Be((false, "Code"));
        var longCode = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup(new string('A', 51), "Ten"));
        (longCode.Status, longCode.Field).Should().Be((false, "Code"));
        var blankName = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("MA", "   "));
        (blankName.Status, blankName.Field).Should().Be((false, "Name"));
        var longName = await _rig.Request(PartnerGroupServiceRig.Dept1).Service.Create(PartnerGroupServiceRig.NewGroup("MB", new string('B', 201)));
        (longName.Status, longName.Field).Should().Be((false, "Name"));
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(1, "bốn lệnh sai không ghi gì");
    }
}
