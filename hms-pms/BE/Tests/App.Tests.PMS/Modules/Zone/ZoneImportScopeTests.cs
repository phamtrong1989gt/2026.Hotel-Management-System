using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// (a) NHẬP EXCEL đi qua repository CÓ PHẠM VI (H1): tệp KHÔNG có cột khách sạn — dòng nhập ghi <c>HotelId</c> = khách sạn của VAI TRÒ (mỗi dòng đi qua <c>IZoneService.Create</c> → <c>HotelScopedRepository.AddAsync</c>), và lượt «Kiểm tra» (dryRun) báo trùng Mã / Tên
/// CHỈ trong khách sạn của vai trò (cùng mã ở khách sạn KHÁC không phải trùng) cùng trùng giữa các dòng trong tệp (RD-76 / R85). Điều kiện của quyết định 2 (prep-prompt): nếu khung không qua được H1 thì phải tắt Nhập — các ca này chứng minh khung ĐI QUA ĐƯỢC.
/// Chạy trên <c>OperationalContext</c> THẬT + SQLite (không SQL Server, không pipeline MVC).
/// </summary>
public sealed class ZoneImportScopeTests : IDisposable
{
    private readonly ZoneServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Lượt «Kiểm tra»: mã / tên trùng khu vực CỦA KHÁCH SẠN vai trò (kể cả Ngừng sử dụng, khác hoa thường) và trùng dòng phía trên ⇒ lỗi từng dòng; mã / tên chỉ có ở khách sạn KHÁC ⇒ hợp lệ; không ghi gì.</summary>
    [Fact]
    public async Task DryRun_BaoTrungTrongKhachSanCuaVaiTro_KhongBaoTrungKhachSanKhac_VaKhongGhi()
    {
        await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");   // chỉ khách sạn 1 có KV01 / «Khu A»
        await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV02", "Khu B");
        var stopped = await _rig.CreateZoneAsync(ZoneServiceRig.Dept2, "KV03", "Khu Ngung");
        var deactivate = await _rig.Request(ZoneServiceRig.Dept2).Service.Edit(new() { Id = stopped, Code = "KV03", Name = "Khu Ngung", Type = EZoneType.Hotel, Status = false });
        deactivate.Status.Should().BeTrue("khu vực chưa có tầng / phòng ⇒ ngừng sử dụng được");

        var request = _rig.Request(ZoneServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = ZoneServiceRig.ImportFile(request.Import,
            ["KV01", "Khu moi 1", "Hotel", 1],     // KV01 chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2
            ["KV02", "Khu moi 2", "Hotel", 1],     // trùng Mã KV02 của khách sạn 2
            ["kv03", "Khu moi 3", "Hotel", 1],     // trùng Mã (khác hoa thường) của khu vực ĐANG NGỪNG SỬ DỤNG
            ["KV04", "khu b", "Hotel", 1],         // trùng Tên «Khu B» của khách sạn 2 (khác hoa thường)
            ["KV05", "Khu moi 5", "Hotel", 1],     // hợp lệ
            ["kv05", "Khu moi 6", "Hotel", 1],     // trùng dòng phía trên trong tệp
            ["KV07", "Khu A", "Hotel", 1]);        // «Khu A» chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2

        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        var rows = response.Data!.Rows;
        rows.Select(r => r.Ok).Should().Equal(true, false, false, false, true, false, true);
        rows[1].Message.Should().Contain("KV02").And.Contain("đã tồn tại");
        rows[2].Message.Should().Contain("đã tồn tại", "trùng cả khu vực đang Ngừng sử dụng, không phân biệt hoa thường");
        rows[3].Message.Should().Contain("Tên").And.Contain("đã tồn tại");
        rows[5].Message.Should().Contain("trùng một dòng phía trên");
        _rig.Count("SELECT COUNT(*) FROM \"Zone\"").Should().Be(3, "lượt Kiểm tra không ghi dòng nào");
    }

    /// <summary>Lượt «Nhập» thật: mỗi dòng hợp lệ ghi qua <c>Create</c> với <c>HotelId</c> = khách sạn của vai trò (tệp không có cột khách sạn), Loại trống = Khác, Trạng thái trống = Sử dụng, Loại nhận nhãn tiếng Việt và SỐ; dòng lỗi bị bỏ qua; khách sạn khác không đổi.</summary>
    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_TepKhongCoCotKhachSan_DongLoiBiBoQua()
    {
        await _rig.CreateZoneAsync(ZoneServiceRig.Dept1, "KV01", "Khu A");

        var request = _rig.Request(ZoneServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = ZoneServiceRig.ImportFile(request.Import,
            ["KV10", "Khu 10", "Kitchen", null],           // Trạng thái trống ⇒ Sử dụng
            ["KV11", "Khu 11", null, 0],                   // Loại trống ⇒ Khác; Trạng thái 0 ⇒ Ngừng sử dụng
            ["KV12", "Khu 12", "Khu phòng nghỉ", 1],       // nhãn tiếng Việt của enum
            ["KV13", "Khu 13", "Phòng bất kỳ", 1],         // Loại sai ⇒ dòng lỗi, bị bỏ qua
            ["KV14", "Khu 14", 2, 1]);                     // Loại là SỐ 2 (enum nền byte — khung mặc định không quy đổi được, ZoneImportService tự quy đổi)

        var response = await request.Import.ImportAsync(file, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;   // in nguyên nhân từng dòng khi đỏ
        response.Data.Success.Should().Be(4, detail);
        response.Data.Failed.Should().Be(1, detail);
        response.Data.Rows.Select(r => r.Ok).Should().Equal(true, true, true, false, true);
        _rig.Rows("SELECT Code, HotelId, Type, Status, CreatedUser FROM \"Zone\" WHERE Code IN ('KV10','KV11','KV12','KV13','KV14') ORDER BY Code")
            .Should().Equal("KV10|2|1|1|7", "KV11|2|3|0|7", "KV12|2|0|1|7", "KV14|2|2|1|7");   // HotelId = 2 (vai trò), Type 1 / 3 / 0 / 2, Status, CreatedUser = người đăng nhập
        _rig.Count("SELECT COUNT(*) FROM \"Zone\" WHERE HotelId = 1").Should().Be(1, "khách sạn 1 không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Loại: (trống) → Bếp'").Should().Be(1, "nhật ký từng trường như thêm tay (A-67)");
    }
}
