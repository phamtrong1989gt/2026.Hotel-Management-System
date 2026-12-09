namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// NHẬP EXCEL đi qua repository CÓ PHẠM VI (H1): tệp KHÔNG có cột khách sạn — dòng nhập ghi <c>HotelId</c> = khách sạn của VAI TRÒ (mỗi dòng đi qua <c>IPartnerGroupService.Create</c> → <c>HotelScopedRepository.AddAsync</c>), và lượt «Kiểm tra» (dryRun) báo trùng Mã / Tên
/// CHỈ trong khách sạn của vai trò (cùng mã ở khách sạn KHÁC không phải trùng) cùng trùng giữa các dòng trong tệp (R85). Chạy trên <c>OperationalContext</c> THẬT + SQLite (không SQL Server, không pipeline MVC).
/// </summary>
public sealed class PartnerGroupImportScopeTests : IDisposable
{
    private readonly PartnerGroupServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Lượt «Kiểm tra»: mã / tên trùng nhóm CỦA KHÁCH SẠN vai trò (kể cả Ngừng sử dụng, khác hoa thường) và trùng dòng phía trên ⇒ lỗi từng dòng; mã / tên chỉ có ở khách sạn KHÁC ⇒ hợp lệ; không ghi gì.</summary>
    [Fact]
    public async Task DryRun_BaoTrungTrongKhachSanCuaVaiTro_KhongBaoTrungKhachSanKhac_VaKhongGhi()
    {
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");   // chỉ khách sạn 1 có OTA / «Khach OTA»
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "DAI_LY", "Dai ly");
        var stopped = await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept2, "NGUNG", "Nhom ngung");
        var deactivate = await _rig.Request(PartnerGroupServiceRig.Dept2).Service.Edit(new() { Id = stopped, ExpectedUpdatedDate = _rig.StampOf(stopped), Code = "NGUNG", Name = "Nhom ngung", IsOta = false, Status = false });
        deactivate.Status.Should().BeTrue("Ngừng sử dụng không bị chặn");

        var request = _rig.Request(PartnerGroupServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = PartnerGroupServiceRig.ImportFile(request.Import,
            ["OTA", "Ten moi 1", 1, 1],            // OTA chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2
            ["DAI_LY", "Ten moi 2", 0, 1],         // trùng Mã DAI_LY của khách sạn 2
            ["ngung", "Ten moi 3", 0, 1],          // trùng Mã (khác hoa thường) của nhóm ĐANG NGỪNG SỬ DỤNG
            ["MA4", "dai ly", 0, 1],               // trùng Tên «Dai ly» của khách sạn 2 (khác hoa thường)
            ["MA5", "Ten moi 5", 1, 1],            // hợp lệ
            ["ma5", "Ten moi 6", 0, 1],            // trùng dòng phía trên trong tệp
            ["MA7", "Khach OTA", 0, 1]);           // «Khach OTA» chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2

        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        var rows = response.Data!.Rows;
        rows.Select(r => r.Ok).Should().Equal(true, false, false, false, true, false, true);
        rows[1].Message.Should().Contain("DAI_LY").And.Contain("đã tồn tại");
        rows[2].Message.Should().Contain("đã tồn tại", "trùng cả nhóm đang Ngừng sử dụng, không phân biệt hoa thường");
        rows[3].Message.Should().Contain("Tên").And.Contain("đã tồn tại");
        rows[5].Message.Should().Contain("trùng một dòng phía trên");
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\"").Should().Be(3, "lượt Kiểm tra không ghi dòng nào");
    }

    /// <summary>Lượt «Nhập» thật: mỗi dòng hợp lệ ghi qua <c>Create</c> với <c>HotelId</c> = khách sạn của vai trò (tệp không có cột khách sạn), Nhóm OTA trống = không, Trạng thái trống = Sử dụng; dòng lỗi (thiếu Tên) bị bỏ qua; khách sạn khác không bị đụng; nhật ký từng trường như thêm tay.</summary>
    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_TepKhongCoCotKhachSan_DongLoiBiBoQua()
    {
        await _rig.CreateGroupAsync(PartnerGroupServiceRig.Dept1, "OTA", "Khach OTA");

        var request = _rig.Request(PartnerGroupServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = PartnerGroupServiceRig.ImportFile(request.Import,
            ["G10", "Nhom 10", 1, null],           // Trạng thái trống ⇒ Sử dụng
            ["G11", "Nhom 11", null, 0],           // Nhóm OTA trống ⇒ không; Trạng thái 0 ⇒ Ngừng sử dụng
            ["G12", "Nhom 12", 0, 1],
            ["G13", null, 0, 1]);                  // thiếu Tên ⇒ dòng lỗi, bị bỏ qua

        var response = await request.Import.ImportAsync(file, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;   // in nguyên nhân từng dòng khi đỏ
        response.Data.Success.Should().Be(3, detail);
        response.Data.Failed.Should().Be(1, detail);
        response.Data.Rows.Select(r => r.Ok).Should().Equal(true, true, true, false);
        _rig.Rows("SELECT Code, HotelId, IsOta, Status, CreatedUser FROM \"PartnerGroup\" WHERE Code IN ('G10','G11','G12','G13') ORDER BY Code")
            .Should().Equal("G10|2|1|1|7", "G11|2|0|0|7", "G12|2|0|1|7");   // HotelId = 2 (vai trò), IsOta, Status, CreatedUser = người đăng nhập
        _rig.Count("SELECT COUNT(*) FROM \"PartnerGroup\" WHERE HotelId = 1").Should().Be(1, "khách sạn 1 không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Nhóm OTA: (trống) → Có'").Should().Be(1, "nhật ký từng trường như thêm tay (A-67)");
    }
}
