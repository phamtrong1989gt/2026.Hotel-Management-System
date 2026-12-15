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
    [InlineData(EStockMovementType.Import, false, null, null, EStockOperation.Receive)]
    [InlineData(EStockMovementType.Export, true, null, 2, EStockOperation.Sale)]
    [InlineData(EStockMovementType.Import, true, null, -2, EStockOperation.Return)]
    [InlineData(EStockMovementType.Import, true, null, 2, EStockOperation.SaleCancelled)]
    [InlineData(EStockMovementType.Export, true, null, -2, EStockOperation.ReturnCancelled)]
    [InlineData(EStockMovementType.Export, false, 7, null, EStockOperation.TransferOut)]
    [InlineData(EStockMovementType.Import, false, 7, null, EStockOperation.TransferIn)]
    [InlineData(EStockMovementType.Adjustment, false, null, null, EStockOperation.Count)]
    [InlineData(EStockMovementType.Export, false, null, null, null)]   // không nơi ghi nào tạo dòng xuất tay
    [InlineData(EStockMovementType.Export, true, null, null, null)]    // mất dòng chi tiết nguồn
    public void Operation_TheoNoiGhi(EStockMovementType type, bool isAuto, int? transferId, int? itemQuantity, EStockOperation? expected)
        => Assert.Equal(expected, StockRules.Operation(type, isAuto, transferId, itemQuantity));

    [Theory]
    [InlineData(EStockMovementType.Import, EStockOperation.Receive)]            // dòng Nhập của phiếu nhập
    [InlineData(EStockMovementType.Export, EStockOperation.ReceiptCancelled)]   // dòng Xuất đối ứng của huỷ phiếu nhập (R-12-03-28)
    [InlineData(EStockMovementType.Adjustment, null)]
    public void Operation_DongCuaPhieuNhap(EStockMovementType type, EStockOperation? expected)
        => Assert.Equal(expected, StockRules.Operation(type, false, null, null, stockReceiptId: 5));

    [Theory]
    [InlineData(EStockMovementType.Import)]
    [InlineData(EStockMovementType.Export)]
    public void OperationGroupOf_DongCuaPhieuNhap_ThuocNhomNhapHang(EStockMovementType type)
        => Assert.Equal(EStockOperationGroup.Receive, StockRules.OperationGroupOf(false, false, type, isReceipt: true));

    [Theory]
    [InlineData(true, false, EStockMovementType.Export, EStockOperationGroup.Sale)]
    [InlineData(false, true, EStockMovementType.Import, EStockOperationGroup.Transfer)]
    [InlineData(false, false, EStockMovementType.Adjustment, EStockOperationGroup.Count)]
    [InlineData(false, false, EStockMovementType.Import, EStockOperationGroup.Receive)]
    [InlineData(false, false, EStockMovementType.Export, null)]
    public void OperationGroupOf_UuTienTuSinhRoiChuyenKho(bool isAuto, bool isTransfer, EStockMovementType type, EStockOperationGroup? expected)
        => Assert.Equal(expected, StockRules.OperationGroupOf(isAuto, isTransfer, type));

    [Theory]
    [InlineData("0.001", null)]
    [InlineData("9999999.999", null)]
    [InlineData("9999999.9991", StockRules.MsgQuantityTooLarge)]   // quá trần xét TRƯỚC số lẻ
    [InlineData("0.0001", StockRules.MsgQuantityScale)]
    [InlineData("0", StockRules.MsgQuantityNotPositive)]
    public void CheckQuantity_CanhBien(string value, string? expected)
        => Assert.Equal(expected, StockRules.CheckQuantity(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}
