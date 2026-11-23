using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
using OfficeOpenXml;
using PTCore.Modules.Platform.Application.Excel;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>
/// «Kiểm tra» (dryRun = true) và «Nhập» (dryRun = false) PHẢI cho CÙNG kết quả trên CÙNG tệp (lessons #3): chạy MỘT tệp .xlsx hai lượt rồi so TỪNG DÒNG (kết quả · giá trị đọc được · câu báo lỗi). Phủ các kiểu ô của cột Mức mà hai lượt từng đọc khác nhau:
/// ô SỐ thường, ô SỐ định dạng Phần trăm (giá trị 0,05 hiện «5%»), ô CHỮ «5%», ô CHỮ «5,000», ô CHỮ «7,5». Hai lượt dùng chung MỘT bộ đọc ô (resolver trong <c>GetImportSpec</c>); lượt «Kiểm tra» chỉ thêm bước kiểm cặp.
/// </summary>
public sealed class TaxAndServiceChargeImportConsistencyTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Tệp .xlsx năm dòng với đủ kiểu ô của cột Mức; ô định dạng Phần trăm đặt SAU khi ghi giá trị số.</summary>
    private byte[] MixedCellKindsFile()
    {
        var import = _rig.Request(TaxAndServiceChargeRig.Dept1).Import;
        using var stream = TaxAndServiceChargeRig.ImportFile(import,
            ["Tax", 10],               // 6: ô SỐ thường
            ["ServiceCharge", 0.05],   // 7: ô SỐ định dạng Phần trăm (hiện «5%»)
            ["ServiceCharge", "5%"],   // 8: ô CHỮ «5%»
            ["ServiceCharge", "5,000"],// 9: ô CHỮ «5,000»
            ["ServiceCharge", "7,5"]); // 10: ô CHỮ «7,5»
        using var package = new ExcelPackage(stream);
        var sheet = package.Workbook.Worksheets[0];
        var firstData = import.GetImportSpec().Notes.Count + 1 + 3;
        sheet.Cells[firstData + 1, 2].Style.Numberformat.Format = "0%";
        sheet.Cells[firstData + 2, 2].Style.Numberformat.Format = "@";   // ô văn bản
        sheet.Cells[firstData + 3, 2].Style.Numberformat.Format = "@";
        sheet.Cells[firstData + 4, 2].Style.Numberformat.Format = "@";
        return package.GetAsByteArray();
    }

    [Fact]
    public async Task CungMotTep_KiemTraRoiNhap_CungKetQuaTungDong_CacKieuOMuc()
    {
        var bytes = MixedCellKindsFile();

        var dry = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: true);
        _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(0, "lượt Kiểm tra không ghi");
        var real = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: false);

        dry.Status.Should().BeTrue(dry.Message);
        real.Status.Should().BeTrue(real.Message);
        var detail = string.Join(" ; ", dry.Data!.Rows.Select(r => $"K{r.Row}:{r.Ok}:{r.Message}")) + " // " + string.Join(" ; ", real.Data!.Rows.Select(r => $"N{r.Row}:{r.Ok}:{r.Message}"));
        dry.Data.Rows.Count.Should().Be(5, detail);
        real.Data.Rows.Count.Should().Be(5, detail);
        for (var i = 0; i < 5; i++)
        {
            var (k, n) = (dry.Data.Rows[i], real.Data.Rows[i]);
            n.Row.Should().Be(k.Row, detail);
            n.Ok.Should().Be(k.Ok, $"dòng {k.Row}: «Kiểm tra» và «Nhập» phải cùng kết quả — {detail}");
            n.Values.Should().Equal(k.Values, $"dòng {k.Row}: cùng giá trị ô đọc được");
            if (!k.Ok) n.Message.Should().Be(k.Message, $"dòng {k.Row}: cùng câu báo lỗi");
        }

        var rows = dry.Data.Rows;
        rows.Select(r => r.Ok).Should().Equal([true, false, false, false, true], detail);
        rows[1].Message.Should().Contain("không kèm ký hiệu %", "ô SỐ định dạng Phần trăm bị từ chối ở CẢ HAI lượt (không ghi lặng lẽ 0,05%)");
        rows[2].Message.Should().Contain("không kèm ký hiệu %", "ô CHỮ «5%» bị từ chối ở CẢ HAI lượt");
        rows[3].Message.Should().Contain("3 chữ số thập phân gây nhầm với dấu nghìn", "ô CHỮ «5,000» mơ hồ (5 hay 5000) ⇒ bị từ chối ở CẢ HAI lượt, không đoán");
        _rig.Rows("SELECT Type, CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1 ORDER BY Type, CAST(Percentage AS REAL)")
            .Should().Equal("0|10", "1|7.5");   // «7,5» đọc là 7,5; KHÔNG có dòng 0,05 / 5 / 5000
    }

    [Fact]
    public async Task CungMotTep_KiemTraRoiNhap_CungKetQuaTungDong_LoiMienTrungVaDongTrungTrongTep()
    {
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.Tax, 8m);
        await _rig.CreateLevelAsync(TaxAndServiceChargeRig.Dept1, ETaxServiceChargeType.ServiceCharge, 3m, status: false);
        var import = _rig.Request(TaxAndServiceChargeRig.Dept1).Import;
        using var file = TaxAndServiceChargeRig.ImportFile(import,
            ["Tax", 10],                 // ghi
            ["Thuế", 8],                 // trùng CSDL
            ["ServiceCharge", 3],        // trùng CSDL (mức đang Ngừng)
            ["Tax", 7],                  // ngoài miền thuế
            ["ServiceCharge", "100,5"],  // ngoài khoảng
            ["Phí dịch vụ", 7.555],      // quá 2 chữ số thập phân
            ["Phí dịch vụ", 7.5],        // ghi
            [1, "7.50"],                 // trùng dòng 7 phía trên trong tệp
            ["Khác", 5],                 // Loại sai
            ["Tax", "abc"],              // Mức không phải số
            [null, 5]);                  // thiếu Loại
        var bytes = ((MemoryStream)file).ToArray();

        var dry = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: true);
        var real = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: false);

        var detail = string.Join(" ; ", dry.Data!.Rows.Select(r => $"K{r.Row}:{r.Ok}:{r.Message}")) + " // " + string.Join(" ; ", real.Data!.Rows.Select(r => $"N{r.Row}:{r.Ok}:{r.Message}"));
        dry.Data.Rows.Count.Should().Be(11, detail);
        real.Data.Rows.Count.Should().Be(11, detail);
        for (var i = 0; i < 11; i++)
        {
            var (k, n) = (dry.Data.Rows[i], real.Data.Rows[i]);
            n.Ok.Should().Be(k.Ok, $"dòng {k.Row}: cùng kết quả — {detail}");
            n.Values.Should().Equal(k.Values, $"dòng {k.Row}: cùng giá trị ô đọc được");
            if (!k.Ok) n.Message.Should().Be(k.Message, $"dòng {k.Row}: cùng câu báo lỗi — {detail}");
        }
        dry.Data.Rows.Select(r => r.Ok).Should().Equal([true, false, false, false, false, false, true, false, false, false, false], detail);
    }

    [Theory]
    [InlineData("5")]
    [InlineData("5,5")]
    [InlineData("5.5")]
    [InlineData("5,000")]
    [InlineData("5.000")]
    [InlineData("1.234,5")]
    [InlineData("1,234.5")]
    [InlineData("24,500")]
    [InlineData("24500,5")]
    [InlineData("1.000.000")]
    [InlineData("1,000,000")]
    [InlineData(" 7 , 5 ")]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-3,5")]
    public void ChuanHoaSo_GiongHetBoChuanHoaCuaLoi_ExcelImportService(string raw)
        => TaxAndServiceChargeImportService.NormalizeNumber(raw).Should().Be(ExcelImportService.NormalizeNumber(raw), "bản sao trong module PHẢI cho cùng kết quả với bản của lõi (module không tham chiếu Platform)");
}
