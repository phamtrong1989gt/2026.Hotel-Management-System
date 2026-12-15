using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Báo cáo Tồn kho (F-15-09) với phiếu nhập kho (A-197, R-12-03-28): số HUỶ NHẬP được TRỪ khỏi cột «Nhập», KHÔNG vào cột «Xuất»; công thức Đầu kỳ + Nhập + Điều chỉnh − Xuất = Cuối kỳ vẫn đúng;
/// hộp biến động của sản phẩm gọi dòng Xuất đối ứng của huỷ phiếu là «Huỷ nhập».
/// </summary>
public sealed class OperationsReportStockReceiptTests : IDisposable
{
    private static readonly DateTime Today = OperationsReportRig.Today;

    private readonly OperationsReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TonKho_HuyNhapTruKhoiCotNhap_KhongVaoCotXuat_CongThucVanDung()
    {
        _rig.SeedMovement(1, _rig.ProductNuoc, _rig.Warehouse1, 0, 10m, new DateTime(2026, 11, 15), receiptId: 7);   // phiếu nhập 7: nhập 10
        _rig.SeedMovement(1, _rig.ProductNuoc, _rig.Warehouse1, 1, 4m, new DateTime(2026, 11, 16), receiptId: 7);    // huỷ phiếu 7: dòng Xuất đối ứng 4

        var result = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, Keyword = "nuoc", PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var row = result.Data.Rows.Should().ContainSingle().Subject;
        (row.Opening, row.Import, row.Export, row.Adjustment, row.Closing).Should().Be((0m, 66m, 2m, 3m, 67m), "Nhập = 60 + 10 − 4 huỷ nhập; Xuất chỉ còn 2 (bán)");
    }

    [Fact]
    public async Task HopBienDong_DongXuatCuaPhieuNhapMangNhanHuyNhap()
    {
        _rig.SeedMovement(1, _rig.ProductNuoc, _rig.Warehouse1, 0, 10m, new DateTime(2026, 11, 15), receiptId: 7);
        _rig.SeedMovement(1, _rig.ProductNuoc, _rig.Warehouse1, 1, 4m, new DateTime(2026, 11, 16), receiptId: 7);

        var detail = await _rig.Request().Service.GetStockMovements(new OperationsReportStockMovementQuery { ProductId = _rig.ProductNuoc, FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 });

        detail.Status.Should().BeTrue(detail.Message);
        detail.Data.Select(x => (x.TypeLabel, x.Quantity)).Should().Equal(("Nhập", 60m), ("Nhập", 10m), ("Huỷ nhập", 4m), ("Điều chỉnh", 3m), ("Xuất", 2m));
    }
}
