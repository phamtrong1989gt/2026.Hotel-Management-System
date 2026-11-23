using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// (c) TRÙNG MÃ / TÊN THEO KHÁCH SẠN (R-02-02-4/5/6; A-60): duy nhất theo cặp <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> — cùng mã / tên ở HAI khách sạn được; cùng khách sạn bị chặn dưới ĐÚNG ô (khoá trường <c>Code</c> / <c>Name</c>), không phân biệt hoa thường,
/// tính cả khu vực Ngừng sử dụng; của khu vực đã XOÁ THẬT thì dùng lại được; Sửa loại trừ chính bản ghi. <c>DuplicateValidator</c> chạy trên repository có phạm vi nên so trong khách sạn của vai trò.
/// </summary>
public sealed class ZoneDuplicateByHotelTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Cùng Mã + Tên ở khách sạn 2 được; ở khách sạn 1 trùng Mã / Tên (khác hoa thường, kể cả khu vực Ngừng sử dụng) bị chặn đúng ô; xoá thật rồi dùng lại được; Sửa không tự trùng với chính mình nhưng trùng bản ghi khác thì bị chặn.</summary>
    [Fact]
    public async Task TrungMaTen_TheoKhachSan_CungMaOHaiKhachSanDuoc_CungKhachSanBiChan()
    {
        var first = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");
        await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV01", "Khu A");   // khách sạn KHÁC dùng lại cùng Mã / Tên ⇒ được
        _rig.Rows("SELECT HotelId FROM \"Zone\" WHERE Code = 'KV01' ORDER BY HotelId").Should().Equal("1", "2");

        var sameCode = await _rig.Request(ZoneServiceRig.Dept1).Service.Create(ZoneServiceRig.NewZone("kv01", "Khu khac"));
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Contain("đã tồn tại");

        var sameName = await _rig.Request(ZoneServiceRig.Dept1).Service.Create(ZoneServiceRig.NewZone("KV99", "  KHU a  "));   // khác hoa thường + khoảng trắng đầu / cuối đã cắt
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");

        var stop = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = first, Code = "KV01", Name = "Khu A", Type = EZoneType.Hotel, Status = false });
        stop.Status.Should().BeTrue();   // chưa có tầng / phòng ⇒ ngừng sử dụng được
        var stillHeld = await _rig.Request(ZoneServiceRig.Dept1).Service.Create(ZoneServiceRig.NewZone("KV01", "Khu moi"));
        stillHeld.Status.Should().BeFalse("khu vực chỉ Ngừng sử dụng vẫn giữ chỗ Mã / Tên (R-02-02-4)");
        stillHeld.Field.Should().Be("Code");

        var other = await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV02", "Khu B");
        var takeCode = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = other, Code = "kv01", Name = "Khu B", Type = EZoneType.Hotel, Status = true });
        takeCode.Status.Should().BeFalse("Sửa sang Mã của khu vực khác ⇒ trùng");
        takeCode.Field.Should().Be("Code");
        var keepSelf = await _rig.Request(ZoneServiceRig.Dept1).Service.Edit(new() { Id = other, Code = "KV02", Name = "Khu B moi", Type = EZoneType.Hotel, Status = true });
        keepSelf.Status.Should().BeTrue("kiểm trùng LOẠI TRỪ chính bản ghi đang sửa");

        var removed = await _rig.Request(ZoneServiceRig.Dept1).Service.Delete(first);
        removed.Status.Should().BeTrue();
        var reuse = await _rig.Request(ZoneServiceRig.Dept1).Service.Create(ZoneServiceRig.NewZone("KV01", "Khu A"));
        reuse.Status.Should().BeTrue("Mã / Tên của khu vực đã xoá THẬT dùng lại được (R-02-02-5)");
        _rig.Rows("SELECT HotelId, Code FROM \"Zone\" ORDER BY HotelId, Code").Should().Equal("1|KV01", "1|KV02", "2|KV01");
    }
}
