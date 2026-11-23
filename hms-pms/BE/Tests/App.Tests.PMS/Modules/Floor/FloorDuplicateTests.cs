namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (c) TRÙNG MÃ / TÊN (R-02-03-4/6/7; OQ-M02-028 theo mặc định; A-60): Mã duy nhất THEO KHÁCH SẠN — cặp <c>(HotelId, Code)</c>; Tên duy nhất THEO KHU VỰC — bộ ba <c>(HotelId, ZoneId, Name)</c>. Cùng Mã ở HAI khách sạn được; cùng khách sạn bị chặn dưới ĐÚNG ô (khoá trường <c>Code</c> / <c>Name</c>), không phân biệt hoa thường,
/// tính cả tầng Ngừng sử dụng; hai khu vực CÙNG khách sạn dùng chung Tên được nhưng KHÔNG dùng chung Mã; của tầng đã XOÁ THẬT thì dùng lại được; Sửa loại trừ chính bản ghi và so Tên theo khu vực HIỆN CỦA tầng.
/// Mã đi qua <c>DuplicateValidator</c> của lõi (câu «{nhãn} 'X' đã tồn tại»); Tên theo khu vực là pre-check riêng cùng câu mẫu (decisions #11 / #12).
/// </summary>
public sealed class FloorDuplicateTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Cùng Mã + Tên ở khách sạn 2 được; ở khách sạn 1 trùng Mã (khác hoa thường, kể cả tầng Ngừng sử dụng) bị chặn đúng ô <c>Code</c> dù khác khu vực; trùng Tên (khác hoa thường + khoảng trắng đầu / cuối) CÙNG khu vực bị chặn đúng ô <c>Name</c>,
    /// nhưng KHÁC khu vực thì được; Sửa không tự trùng với chính mình, sang Mã / Tên của tầng khác thì bị chặn (Tên so theo khu vực của tầng); xoá thật rồi dùng lại được.
    /// </summary>
    [Fact]
    public async Task TrungMaTheoKhachSan_TrungTenTheoKhuVuc_HoaThuong_KeCaNgungSuDung_SuaLoaiTruChinhNo()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(1, "KV-B", "Khu B");
        var zoneOther = _rig.SeedZone(2, "KV-C", "Khu C");
        var first = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "T01", "Tang 1");
        await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneOther, "T01", "Tang 1");   // khách sạn KHÁC dùng lại cùng Mã / Tên ⇒ được
        _rig.Rows("SELECT HotelId FROM \"Floor\" WHERE Code = 'T01' ORDER BY HotelId").Should().Equal("1", "2");

        var sameCode = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneB, "t01", "Tang khac"));   // Mã trùng theo KHÁCH SẠN (khác khu vực, khác hoa thường)
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Be("Mã tầng 't01' đã tồn tại");

        var sameName = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneA, "T99", "  TANG 1  "));   // Tên trùng CÙNG khu vực (khác hoa thường + khoảng trắng đã cắt)
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");
        sameName.Message.Should().Be("Tên tầng 'TANG 1' đã tồn tại");

        var otherZone = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneB, "T02", "Tang 1"));   // cùng Tên, KHÁC khu vực ⇒ được
        otherZone.Status.Should().BeTrue("Tên chỉ duy nhất trong cùng khu vực (R-02-03-6)");

        var stop = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(first, "T01", "Tang 1", 1, status: false));
        stop.Status.Should().BeTrue();   // chưa có phòng ⇒ ngừng sử dụng được
        var stillHeld = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneA, "T01", "Moi"));
        stillHeld.Status.Should().BeFalse("tầng chỉ Ngừng sử dụng vẫn giữ chỗ Mã (R-02-03-4)");
        stillHeld.Field.Should().Be("Code");
        var stillHeldName = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneA, "T77", "Tang 1"));
        stillHeldName.Status.Should().BeFalse("tầng chỉ Ngừng sử dụng vẫn giữ chỗ Tên trong khu vực (R-02-03-6)");
        stillHeldName.Field.Should().Be("Name");

        var second = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "T03", "Tang 3", order: 3);
        var takeCode = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(second, "t01", "Tang 3", 3, status: true));
        takeCode.Status.Should().BeFalse("Sửa sang Mã của tầng khác ⇒ trùng");
        takeCode.Field.Should().Be("Code");
        var takeName = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(second, "T03", "TANG 1", 3, status: true));
        takeName.Status.Should().BeFalse("Sửa sang Tên của tầng khác CÙNG khu vực ⇒ trùng");
        takeName.Field.Should().Be("Name");
        var keepSelf = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(second, "T03", "Tang 3 moi", 3, status: true));
        keepSelf.Status.Should().BeTrue("kiểm trùng LOẠI TRỪ chính bản ghi đang sửa");
        var crossZoneName = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(otherZone.Data!.Id, "T02", "TANG 3 MOI", 1, status: true));   // «Tang 3 moi» đang có ở khu vực A, tầng T02 nằm khu vực B
        crossZoneName.Status.Should().BeTrue("Tên chỉ so trong khu vực HIỆN CỦA tầng — khu vực B chưa có «Tang 3 moi»");

        var removed = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(first);
        removed.Status.Should().BeTrue();
        var reuse = await _rig.Request(FloorServiceRig.Dept1).Service.Create(FloorServiceRig.NewFloor(zoneA, "T01", "Tang 1"));
        reuse.Status.Should().BeTrue("Mã / Tên của tầng đã xoá THẬT dùng lại được (R-02-03-7)");
        _rig.Rows("SELECT HotelId, Code FROM \"Floor\" ORDER BY HotelId, Code").Should().Equal("1|T01", "1|T02", "1|T03", "2|T01");
    }
}
