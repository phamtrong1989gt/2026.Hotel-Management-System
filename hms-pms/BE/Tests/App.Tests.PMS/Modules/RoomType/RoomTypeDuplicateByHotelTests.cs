namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (c) TRÙNG MÃ / TÊN THEO KHÁCH SẠN (R-02-04-4/5/6; A-60): duy nhất theo cặp <c>(HotelId, Code)</c> / <c>(HotelId, Name)</c> — cùng mã / tên ở HAI khách sạn được; cùng khách sạn bị chặn dưới ĐÚNG ô (khoá trường <c>Code</c> / <c>Name</c>), không phân biệt hoa thường,
/// tính cả loại phòng Ngừng sử dụng; của loại phòng đã XOÁ THẬT thì dùng lại được; Sửa loại trừ chính bản ghi. <c>DuplicateValidator</c> chạy trên repository có phạm vi nên so trong khách sạn của vai trò.
/// </summary>
public sealed class RoomTypeDuplicateByHotelTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Cùng Mã + Tên ở khách sạn 2 được; ở khách sạn 1 trùng Mã / Tên (khác hoa thường, kể cả loại phòng Ngừng sử dụng) bị chặn đúng ô; xoá thật rồi dùng lại được; Sửa không tự trùng với chính mình nhưng trùng bản ghi khác thì bị chặn.</summary>
    [Fact]
    public async Task TrungMaTen_TheoKhachSan_CungMaOHaiKhachSanDuoc_CungKhachSanBiChan()
    {
        var first = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "STD", "Standard");   // khách sạn KHÁC dùng lại cùng Mã / Tên ⇒ được
        _rig.Rows("SELECT HotelId FROM \"RoomType\" WHERE Code = 'STD' ORDER BY HotelId").Should().Equal("1", "2");

        var sameCode = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(RoomTypeServiceRig.NewRoomType("std", "Khac"));
        sameCode.Status.Should().BeFalse();
        sameCode.Field.Should().Be("Code");
        sameCode.Message.Should().Contain("đã tồn tại");

        var sameName = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(RoomTypeServiceRig.NewRoomType("XYZ", "  STANDARD  "));   // khác hoa thường + khoảng trắng đầu / cuối đã cắt
        sameName.Status.Should().BeFalse();
        sameName.Field.Should().Be("Name");

        var stop = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = first, Code = "STD", Name = "Standard", GuestNumber = 2, Order = 1, Status = false });
        stop.Status.Should().BeTrue();   // chưa có phòng ⇒ ngừng sử dụng được
        var stillHeld = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(RoomTypeServiceRig.NewRoomType("STD", "Moi"));
        stillHeld.Status.Should().BeFalse("loại phòng chỉ Ngừng sử dụng vẫn giữ chỗ Mã / Tên (R-02-04-4)");
        stillHeld.Field.Should().Be("Code");

        var other = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "DLX", "Deluxe", order: 2);
        var takeCode = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = other, Code = "std", Name = "Deluxe", GuestNumber = 2, Order = 2, Status = true });
        takeCode.Status.Should().BeFalse("Sửa sang Mã của loại phòng khác ⇒ trùng");
        takeCode.Field.Should().Be("Code");
        var keepSelf = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = other, Code = "DLX", Name = "Deluxe moi", GuestNumber = 3, Order = 2, Status = true });
        keepSelf.Status.Should().BeTrue("kiểm trùng LOẠI TRỪ chính bản ghi đang sửa");

        var removed = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Delete(first);
        removed.Status.Should().BeTrue();
        var reuse = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Create(RoomTypeServiceRig.NewRoomType("STD", "Standard"));
        reuse.Status.Should().BeTrue("Mã / Tên của loại phòng đã xoá THẬT dùng lại được (R-02-04-5)");
        _rig.Rows("SELECT HotelId, Code FROM \"RoomType\" ORDER BY HotelId, Code").Should().Equal("1|DLX", "1|STD", "2|STD");

        var list = await _rig.Request(RoomTypeServiceRig.Dept1).Service.SearchPagedAsync(new());
        list.Data!.Select(x => x.Code).Should().Equal("STD", "DLX");   // thứ tự mặc định Thứ tự tăng dần (STD = 1, DLX = 2) rồi Mã — KHÔNG theo Mã (R-02-04-17)
    }
}
