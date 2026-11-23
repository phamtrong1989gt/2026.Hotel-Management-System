namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// (a) MIỀN DỮ LIỆU ở MÁY CHỦ (R-02-03-3/5/8; DDL <c>CK_Floor_Code</c> / <c>CK_Floor_Name</c> / <c>CK_Floor_Order</c>): Thứ tự thiếu / ngoài 0..9999 ⇒ ORDER_INVALID dưới ô Thứ tự (Thêm và Sửa), biên 0 và 9999 hợp lệ; Mã / Tên rỗng hoặc toàn khoảng trắng / vượt độ dài (50 / 200, tính SAU khi cắt khoảng trắng) ⇒ từ chối dưới đúng ô;
/// Trạng thái thiếu ở lệnh Sửa ⇒ từ chối (KHÔNG lặng lẽ bật lại tầng đang Ngừng sử dụng). Đường API đã bị chặn bởi DataAnnotations của lệnh — các ca này che đường gọi thẳng dịch vụ.
/// </summary>
public sealed class FloorFieldRangeTests : IDisposable
{
    private readonly FloorServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Thêm: Thứ tự -1 / 10000 / null ⇒ ORDER_INVALID (field Order, đúng câu), 0 và 9999 hợp lệ; Mã / Tên rỗng hoặc dài quá ⇒ lỗi đúng ô; Mã 50 ký tự và Tên 200 ký tự (sau cắt) hợp lệ; không ghi gì khi bị từ chối.</summary>
    [Fact]
    public async Task Them_ThuTuNgoaiMien0Den9999_VaMaTenRongHoacQuaDai_BiTuChoiDungO()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");

        foreach (var bad in new int?[] { -1, 10000, null })
        {
            var result = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "T01", Name = "Tang 1", Order = bad });
            result.Status.Should().BeFalse($"Thứ tự {bad?.ToString() ?? "null"} ngoài miền");
            result.Field.Should().Be("Order");
            result.Message.Should().Be("Thứ tự phải là số nguyên từ 0 đến 9999");
        }

        var emptyCode = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "   ", Name = "Tang 1", Order = 1 });
        (emptyCode.Status, emptyCode.Field, emptyCode.Message).Should().Be((false, "Code", "Mã không được để trống"));
        var emptyName = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "T01", Name = "", Order = 1 });
        (emptyName.Status, emptyName.Field, emptyName.Message).Should().Be((false, "Name", "Tên không được để trống"));
        var longCode = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = new string('A', 51), Name = "Tang 1", Order = 1 });
        (longCode.Status, longCode.Field, longCode.Message).Should().Be((false, "Code", "Mã tối đa 50 ký tự"));
        var longName = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "T01", Name = new string('B', 201), Order = 1 });
        (longName.Status, longName.Field, longName.Message).Should().Be((false, "Name", "Tên tối đa 200 ký tự"));
        _rig.Count("SELECT COUNT(*) FROM \"Floor\"").Should().Be(0, "mọi ca trên bị từ chối, không ghi");

        (await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "T00", Name = "Tang 0", Order = 0 })).Status.Should().BeTrue("biên dưới 0");
        (await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = "T99", Name = "Tang 9999", Order = 9999 })).Status.Should().BeTrue("biên trên 9999");
        var edge = await _rig.Request(FloorServiceRig.Dept1).Service.Create(new() { ZoneId = zone, Code = " " + new string('A', 50) + " ", Name = " " + new string('B', 200) + " ", Order = 5 });
        edge.Status.Should().BeTrue(edge.Message + " — độ dài tính SAU khi cắt khoảng trắng");
        _rig.Rows("SELECT Code, \"Order\" FROM \"Floor\" WHERE \"Order\" IN (0, 9999) ORDER BY \"Order\"").Should().Equal("T00|0", "T99|9999");
    }

    /// <summary>Sửa: Thứ tự ngoài miền / thiếu ⇒ từ chối đúng ô Order, Trạng thái thiếu ⇒ từ chối đúng ô Status và KHÔNG đổi gì (tầng đang Ngừng sử dụng vẫn Ngừng); Id không còn ⇒ «Dữ liệu không tồn tại»; Mã rỗng ⇒ lỗi đúng ô.</summary>
    [Fact]
    public async Task Sua_ThuTuNgoaiMien_TrangThaiThieu_IdKhongCon_BiTuChoi_KhongLangLeBatLai()
    {
        var zone = _rig.SeedZone(1, "KV-A", "Khu A");
        var floor = await _rig.CreateFloorAsync(FloorServiceRig.Dept1, zone, "T01", "Tang 1", order: 4);
        (await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01", "Tang 1", 4, status: false))).Status.Should().BeTrue();   // ngừng sử dụng (chưa có phòng)

        var outOfRange = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, "T01", "Tang 1", 10000, status: false));
        (outOfRange.Status, outOfRange.Field, outOfRange.Message).Should().Be((false, "Order", "Thứ tự phải là số nguyên từ 0 đến 9999"));
        var noOrder = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(new() { Id = floor, Code = "T01", Name = "Tang 1", Order = null, Status = false });
        (noOrder.Status, noOrder.Field).Should().Be((false, "Order"));
        var noStatus = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(new() { Id = floor, Code = "T01", Name = "Tang 1", Order = 4, Status = null });
        (noStatus.Status, noStatus.Field, noStatus.Message).Should().Be((false, "Status", "Trạng thái không được để trống"));
        var noCode = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(floor, " ", "Tang 1", 4, status: false));
        (noCode.Status, noCode.Field).Should().Be((false, "Code"));
        _rig.Rows($"SELECT Code, \"Order\", Status FROM \"Floor\" WHERE Id = {floor}").Should().Equal(["T01|4|0"], "bị từ chối ⇒ không đổi, tầng vẫn Ngừng sử dụng");

        var gone = await _rig.Request(FloorServiceRig.Dept1).Service.Edit(FloorServiceRig.Edit(9999, "T01", "Tang 1", 4, status: true));
        (gone.Status, gone.Message).Should().Be((false, "Dữ liệu không tồn tại"));
        var goneDelete = await _rig.Request(FloorServiceRig.Dept1).Service.Delete(9999);
        (goneDelete.Status, goneDelete.Message).Should().Be((false, "Dữ liệu không tồn tại"));
        var goneGet = await _rig.Request(FloorServiceRig.Dept1).Service.GetById(9999);
        (goneGet.Status, goneGet.Message).Should().Be((false, "Dữ liệu không tồn tại"));
    }
}
