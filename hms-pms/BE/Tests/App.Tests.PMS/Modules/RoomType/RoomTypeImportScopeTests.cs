namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// (a) NHẬP EXCEL đi qua repository CÓ PHẠM VI (H1): tệp KHÔNG có cột khách sạn — dòng nhập ghi <c>HotelId</c> = khách sạn của VAI TRÒ (mỗi dòng đi qua <c>IRoomTypeService.Create</c> → <c>HotelScopedRepository.AddAsync</c>), và lượt «Kiểm tra» (dryRun) báo trùng Mã / Tên
/// CHỈ trong khách sạn của vai trò (cùng mã ở khách sạn KHÁC không phải trùng) cùng trùng giữa các dòng trong tệp (RD-76 / R85). Điều kiện của quyết định 2 (prep-prompt): nếu khung không qua được H1 thì phải tắt Nhập — ca này chứng minh khung ĐI QUA ĐƯỢC.
/// Thêm các luật riêng của loại phòng: Thứ tự BẮT BUỘC trong tệp (trống ⇒ lỗi dòng, không tự điền), Sức chứa trống = 2, Sức chứa / Thứ tự ngoài miền ⇒ lỗi dòng. Chạy trên <c>OperationalContext</c> THẬT + SQLite (không SQL Server, không pipeline MVC).
/// </summary>
public sealed class RoomTypeImportScopeTests : IDisposable
{
    private readonly RoomTypeServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Lượt «Kiểm tra» rồi lượt «Nhập» thật: dryRun báo trùng theo khách sạn của vai trò (kể cả Ngừng sử dụng, khác hoa thường, trùng dòng trong tệp) và KHÔNG ghi; lượt nhập ghi <c>HotelId</c> = khách sạn của vai trò, Sức chứa trống = 2, Trạng thái trống = Sử dụng,
    /// Thứ tự trống / ngoài miền và Sức chứa ngoài miền ⇒ dòng lỗi bị bỏ qua; khách sạn khác không đổi.
    /// </summary>
    [Fact]
    public async Task Nhap_QuaLopKhachSan_KiemTraBaoTrungTheoKhachSan_NhapGhiHotelIdCuaVaiTro_ThuTuBatBuoc()
    {
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept1, "STD", "Standard");   // chỉ khách sạn 1 có STD / «Standard»
        await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "DLX", "Deluxe");
        var stopped = await _rig.CreateRoomTypeAsync(RoomTypeServiceRig.Dept2, "OLD", "Old type");
        var deactivate = await _rig.Request(RoomTypeServiceRig.Dept2).Service.Edit(new() { Id = stopped, Code = "OLD", Name = "Old type", GuestNumber = 2, Order = 1, Status = false });
        deactivate.Status.Should().BeTrue("loại phòng chưa có phòng ⇒ ngừng sử dụng được");

        // ── Lượt «Kiểm tra» (dryRun) ──
        var check = _rig.Request(RoomTypeServiceRig.Dept2);   // vai trò của khách sạn 2
        using (var file = RoomTypeServiceRig.ImportFile(check.Import,
            ["STD", "Moi 1", 2, 1, 1],       // STD chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2
            ["DLX", "Moi 2", 2, 2, 1],       // trùng Mã DLX của khách sạn 2
            ["old", "Moi 3", 2, 3, 1],       // trùng Mã (khác hoa thường) của loại phòng ĐANG NGỪNG SỬ DỤNG
            ["N04", "deluxe", 2, 4, 1],      // trùng Tên «Deluxe» của khách sạn 2 (khác hoa thường)
            ["N05", "Moi 5", 2, 5, 1],       // hợp lệ
            ["n05", "Moi 6", 2, 6, 1],       // trùng dòng phía trên trong tệp
            ["N07", "Standard", 2, 7, 1]))   // «Standard» chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2
        {
            var dry = await check.Import.ImportAsync(file, dryRun: true);

            dry.Status.Should().BeTrue(dry.Message);
            var rows = dry.Data!.Rows;
            rows.Select(r => r.Ok).Should().Equal(true, false, false, false, true, false, true);
            rows[1].Message.Should().Contain("DLX").And.Contain("đã tồn tại");
            rows[2].Message.Should().Contain("đã tồn tại", "trùng cả loại phòng đang Ngừng sử dụng, không phân biệt hoa thường");
            rows[3].Message.Should().Contain("Tên").And.Contain("đã tồn tại");
            rows[5].Message.Should().Contain("trùng một dòng phía trên");
            _rig.Count("SELECT COUNT(*) FROM \"RoomType\"").Should().Be(3, "lượt Kiểm tra không ghi dòng nào");
        }

        // ── Lượt «Nhập» thật ──
        var request = _rig.Request(RoomTypeServiceRig.Dept2);
        using var real = RoomTypeServiceRig.ImportFile(request.Import,
            ["T10", "Loai 10", null, 5, null],    // Sức chứa trống ⇒ 2; Trạng thái trống ⇒ Sử dụng
            ["T11", "Loai 11", 4, 0, 0],          // Thứ tự 0 hợp lệ; Trạng thái 0 ⇒ Ngừng sử dụng
            ["T12", "Loai 12", 3, null, 1],       // Thứ tự TRỐNG ⇒ lỗi dòng (BẮT BUỘC, không tự điền)
            ["T13", "Loai 13", 25, 1, 1],         // Sức chứa 25 ngoài 1..20 ⇒ lỗi dòng
            ["T14", "Loai 14", 2, 10000, 1],      // Thứ tự 10000 ngoài 0..9999 ⇒ lỗi dòng
            ["T15", "Loai 15", 5, 7, 1]);         // hợp lệ

        var response = await request.Import.ImportAsync(real, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;   // in nguyên nhân từng dòng khi đỏ
        response.Data.Success.Should().Be(3, detail);
        response.Data.Failed.Should().Be(3, detail);
        response.Data.Rows.Select(r => r.Ok).Should().Equal(true, true, false, false, false, true);
        response.Data.Rows[2].Message.Should().Contain("Thứ tự", "Thứ tự BẮT BUỘC — ô trống báo lỗi dòng");
        _rig.Rows("SELECT Code, HotelId, GuestNumber, \"Order\", Status, CreatedUser FROM \"RoomType\" WHERE Code LIKE 'T1%' ORDER BY Code")
            .Should().Equal("T10|2|2|5|1|7", "T11|2|4|0|0|7", "T15|2|5|7|1|7");   // HotelId = 2 (vai trò), Sức chứa mặc định 2, Thứ tự đúng như tệp, Trạng thái, CreatedUser = người đăng nhập
        _rig.Count("SELECT COUNT(*) FROM \"RoomType\" WHERE HotelId = 1").Should().Be(1, "khách sạn 1 không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Sức chứa: (trống) → 4'").Should().Be(1, "nhật ký từng trường như thêm tay (A-67)");
    }
}
