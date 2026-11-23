namespace App.Tests.PMS.Modules.Service;

/// <summary>Nhập Excel dịch vụ đi qua H1 (khoá 5 của prep-prompt): kiểm trùng Mã / Tên TRONG khách sạn của vai trò, ghi mang HotelId của vai trò (tệp không có cột khách sạn), tra Mã loại / Mã đơn vị, dòng lỗi bị bỏ qua.</summary>
public sealed class ServiceImportScopeTests : IDisposable
{
    private readonly ServiceServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DryRun_BaoTrungTrongKhachSanCuaVaiTro_KhongBaoTrungKhachSanKhac_VaKhongGhi()
    {
        var unit = _rig.SeedUnit("DEM", "Dem");
        var type1 = _rig.SeedType(1, "PHONG", 0);
        var type2 = _rig.SeedType(2, "PHONG", 0);
        await _rig.CreateRevenueAsync(ServiceServiceRig.Dept1, type1, unit, "TP01", "Tien phong A");   // chỉ khách sạn 1
        await _rig.CreateRevenueAsync(ServiceServiceRig.Dept2, type2, unit, "TP02", "Tien phong B");

        var request = _rig.Request(ServiceServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = ServiceServiceRig.ImportFile(request.Import,
            ["TP01", "Dich vu moi 1", "PHONG", "DEM", 100000, 10, 5, 1, null, 1],     // TP01 chỉ ở khách sạn 1 ⇒ HỢP LỆ ở khách sạn 2
            ["tp02", "Dich vu moi 2", "PHONG", "DEM", 100000, 10, 5, 1, null, 1],     // trùng Mã TP02 của khách sạn 2 (khác hoa thường)
            ["TP03", "tien phong b", "PHONG", "DEM", 100000, 10, 5, 1, null, 1],      // trùng Tên của khách sạn 2
            ["TP04", "Dich vu moi 4", "PHONG", "DEM", 100000, 10, 5, 1, null, 1],     // hợp lệ
            ["TP04", "Dich vu moi 5", "PHONG", "DEM", 100000, 10, 5, 1, null, 1]);    // trùng dòng phía trên trong tệp
        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Rows.Select(r => r.Ok).Should().Equal(true, false, false, true, false);
        _rig.Count("SELECT COUNT(*) FROM \"Service\"").Should().Be(2, "lượt Kiểm tra không ghi dòng nào");
    }

    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_TraMaLoaiVaMaDonVi_DongLoiBiBoQua_NhatKyNhuThemTay()
    {
        _rig.SeedUnit("DEM", "Dem");
        _rig.SeedType(1, "PHONG", 0);
        var payment = _rig.SeedType(2, "TIEN", 1, paymentKind: 0);
        var type2 = _rig.SeedType(2, "PHONG", 0);

        var request = _rig.Request(ServiceServiceRig.Dept2);   // vai trò của khách sạn 2
        using var file = ServiceServiceRig.ImportFile(request.Import,
            ["TP10", "Tien phong 10", "PHONG", "DEM", 500000, 10.5, 5.4, 1, null, null],   // Trạng thái trống ⇒ Sử dụng; thuế / phí thập phân
            ["TM", "Tien mat", "TIEN", null, null, null, null, null, 1, 1],                // Payment: IsCash = 1
            ["TP11", "Tien phong 11", "KHONG_CO", "DEM", 100, 10, 5, 1, null, 1],          // Mã loại không có ở khách sạn 2 ⇒ lỗi dòng
            ["TP12", "Tien phong 12", "PHONG", "XXX", 100, 10, 5, 1, null, 1],             // Mã đơn vị không có ⇒ lỗi dòng
            ["TP13", "Tien phong 13", "PHONG", "DEM", 100, 120, 5, 1, null, 1]);           // Thuế suất 120 ⇒ lỗi dòng
        var response = await request.Import.ImportAsync(file, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;
        response.Data.Success.Should().Be(2, detail);
        response.Data.Rows.Select(r => r.Ok).Should().Equal([true, true, false, false, false], detail);
        _rig.Rows("SELECT Code, HotelId, ServiceTypeId, TaxRate, ServiceCharge, IsCash, Status, CreatedUser FROM \"Service\" ORDER BY Code")
            .Should().Equal($"TM|2|{payment}|0|0|1|1|7", $"TP10|2|{type2}|10.5|5.4|0|1|7");   // HotelId = 2 (vai trò), không phải khách sạn có mã loại PHONG đầu tiên
        _rig.Count("SELECT COUNT(*) FROM \"Service\" WHERE HotelId = 1").Should().Be(0, "khách sạn 1 không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Thuế suất: (trống) → 10.5'").Should().Be(1, "nhật ký từng trường vì đi qua Create đơn (A-67)");
    }
}
