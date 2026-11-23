using System.Globalization;
using OfficeOpenXml;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>
/// Ô SỐ của cột Mức: bộ nhập đọc CHỮ HIỂN THỊ của ô (resolver — mất bảo vệ «dùng giá trị SỐ» của lõi), nên ô SỐ nhỏ hơn 1 định dạng ĐÚNG 3 chữ số thập phân (<c>0.000</c>) trên máy chủ dấu-phẩy-thập-phân (vi-VN) hiện «0,100» —
/// bộ chuẩn hoá coi «,» là phân cách nghìn ⇒ 100 ⇒ Phí dịch vụ 100% HỢP LỆ và bị ghi lặng lẽ. Mức không bao giờ cần phân cách nghìn hay quá 2 chữ số thập phân ⇒ chữ dạng «một dấu + đúng 3 chữ số» bị TỪ CHỐI ở CẢ HAI lượt (cùng một resolver).
/// Mỗi ca đặt CultureInfo.CurrentCulture rồi KHÔI PHỤC trong finally (không rò sang test khác).
/// </summary>
public sealed class TaxAndServiceChargeImportNumberCellTests : IDisposable
{
    private readonly TaxAndServiceChargeRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Dựng tệp .xlsx: mỗi dòng (Loại, giá trị SỐ, định dạng ô); định dạng đặt SAU khi ghi giá trị (dòng dữ liệu đầu = tiêu đề + dòng chú thích + dòng ví dụ + 1).</summary>
    private byte[] File(params (string Type, double Value, string Format)[] rows)
    {
        var import = _rig.Request(TaxAndServiceChargeRig.Dept1).Import;
        using var stream = TaxAndServiceChargeRig.ImportFile(import, [.. rows.Select(r => new object?[] { r.Type, r.Value })]);
        using var package = new ExcelPackage(stream);
        var sheet = package.Workbook.Worksheets[0];
        var first = import.GetImportSpec().Notes.Count + 1 + 3;
        for (var i = 0; i < rows.Length; i++) sheet.Cells[first + i, 2].Style.Numberformat.Format = rows[i].Format;
        return package.GetAsByteArray();
    }

    private static string TextOf(byte[] bytes, int row)
    {
        using var package = new ExcelPackage(new MemoryStream(bytes));
        return package.Workbook.Worksheets[0].Cells[row, 2].Text;
    }

    /// <summary>Chạy <paramref name="body"/> dưới văn hoá <paramref name="culture"/> rồi khôi phục văn hoá cũ (kể cả khi lỗi).</summary>
    private static async Task UnderCultureAsync(string culture, Func<Task> body)
    {
        var (before, beforeUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);
            await body();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
            CultureInfo.CurrentUICulture = beforeUi;
        }
    }

    [Theory]
    [InlineData("vi-VN", "0,100", "0,050", "0,010")]
    [InlineData("en-US", "0.100", "0.050", "0.010")]
    public async Task OSoNhoHonMotDinhDang3ChuSoThapPhan_TuChoiCaKiemTraLanNhap_KhongGhiDongNao(string culture, string text1, string text2, string text3)
    {
        await UnderCultureAsync(culture, async () =>
        {
            var bytes = File(("ServiceCharge", 0.1, "0.000"), ("ServiceCharge", 0.05, "0.000"), ("Tax", 0.01, "0.000"));
            TextOf(bytes, 6).Should().Be(text1, $"tiền đề: EPPlus hiện chữ theo văn hoá {culture}");
            TextOf(bytes, 7).Should().Be(text2);
            TextOf(bytes, 8).Should().Be(text3);

            var dry = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: true);
            var real = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: false);

            foreach (var (name, result) in new[] { ("Kiểm tra", dry), ("Nhập", real) })
            {
                result.Status.Should().BeTrue(result.Message);
                var detail = $"{name}: " + string.Join(" ; ", result.Data!.Rows.Select(r => $"{r.Row}:{r.Ok}:{r.Message}"));
                result.Data.Rows.Select(r => r.Ok).Should().Equal([false, false, false], detail);
                result.Data.Rows.Should().OnlyContain(r => r.Message.Contains("3 chữ số thập phân gây nhầm với dấu nghìn"), detail);
                result.Data.Success.Should().Be(0, detail);
            }
            _rig.Count("SELECT COUNT(*) FROM \"TaxAndServiceCharge\"").Should().Be(0, "không ghi dòng nào — KHÔNG có Phí dịch vụ 100% / 50% hay Thuế 10 ghi lặng lẽ");
        });
    }

    [Theory]
    [InlineData("General", "7,5")]
    [InlineData("0.00", "7,50")]
    public async Task OSo7Phay5_DinhDangGeneralHoac2ChuSoThapPhan_VanNhanLa7Phay5_CaHaiLuot(string format, string expectedText)
    {
        await UnderCultureAsync("vi-VN", async () =>
        {
            var bytes = File(("ServiceCharge", 7.5, format));
            TextOf(bytes, 6).Should().Be(expectedText, "tiền đề: chữ hiện ra dưới vi-VN");

            var dry = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: true);
            var real = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: false);

            dry.Data!.Rows.Select(r => r.Ok).Should().Equal([true], string.Join(" ; ", dry.Data.Rows.Select(r => r.Message)));
            real.Data!.Rows.Select(r => r.Ok).Should().Equal([true], string.Join(" ; ", real.Data.Rows.Select(r => r.Message)));
            _rig.Rows("SELECT Type, CAST(Percentage AS REAL) FROM \"TaxAndServiceCharge\" WHERE HotelId = 1").Should().Equal("1|7.5");
        });
    }

    [Fact]
    public async Task SoThapPhan2ChuSoVaSoNguyen_VanNhan_KhongBiQuyTacBaChuSoChan()
    {
        var bytes = File(("ServiceCharge", 7.55, "General"), ("ServiceCharge", 12, "General"), ("Tax", 10, "General"));
        var dry = await _rig.Request(TaxAndServiceChargeRig.Dept1).Import.ImportAsync(new MemoryStream(bytes), dryRun: true);

        dry.Data!.Rows.Select(r => r.Ok).Should().Equal([true, true, true], string.Join(" ; ", dry.Data.Rows.Select(r => r.Message)));
    }
}
