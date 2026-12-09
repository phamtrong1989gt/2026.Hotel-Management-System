using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>Hàm THUẦN của <see cref="StockRules"/>: Tình trạng theo thứ tự R-12-01-13, Nguồn dòng R-12-05-21, số lượng nhập R-12-03-5 (cạnh biên).</summary>
public sealed class StockRulesTests
{
    [Theory]
    [InlineData(false, "-5", null, null, EStockLevel.Disabled)]   // tắt theo dõi thắng mọi thứ
    [InlineData(true, "-0.001", "0", null, EStockLevel.Negative)]   // âm thắng dưới tối thiểu
    [InlineData(true, "0", null, null, EStockLevel.Normal)]       // 0 không âm
    [InlineData(true, "4.999", "5", "10", EStockLevel.BelowMinimum)]
    [InlineData(true, "5", "5", "10", EStockLevel.Normal)]            // bằng ngưỡng ⇒ bình thường
    [InlineData(true, "10.001", "5", "10", EStockLevel.AboveMaximum)]
    [InlineData(true, "10", "5", "10", EStockLevel.Normal)]
    public void Level_TheoThuTu(bool tracked, string stock, string? minimum, string? maximum, EStockLevel expected)
        => Assert.Equal(expected, StockRules.Level(tracked, D(stock)!.Value, D(minimum), D(maximum)));

    private static decimal? D(string? value) => value is null ? null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(EStockMovementType.Export, 2, EStockSourceKind.Sale)]
    [InlineData(EStockMovementType.Import, -2, EStockSourceKind.PartialReturn)]
    [InlineData(EStockMovementType.Import, 2, EStockSourceKind.SaleCancelled)]
    [InlineData(EStockMovementType.Export, -2, EStockSourceKind.ReturnCancelled)]
    public void SourceKind_TheoLoaiVaDau(EStockMovementType type, int itemQuantity, EStockSourceKind expected)
        => Assert.Equal(expected, StockRules.SourceKind(type, itemQuantity));

    [Fact]
    public void SourceKind_KhongThayDongChiTiet_Null() => Assert.Null(StockRules.SourceKind(EStockMovementType.Export, null));

    [Theory]
    [InlineData("0.001", null)]
    [InlineData("9999999.999", null)]
    [InlineData("9999999.9991", StockRules.MsgQuantityTooLarge)]   // quá trần xét TRƯỚC số lẻ
    [InlineData("0.0001", StockRules.MsgQuantityScale)]
    [InlineData("0", StockRules.MsgQuantityNotPositive)]
    public void CheckQuantity_CanhBien(string value, string? expected)
        => Assert.Equal(expected, StockRules.CheckQuantity(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}
