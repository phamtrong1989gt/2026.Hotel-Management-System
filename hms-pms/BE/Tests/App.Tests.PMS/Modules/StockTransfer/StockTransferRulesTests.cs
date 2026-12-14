using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using ProductEntity = App.Modules.PMS.Domain.Product;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Luật THUẦN của chuyển kho (R-12-07-8, -10, -15, -16, -18): kiểm số lượng, ngày, ghi chú dòng kho, câu thông báo.</summary>
public sealed class StockTransferRulesTests
{
    [Theory]
    [InlineData(null, "Số lượng chuyển phải lớn hơn 0")]
    [InlineData("0", "Số lượng chuyển phải lớn hơn 0")]
    [InlineData("-1", "Số lượng chuyển phải lớn hơn 0")]
    [InlineData("-0.0001", "Số lượng chuyển phải lớn hơn 0")]
    [InlineData("10000000", "Số lượng chuyển tối đa 9.999.999,999")]
    [InlineData("9999999.9991", "Số lượng chuyển tối đa 9.999.999,999")]   // vượt trần xét TRƯỚC số chữ số lẻ
    [InlineData("1.2345", "Số lượng chuyển tối đa 3 chữ số thập phân")]
    [InlineData("0.0001", "Số lượng chuyển tối đa 3 chữ số thập phân")]    // không làm tròn về 0
    public void SoLuong_SaiLuat_DungMotCau_TheoThuTu(string? text, string message)
        => StockTransferRules.CheckQuantity(text is null ? null : decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(message);

    [Theory]
    [InlineData("0.001")]
    [InlineData("1.5000")]
    [InlineData("9999999.999")]
    public void SoLuong_HopLe(string text)
        => StockTransferRules.CheckQuantity(decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)).Should().BeNull();

    [Theory]
    [InlineData("2026-11-21", true)]
    [InlineData("2026-11-21T00:00:00", true)]
    [InlineData("2026-11-21T10:00:00", false)]
    [InlineData("21/11/2026", false)]
    [InlineData("2026-13-01", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void NgayDaDoc_ChiNhanNgayThuan(string? text, bool valid)
    {
        StockTransferRules.TryParseBusinessDate(text, out var day).Should().Be(valid);
        if (valid) day.Should().Be(new DateTime(2026, 11, 21));
    }

    [Fact]
    public void GhiChuDongKho_KhongCoGhiChu_ChiCoSoPhieu()
        => StockTransferRules.MovementNote(12, null).Should().Be("Chuyển kho 12");

    [Fact]
    public void GhiChuDongKho_CoGhiChu_GhepSauHaiCham()
        => StockTransferRules.MovementNote(12, "Bổ sung quầy bar").Should().Be("Chuyển kho 12: Bổ sung quầy bar");

    [Fact]
    public void GhiChuDongKho_GhiChu500KyTu_Cat500_GiuNguyenPhanDau()
    {
        var note = new string('a', 500);

        var result = StockTransferRules.MovementNote(1234, note);

        result.Should().HaveLength(500).And.StartWith("Chuyển kho 1234: ").And.EndWith("a");
    }

    [Fact]
    public void GhiChuDongKho_KhongCatDoiCapSurrogate()
    {
        const string prefix = "Chuyển kho 1: ";
        var note = new string('a', 499 - prefix.Length) + "😀" + "bbb";   // nửa đầu cặp surrogate rơi đúng vị trí thứ 500

        var result = StockTransferRules.MovementNote(1, note);

        result.Should().HaveLength(499);
        char.IsHighSurrogate(result[^1]).Should().BeFalse();
    }

    [Fact]
    public void ThayDoiTon_ChiXuatDoiDau_DieuChinhGiuDau()
    {
        StockTransferRules.StockChange(EStockMovementType.Import, 5m).Should().Be(5m);
        StockTransferRules.StockChange(EStockMovementType.Export, 5m).Should().Be(-5m);
        StockTransferRules.StockChange(EStockMovementType.Adjustment, -2m).Should().Be(-2m);
    }

    [Fact]
    public void CauThongBao_DungNguyenVanVaDinhDangSo()
    {
        StockTransferRules.InsufficientMessage(1234.5m, "chai", 2000m).Should().Be("Kho nguồn chỉ còn 1.234,5 chai; không chuyển được 2.000.");
        StockTransferRules.InsufficientMessage(-3.000m, "", 1m).Should().Be("Kho nguồn chỉ còn -3; không chuyển được 1.");
        StockTransferRules.StockChangedMessage("Bia", "Kho chính", 24m, 20.125m).Should()
            .Be("Tồn của Bia ở Kho chính đã đổi từ 24 sang 20,125 kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận.");
        StockTransferRules.DayChangedMessage(new DateTime(2026, 11, 20), new DateTime(2026, 11, 21)).Should()
            .Be("Ngày hệ thống đã đổi từ 20/11/2026 sang 21/11/2026, vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại.");
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("vi-VN")]
    public void SoTrongCau_KieuVietNam_KhongPhuThuocCultureCuaMay(string culture)
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);

            StockTransferRules.FormatQuantity(9999999.999m).Should().Be("9.999.999,999");
            StockTransferRules.FormatQuantity(-1234.5m).Should().Be("-1.234,5", "chuyển kho, Kiểm kê, Nhập kho và kiểm toàn vẹn kho dùng chung một bộ định dạng");
            StockTransferRules.FormatQuantity(24.000m).Should().Be("24");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void MucOLocSanPham_TenKemDuoi_ChiThemMaKhiTrungTen()
    {
        static ProductEntity Item(int id, string code, string name, bool active = true, bool tracked = true)
            => new() { Id = id, Code = code, Name = name, Status = active, UseWarehouse = tracked };

        var options = StockTransferRules.ProductFilterOptions(
        [
            Item(3, "L1", "Lạc rang"), Item(2, "B2", "bia", active: false), Item(1, "B1", "Bia"), Item(4, "M4", "  ", tracked: false),
        ]);

        options.Select(x => (x.Id, x.Name)).Should().Equal((1, "Bia · B1"), (2, "bia · B2 (đã ngừng)"), (3, "Lạc rang"), (4, "M4 (không theo dõi kho)"));
    }
}
