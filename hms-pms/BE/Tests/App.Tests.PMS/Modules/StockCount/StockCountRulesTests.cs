using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>Hàm THUẦN của <see cref="StockCountRules"/>: CF-21 từng dòng (R-12-04-22, R-12-06-27), giá trị lệch làm tròn nửa lên, số đếm, ngưỡng, mốc sửa luôn tăng (R-12-04-35), ghi chú dòng kho (R-12-04-28).</summary>
public sealed class StockCountRulesTests
{
    [Theory]
    [InlineData(-2.0, 15000.0, null, false)]        // chưa đặt CF-21 ⇒ không bao giờ vượt
    [InlineData(0.0, 15000.0, 0.0, false)]            // lệch 0 không vượt kể cả CF-21 = 0
    [InlineData(1.0, 0.0, 0.0, true)]                 // CF-21 = 0: mọi lệch khác 0 vượt, kể cả giá 0
    [InlineData(1.0, 0.0, 1.0, false)]                // CF-21 > 0: giá 0 không vượt
    [InlineData(-2.0, 15000.0, 30000.0, false)]       // bằng ngưỡng không vượt
    [InlineData(-2.0, 15000.0, 29999.0, true)]        // lớn hơn ngưỡng ⇒ vượt (so |lệch| × giá)
    public void OverThreshold_TheoTungDong(double difference, double price, double? threshold, bool expected)
        => Assert.Equal(expected, StockCountRules.OverThreshold((decimal)difference, (decimal)price, threshold is { } t ? (decimal)t : null));

    [Fact]
    public void DifferenceValue_LamTronNuaLenVeDong()
    {
        Assert.Equal(3m, StockCountRules.DifferenceValue(-0.5m, 5m));      // 2.5 ⇒ 3
        Assert.Equal(2m, StockCountRules.DifferenceValue(0.4m, 5m));       // 2.0
        Assert.Equal(30000m, StockCountRules.DifferenceValue(-2m, 15000m));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0.0, null)]
    [InlineData(9999999.999, null)]
    [InlineData(-0.001, StockCountRules.MsgCountInvalid)]
    [InlineData(10000000.0, StockCountRules.MsgCountInvalid)]
    [InlineData(1.0001, StockCountRules.MsgCountInvalid)]
    public void CheckCount_TuKhongDenGioiHan_BaSoLe(double? value, string? expected)
        => Assert.Equal(expected, StockCountRules.CheckCount(value is { } v ? (decimal)v : null));

    [Theory]
    [InlineData(0.0, null)]
    [InlineData(9999999999999.0, null)]
    [InlineData(10000000000000.0, StockCountRules.MsgThresholdTooLong)]
    [InlineData(-1.0, StockCountRules.MsgThresholdInvalid)]
    [InlineData(0.5, StockCountRules.MsgThresholdInvalid)]
    public void CheckThreshold_SoNguyenKhongAm_MuoiBaChuSo(double value, string? expected)
        => Assert.Equal(expected, StockCountRules.CheckThreshold((decimal)value));

    [Fact]
    public void CheckThreshold_Trong_TuChoi() => Assert.Equal(StockCountRules.MsgThresholdInvalid, StockCountRules.CheckThreshold(null));

    [Fact]
    public void NextStamp_LuonLonHonMocCu_CatVeMiliGiay()
    {
        var old = new DateTime(2026, 11, 21, 10, 0, 0, 500);
        Assert.Equal(old.AddMilliseconds(1), StockCountRules.NextStamp(old, old));                 // đồng hồ chưa qua ⇒ +1 ms
        Assert.Equal(old.AddMilliseconds(1), StockCountRules.NextStamp(old.AddTicks(-10), old));   // đồng hồ lùi ⇒ vẫn lớn hơn
        var later = new DateTime(2026, 11, 21, 10, 0, 1).AddTicks(12345);
        Assert.Equal(StockCountRules.TruncateMs(later), StockCountRules.NextStamp(later, old));
        Assert.True(StockCountRules.SameStamp(later, StockCountRules.TruncateMs(later)));
        Assert.True(StockCountRules.SameStamp(null, null));
        Assert.False(StockCountRules.SameStamp(later, null));
    }

    [Fact]
    public void MovementNote_GhiChuDongHoacLyDo_Toi500()
    {
        Assert.Equal("Phiếu kiểm kê 12. tủ 101", StockCountRules.MovementNote(12, " tủ 101 ", "Kiểm cuối tháng"));
        Assert.Equal("Phiếu kiểm kê 12. Kiểm cuối tháng", StockCountRules.MovementNote(12, "  ", "Kiểm cuối tháng"));
        Assert.Equal(500, StockCountRules.MovementNote(1234567890, null, new string('x', 600)).Length);
    }

    [Fact]
    public void AllDone_CanItNhatMotDong_MoiDongXong()
    {
        Assert.False(StockCountRules.AllDone([]));
        Assert.True(StockCountRules.AllDone([EStockCountLineResult.Posted, EStockCountLineResult.Matched, EStockCountLineResult.Skipped]));
        Assert.False(StockCountRules.AllDone([EStockCountLineResult.Posted, EStockCountLineResult.StockChanged]));
    }
}
