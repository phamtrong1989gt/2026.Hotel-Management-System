using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Modules.Platform.Application.Excel;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Nhập Excel (prep-prompt mục 3) đi qua H1: tệp KHÔNG có cột khách sạn; lượt «Kiểm tra» báo miền Mức theo Loại + trùng cặp TRONG khách sạn của vai trò (không báo trùng khách sạn khác) + trùng giữa các dòng trong tệp, KHÔNG ghi;
/// lượt «Nhập» ghi từng dòng hợp lệ qua <c>Create</c> với <c>HotelId</c> của vai trò (R-02-13-1/6/9).</summary>
public sealed class TaxAndServiceChargeImportScopeTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static readonly string[] Expected =
    [
        "OK",        // 1  Thuế 10 — không có ở khách sạn 2? (khách sạn 2 có Thuế 8 + Phí 3) ⇒ hợp lệ
        "DUP-DB",    // 2  Thuế 8 trùng mức của khách sạn 2
        "DUP-DB",    // 3  Phí dịch vụ 3 (đang Ngừng sử dụng) trùng mức của khách sạn 2 — kể cả Ngừng
        "TAX",       // 4  Thuế 7 ngoài 0 / 5 / 8 / 10
        "RANGE",     // 5  Phí dịch vụ 100,5 ngoài 0–100
        "RANGE",     // 6  Phí dịch vụ 7,555 — dạng «một dấu + 3 chữ số» (mơ hồ, quá 2 chữ số thập phân)
        "OK",        // 7  Phí dịch vụ 7,5 — chỉ khách sạn 1 có
        "DUP-FILE",  // 8  Phí dịch vụ 7,50 trùng dòng 7 phía trên trong tệp
        "TYPE",      // 9  Loại sai
        "NUMBER",    // 10 Mức không phải số
    ];

    private async Task SeedHotelsAsync()
    {
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 7.5m);   // chỉ khách sạn 1 có Phí 7,5
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.Tax, 10m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept2, ETaxServiceChargeType.Tax, 8m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept2, ETaxServiceChargeType.ServiceCharge, 3m, status: false);
    }

    private static object?[][] MixedRows() =>
    [
        ["Tax", 10],                 // 1
        ["Thuế", 8],                 // 2 nhãn tiếng Việt
        ["ServiceCharge", 3],        // 3
        ["Tax", 7],                  // 4
        ["ServiceCharge", "100,5"],  // 5 dấu phẩy thập phân
        ["Phí dịch vụ", 7.555],      // 6
        ["Phí dịch vụ", 7.5],        // 7
        [1, "7.50"],                 // 8 Loại là SỐ 1, mức dạng chữ
        ["Khác", 5],                 // 9
        ["Tax", "abc"],              // 10
    ];

    [Fact]
    public async Task DryRun_BaoLoiTungDong_TrungTheoKhachSanCuaVaiTro_KhongBaoTrungKhachSanKhac_KhongGhi()
    {
        await SeedHotelsAsync();
        var before = _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"");

        var request = _rig.Request(TaxAndServiceChargeRig.Dept2);   // vai trò của khách sạn 2
        using var file = TaxAndServiceChargeRig.ImportFile(request.Import, MixedRows());
        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        var rows = response.Data!.Rows;
        rows.Select(r => r.Ok).Should().Equal(Expected.Select(x => x == "OK").ToArray(), string.Join(" ; ", rows.Select(r => $"{r.Row}:{r.Message}")));
        rows[1].Message.Should().Contain("Mức này đã tồn tại");
        rows[2].Message.Should().Contain("Mức này đã tồn tại", "trùng cả mức đang Ngừng sử dụng");
        rows[3].Message.Should().Contain("Thuế suất chỉ nhận 0, 5, 8 hoặc 10");
        rows[4].Message.Should().Contain("Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân");
        rows[5].Message.Should().Contain("3 chữ số thập phân", "7,555 có DẠNG một dấu + đúng 3 chữ số (mơ hồ với dấu nghìn, lại quá 2 chữ số thập phân) ⇒ bị từ chối bằng câu riêng");
        rows[7].Message.Should().Contain("Mức này đã tồn tại", "dòng trùng dòng phía trên trong tệp: CÙNG câu với lượt «Nhập» (dòng trên đã được ghi)");
        rows[8].Message.Should().Contain("Loại");
        rows[9].Message.Should().Contain("phải là số");
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(before, "lượt Kiểm tra không ghi dòng nào");
    }

    [Fact]
    public async Task DryRun_DaoThuTuCot_VanBaoTrungDung_KhongLech()
    {
        await SeedHotelsAsync();

        var request = _rig.Request(TaxAndServiceChargeRig.Dept2);
        using var file = TaxAndServiceChargeRig.ImportFile(request.Import, swapColumns: true,
            ["Tax", 10],           // hợp lệ
            ["Tax", 8],            // trùng khách sạn 2
            ["Tax", null],         // thiếu Mức ⇒ lỗi dòng, KHÔNG làm lệch cặp của dòng sau
            ["ServiceCharge", 3],  // trùng khách sạn 2 (Ngừng)
            ["ServiceCharge", 4]); // hợp lệ

        var response = await request.Import.ImportAsync(file, dryRun: true);

        response.Status.Should().BeTrue(response.Message);
        var rows = response.Data!.Rows;
        rows.Select(r => r.Ok).Should().Equal([true, false, false, false, true], string.Join(" ; ", rows.Select(r => $"{r.Row}:{r.Message}")));
        rows[2].Message.Should().Contain("bắt buộc");
        rows[3].Message.Should().Contain("Mức này đã tồn tại");
    }

    [Fact]
    public async Task Nhap_GhiHotelIdCuaVaiTro_TepKhongCoCotKhachSan_StatusSuDung_DongLoiBiBoQua_NhatKyTungTruong()
    {
        await SeedHotelsAsync();

        var request = _rig.Request(TaxAndServiceChargeRig.Dept2);   // vai trò của khách sạn 2
        using var file = TaxAndServiceChargeRig.ImportFile(request.Import,
            ["Tax", 10],                 // khách sạn 2 chưa có Thuế 10 ⇒ ghi
            ["Thuế", 8],                 // trùng ⇒ lỗi dòng (qua Create)
            ["Tax", 7],                  // ngoài miền ⇒ lỗi dòng
            ["ServiceCharge", "12,5"],   // ghi, dấu phẩy thập phân
            [0, 0]);                     // Loại là SỐ 0 (Thuế), Mức 0 ⇒ ghi

        var response = await request.Import.ImportAsync(file, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;
        response.Data.Success.Should().Be(3, detail);
        response.Data.Failed.Should().Be(2, detail);
        response.Data.Rows.Select(r => r.Ok).Should().Equal(true, false, false, true, true);
        _rig.Rows("SELECT HotelId, Type, CAST(Percentage AS REAL), Status, CreatedUser FROM \"TaxAndServiceCharge\" WHERE HotelId = 2 ORDER BY Type, CAST(Percentage AS REAL)")
            .Should().Equal("2|0|0|1|7", "2|0|8|1|7", "2|0|10|1|7", "2|1|3|0|7", "2|1|12.5|1|7");   // HotelId = 2 (vai trò) cho cả dòng nhập lẫn dòng có sẵn; dòng nhập Status = Sử dụng, CreatedUser = người đăng nhập; (8 và 3 là hai mức có sẵn — Phí 3 đang Ngừng)
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1").Should().Be(2, "khách sạn 1 không bị đụng");
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action = 'Loại: (trống) → Phí dịch vụ'").Should().BeGreaterOrEqualTo(2, "nhật ký từng trường như thêm tay (A-67)");
    }

    [Fact]
    public async Task Nhap_HaiDongMoiGiongHetNhauTrongCungTep_DongMotGhi_DongHaiBaoDaTonTai()
    {
        var request = _rig.Request(TaxAndServiceChargeRig.Dept1);   // khách sạn 1 chưa có mức nào
        using var file = TaxAndServiceChargeRig.ImportFile(request.Import,
            ["ServiceCharge", 6],   // dòng MỚI ⇒ ghi
            ["Phí dịch vụ", "6,0"], // GIỐNG HỆT dòng trên (nhãn khác, cùng cặp) ⇒ lỗi dòng qua Create
            ["Tax", 5]);            // dòng khác ⇒ ghi

        var response = await request.Import.ImportAsync(file, dryRun: false);

        response.Status.Should().BeTrue(response.Message);
        var detail = string.Join(" ; ", response.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}")) + " // " + request.Errors;
        response.Data.Rows.Select(r => r.Ok).Should().Equal([true, false, true], detail);
        response.Data.Rows[1].Message.Should().Contain("Mức này đã tồn tại", detail);
        response.Data.Success.Should().Be(2, detail);
        response.Data.Failed.Should().Be(1, detail);
        _rig.Rows("SELECT Type, CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1 ORDER BY Type").Should().Equal("0|5", "1|6");   // đúng MỘT dòng cho cặp trùng
    }

    [Fact]
    public void Mau_HaiCotLoaiVaMuc_CaHaiBatBuoc_KhongCotTrangThai_KhongCotKhachSan()
    {
        var import = new TaxAndServiceChargeImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), null!, null!, NullLogger<TaxAndServiceChargeImportService>.Instance);

        var spec = import.GetImportSpec();

        spec.Columns.Select(c => (c.Header, c.Property, c.Required)).Should().Equal(("Loại", "Type", true), ("Mức (%)", "Percentage", true));
    }
}
