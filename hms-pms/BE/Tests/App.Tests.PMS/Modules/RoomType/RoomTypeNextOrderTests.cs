namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (f) <c>GetNextOrder</c> (R-02-04-9): Thứ tự điền sẵn = Thứ tự LỚN NHẤT của mọi loại phòng CÙNG KHÁCH SẠN (kể cả Ngừng sử dụng) + 1; chưa có loại phòng ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền). Tính RIÊNG từng khách sạn; chỉ ĐỌC (không ghi, không tự tăng khi lưu).
/// </summary>
public sealed class RoomTypeNextOrderTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Khách sạn chưa có ⇒ 1; có Thứ tự 0 ⇒ 1; có 3 và 5 (loại 5 đã Ngừng sử dụng) ⇒ 6; khách sạn khác không ảnh hưởng; 9999 ⇒ trần 9999; gọi nhiều lần không đổi dữ liệu; lưu với Thứ tự do người dùng chọn KHÔNG bị tự tăng.</summary>
    [Fact]
    public async Task GetNextOrder_LonNhatCongMot_TheoTungKhachSan_KeCaNgungSuDung_ChamTran9999()
    {
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(1, "chưa có loại phòng ⇒ 1");

        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "Z0", "Thu tu 0", order: 0);
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(1, "lớn nhất = 0 ⇒ 1");

        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "Z3", "Thu tu 3", order: 3);
        var five = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "Z5", "Thu tu 5", order: 5);
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(6);

        var stop = await _rig.Request(RoomTypeServiceRig.Dept1).Service.Edit(new() { Id = five, Code = "Z5", Name = "Thu tu 5", GuestNumber = 2, Order = 5, Status = false });
        stop.Status.Should().BeTrue();
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(6, "tính cả loại phòng Ngừng sử dụng");

        (await _rig.Request(RoomTypeServiceRig.Dept2).Service.GetNextOrder()).Data!.Order.Should().Be(1, "khách sạn 2 chưa có loại phòng — không bị ảnh hưởng bởi khách sạn 1");
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "Q1", "Cao nhat", order: 9999);
        (await _rig.Request(RoomTypeServiceRig.Dept2).Service.GetNextOrder()).Data!.Order.Should().Be(9999, "lớn nhất = 9999 ⇒ trần miền 0..9999");
        (await _rig.Request(RoomTypeServiceRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(6, "khách sạn 1 vẫn 6");

        _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(4, "GetNextOrder chỉ đọc — không ghi dòng nào (chỉ 3 loại phòng của khách sạn 1 + 1 của khách sạn 2 đã tạo ở trên)");
        _rig.Rows("SELECT Code, \"Order\" FROM \"RoomType\" WHERE HotelId = 1 ORDER BY Code").Should().Equal("Z0|0", "Z3|3", "Z5|5");   // lưu giữ đúng Thứ tự người dùng chọn, không tự tăng
    }
}
