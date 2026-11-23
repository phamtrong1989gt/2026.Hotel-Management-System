using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (f) <c>GetNextOrder</c> (R-02-03-9): Thứ tự điền sẵn = Thứ tự LỚN NHẤT của mọi tầng CÙNG KHU VỰC (kể cả Ngừng sử dụng) + 1; khu vực chưa có tầng ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền). Tính RIÊNG từng khu vực (kể cả hai khu vực cùng khách sạn) và từng khách sạn;
/// chỉ ĐỌC (không ghi, không tự tăng khi lưu).
/// </summary>
public sealed class FloorNextOrderTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> NextAsync(int department, int zoneId)
        => (await _rig.Request(department).Service.GetNextOrder(new FloorNextOrderCommand { ZoneId = zoneId })).Data!.Order;

    /// <summary>Khu vực chưa có tầng ⇒ 1; có Thứ tự 0 ⇒ 1; có 3 và 5 (tầng 5 đã Ngừng sử dụng) ⇒ 6; khu vực khác CÙNG khách sạn và khách sạn khác không ảnh hưởng; 9999 ⇒ trần 9999; gọi nhiều lần không đổi dữ liệu; lưu với Thứ tự do người dùng chọn KHÔNG bị tự tăng.</summary>
    [Fact]
    public async Task GetNextOrder_LonNhatCuaKhuVucCongMot_KeCaNgungSuDung_ChamTran9999_KhongLanKhuVucKhac()
    {
        var zoneA = _rig.SeedZone(1, "KV-A", "Khu A");
        var zoneB = _rig.SeedZone(1, "KV-B", "Khu B");
        var zoneC = _rig.SeedZone(2, "KV-C", "Khu C");

        (await NextAsync(FloorServiceRig.Dept1, zoneA)).Should().Be(1, "khu vực chưa có tầng ⇒ 1");

        await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "Z0", "Thu tu 0", order: 0);
        (await NextAsync(FloorServiceRig.Dept1, zoneA)).Should().Be(1, "lớn nhất = 0 ⇒ 1");

        await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "Z3", "Thu tu 3", order: 3);
        var five = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneA, "Z5", "Thu tu 5", order: 5);
        (await NextAsync(FloorServiceRig.Dept1, zoneA)).Should().Be(6);

        var stop = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(five, "Z5", "Thu tu 5", 5, status: false));
        stop.Status.Should().BeTrue();
        (await NextAsync(FloorServiceRig.Dept1, zoneA)).Should().Be(6, "tính cả tầng Ngừng sử dụng");

        await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zoneB, "Y1", "Khu B tang 1", order: 40);
        (await NextAsync(FloorServiceRig.Dept1, zoneB)).Should().Be(41, "tính RIÊNG từng khu vực");
        (await NextAsync(FloorServiceRig.Dept1, zoneA)).Should().Be(6, "khu vực A không lẫn Thứ tự 40 của khu vực B");

        (await NextAsync(FloorServiceRig.Dept2, zoneC)).Should().Be(1, "khách sạn 2 chưa có tầng — không bị ảnh hưởng bởi khách sạn 1");
        await _rig.CreateFloorAsync(FloorServiceRig.Dept2, zoneC, "Q1", "Cao nhat", order: 9999);
        (await NextAsync(FloorServiceRig.Dept2, zoneC)).Should().Be(9999, "lớn nhất = 9999 ⇒ trần miền 0..9999");

        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(5, "GetNextOrder chỉ đọc — không ghi dòng nào (4 tầng khách sạn 1 + 1 tầng khách sạn 2 đã tạo ở trên)");
        _rig.Rows("SELECT Code, \"Order\" FROM \"Floor\" WHERE HotelId = 1 AND ZoneId = " + zoneA + " ORDER BY Code").Should().Equal("Z0|0", "Z3|3", "Z5|5");   // lưu giữ đúng Thứ tự người dùng chọn, không tự tăng
    }
}
