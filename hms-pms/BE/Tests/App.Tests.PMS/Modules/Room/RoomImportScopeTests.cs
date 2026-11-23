namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// (a) NHẬP EXCEL của Phòng (R-02-05-23/25/28/29; A-90 mục 5): hộp Nhập Excel CHUẨN — lượt Kiểm tra (chạy thử) KHÔNG ghi, báo trùng Mã CHỈ trong khách sạn của vai trò (kể cả phòng Ngừng sử dụng, khác hoa thường) và trùng giữa các dòng tệp,
/// tầng không thuộc khu vực của DÒNG, khu vực không phải Hotel, mã khu vực / tầng / loại phòng của khách sạn khác; lượt Nhập ghi đúng <c>HotelId</c>, Order trống ⇒ tự tăng theo tầng, vượt 9999 ⇒ dòng lỗi; mẫu tối đa 1000 dòng.
/// </summary>
public sealed class RoomImportScopeTests : IDisposable
{
    private readonly RoomServiceRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DryRun_BaoLoiTungDong_TrungMaTrongKhachSan_TangKhongThuocKhuVuc_KhongBaoMaKhachSanKhac_KhongGhi()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var zone2 = _rig.SeedZone(1, "KV2", "Khu 2");
        _rig.SeedFloor(1, zone2, "T2", "Tang 2");
        _rig.SeedZone(1, "BEP", "Bep", type: 1);
        _rig.SeedFloor(1, _rig.SeedZone(1, "KVX", "Khu ngung", active: false), "TX", "Tang X");
        _rig.SeedBasics(2, "B");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "A01");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "OLD", active: false);

        var request = _rig.Request(RoomServiceRig.Dept1);
        using var file = RoomServiceRig.ImportFile(request.Import,
            ["201", "KVA", "TA", "LPA", 5],            // hợp lệ
            ["a01", "KVA", "TA", "LPA", 1],            // trùng Mã A01 (khác hoa thường)
            ["old", "KVA", "TA", "LPA", 1],            // trùng Mã phòng Ngừng sử dụng
            ["202", "KVA", "TA", "LPA", null],         // Order trống ⇒ hợp lệ
            ["202", "KVA", "TA", "LPA", 3],            // trùng dòng phía trên trong tệp
            ["203", "KVA", "T2", "LPA", 1],            // tầng T2 thuộc KV2, không thuộc KVA
            ["204", "BEP", "TA", "LPA", 1],            // khu vực không phải Hotel
            ["205", "KVX", "TX", "LPA", 1],            // khu vực Ngừng sử dụng
            ["206", "KVB", "TB", "LPB", 1],            // mã của khách sạn 2 ⇒ không thấy ở khách sạn 1
            ["207", "KVA", "TA", "LPA", 10000]);       // Order ngoài 0..9999
        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}"));
        response.Data.Rows.Select(r => r.Ok).Should().Equal([true, false, false, true, false, false, false, false, false, false], detail);
        _rig.Count("SELECT COUNT(*) FROM \"Room\"").Should().Be(2, "lượt Kiểm tra không ghi dòng nào");
    }

    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_OrderTrongTuTangTheoTang_Vuot9999LaLoiDong_DongLoiKhongHoanLaiDongKhac()
    {
        var (zoneA, floorA, typeA) = _rig.SeedBasics(1, "A");
        var full = _rig.SeedFloor(1, zoneA, "T9", "Tang day");
        _rig.SeedRoom(1, zoneA, floorA, typeA, "A01", order: 7);
        _rig.SeedRoom(1, zoneA, full, typeA, "F01", order: 9999);
        _rig.SeedBasics(2, "B");

        var request = _rig.Request(RoomServiceRig.Dept2);
        using var file = RoomServiceRig.ImportFile(request.Import,
            ["301", "KVB", "TB", "LPB", null],          // khách sạn 2: tầng trống ⇒ Order 1
            ["302", "KVB", "TB", "LPB", null],          // ⇒ Order 2 (tự tăng theo tầng)
            ["303", "KVB", "TB", "LPB", 50]);
        var response = await request.Import.ImportAsync(file, dryRun: false);
        response.Status.Should().BeTrue(response.Message);
        response.Data!.Success.Should().Be(3, string.Join(" ; ", response.Data.Rows.Select(r => r.Message)) + request.Errors);
        _rig.Rows("SELECT Code, HotelId, \"Order\", HousekeepingStatus, Status, CreatedUser FROM \"Room\" WHERE Code IN ('301', '302', '303') ORDER BY Code")
            .Should().Equal([$"301|2|1|0|1|{RoomServiceRig.ActorId}", $"302|2|2|0|1|{RoomServiceRig.ActorId}", $"303|2|50|0|1|{RoomServiceRig.ActorId}"], "ghi HotelId của VAI TRÒ; Order trống ⇒ lớn nhất cùng tầng + 1");

        var request1 = _rig.Request(RoomServiceRig.Dept1);
        using var file1 = RoomServiceRig.ImportFile(request1.Import,
            ["A02", "KVA", "TA", "LPA", null],          // tầng TA có Order lớn nhất 7 ⇒ 8
            ["F02", "KVA", "T9", "LPA", null],          // tầng T9 đã có Order 9999 ⇒ tự tăng vượt 9999 ⇒ lỗi dòng
            ["A03", "KVA", "TA", "LPA", null]);         // dòng sau vẫn ghi (dòng lỗi không hoàn lại dòng khác)
        var response1 = await request1.Import.ImportAsync(file1, dryRun: false);
        response1.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, true);
        response1.Data.Rows[1].Message.Should().Contain("Thứ tự vượt 9999");
        _rig.Rows("SELECT Code, \"Order\" FROM \"Room\" WHERE Code IN ('A02', 'A03', 'F02') ORDER BY Code").Should().Equal("A02|8", "A03|9");
    }

    [Fact]
    public void MauNhap_ToiDa1000Dong_BaMaDichSangId_BonCotBatBuocMotCotTuyChon()
    {
        var spec = _rig.Request(RoomServiceRig.Dept1).Import.GetImportSpec();
        spec.MaxRows.Should().Be(1000, "R-02-05-29: tối đa 1000 dòng dữ liệu");
        spec.Columns.Select(c => (c.Property, c.Required, c.Resolver is not null)).Should().Equal(
            ("Code", true, true), ("ZoneId", true, true), ("FloorId", true, true), ("RoomTypeId", true, true), ("Order", false, false));
    }
}
