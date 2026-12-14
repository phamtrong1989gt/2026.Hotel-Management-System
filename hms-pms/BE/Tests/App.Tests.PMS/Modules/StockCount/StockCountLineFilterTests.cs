using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// Bộ lọc lưới dòng NotCounted / HasDifference / OverThreshold và hai số đếm của màn xem (ViewDiffLineCount, OverThresholdLineCount) — R-12-04-44, R-12-06-36 [dev duyệt 2026-12-14]:
/// «Có lệch» = lệch ĐANG HIỆN theo trạng thái phiếu, «Vượt ngưỡng» = cờ DTO trả, lọc trước khi phân trang, đếm mù không lộ qua bộ lọc.
/// </summary>
public sealed class StockCountLineFilterTests : IDisposable
{
    private readonly StockCountRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<(List<int> Products, int Total)> Search(int countId, bool notCounted = false, bool hasDifference = false, bool overThreshold = false,
        int page = 1, int size = 50, List<EStockCountLineResult>? result = null, string? key = null)
    {
        var response = await _rig.Request().Service.SearchLines(new StockCountLineSearchCommand
        {
            StockCountId = countId, NotCounted = notCounted, HasDifference = hasDifference, OverThreshold = overThreshold,
            PageIndex = page, PageSize = size, Result = result ?? [], Key = key,
        });
        Assert.True(response.Status, response.Message);
        return (response.Data.Select(x => x.ProductId).ToList(), (int)(response.Total ?? 0));
    }

    private async Task<StockCountDetailDTO> Head(int countId)
    {
        var response = await _rig.Request(StockCountRig.SecondPerson).Service.GetById(countId);
        Assert.True(response.Status, response.Message);
        return response.Data;
    }

    [Fact]
    public async Task DemMu_PhieuNhap_HaiCoKhongLoDongAnTon_HaiSoDemTraNull_ChuaDemKhopSoThieu()
    {
        _rig.Threshold(0m);
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m, unitPrice: 30000m);                                                   // ẩn tồn, lệch thật -2, vượt CF-21
        _rig.Line(id, _rig.Coke, expected: 4m, counted: null, unitPrice: 15000m);                                                        // chưa đếm
        _rig.Line(id, _rig.Water, expected: 7m, counted: 5m, unitPrice: 5000m, result: EStockCountLineResult.StockChanged, stockAtPosting: 6m);   // đã lộ tồn
        _rig.Line(id, _rig.Stock.Peanut, expected: 1m, counted: null, result: EStockCountLineResult.Skipped);                              // đã xong: không tính «chưa đếm»

        // Chỉ dòng Tồn đã đổi (không ẩn) khớp được «Có lệch» / «Vượt ngưỡng»; dòng ẩn tồn không bao giờ khớp.
        Assert.Equal([_rig.Water], (await Search(id, hasDifference: true)).Products);
        Assert.Equal([_rig.Water], (await Search(id, overThreshold: true)).Products);

        var missing = await Search(id, notCounted: true);
        Assert.Equal([_rig.Coke], missing.Products);
        var head = await Head(id);
        Assert.Equal(missing.Total, head.MissingCountLineCount);
        Assert.Null(head.ViewDiffLineCount);
        Assert.Null(head.OverThresholdLineCount);
        Assert.Empty((await Search(id, notCounted: true, result: [EStockCountLineResult.StockChanged])).Products);
    }

    [Fact]
    public async Task ChoDuyet_CoLechTheoTonHienTai_VuotNguongTheoTonLucDem_LocTruocKhiPhanTrang()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 10m);
        _rig.Stock.Movement(_rig.Coke, _rig.Stock.Main, 0, 3m);
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        _rig.Line(id, _rig.Stock.Beer, expected: 12m, counted: 10m, unitPrice: 30000m);   // tồn hiện tại 10: không lệch đang hiện; vượt ngưỡng lúc gửi (10 - 12)
        _rig.Line(id, _rig.Coke, expected: 0m, counted: 0m, unitPrice: 15000m);           // lệch đang hiện -3; không vượt (đếm = tồn lúc đếm)
        _rig.Line(id, _rig.Water, expected: 2m, counted: 5m, unitPrice: 5000m);           // lệch đang hiện 5; vượt

        Assert.Equal([_rig.Coke, _rig.Water], (await Search(id, hasDifference: true)).Products);
        Assert.Equal([_rig.Stock.Beer, _rig.Water], (await Search(id, overThreshold: true)).Products);
        Assert.Equal([_rig.Water], (await Search(id, hasDifference: true, overThreshold: true)).Products);
        Assert.Equal([_rig.Water], (await Search(id, hasDifference: true, key: "nuoc")).Products);

        var second = await Search(id, hasDifference: true, page: 2, size: 1);
        Assert.Equal([_rig.Water], second.Products);
        Assert.Equal(2, second.Total);

        var head = await Head(id);
        Assert.Equal(2, head.ViewDiffLineCount);
        Assert.Equal(2, head.OverThresholdLineCount);
    }

    [Fact]
    public async Task DaGhiKhongQuaDuyet_CoLechTheoLechDaGhi_KhongNguongLucGui_KhongDongNaoVuot()
    {
        var id = _rig.Count(EStockCountStatus.Posted);
        _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m, unitPrice: 30000m, result: EStockCountLineResult.Posted, stockAtPosting: 10m, difference: -2m);
        _rig.Line(id, _rig.Coke, expected: 4m, counted: 4m, result: EStockCountLineResult.Matched, stockAtPosting: 4m, difference: 0m);
        _rig.Line(id, _rig.Water, expected: 2m, counted: null, result: EStockCountLineResult.Skipped);

        Assert.Equal([_rig.Stock.Beer], (await Search(id, hasDifference: true)).Products);
        Assert.Empty((await Search(id, overThreshold: true)).Products);
        Assert.Empty((await Search(id, notCounted: true)).Products);

        var head = await Head(id);
        Assert.Equal(1, head.ViewDiffLineCount);
        Assert.Equal(0, head.OverThresholdLineCount);
    }

    [Fact]
    public async Task DaGhi_GiaTriLechTheoLechDaGhi_KhongTheoTonLucDem()
    {
        var id = _rig.Count(EStockCountStatus.Posted);
        // Sổ lúc đếm 10, đếm 8, lúc ghi sổ còn 8 ⇒ không ghi lệch nào, giá trị 0 (không phải 2 × 30.000).
        _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m, unitPrice: 30000m, result: EStockCountLineResult.Matched, stockAtPosting: 8m, difference: 0m);
        _rig.Line(id, _rig.Coke, expected: 10m, counted: 8m, unitPrice: 15000m, result: EStockCountLineResult.Posted, stockAtPosting: 9m, difference: -1m);
        _rig.Line(id, _rig.Water, expected: 2m, counted: 5m, unitPrice: 5000m, result: EStockCountLineResult.Skipped);   // không ghi gì ⇒ để trống

        var response = await _rig.Request().Service.SearchLines(new StockCountLineSearchCommand { StockCountId = id, PageIndex = 1, PageSize = 50 });

        Assert.True(response.Status, response.Message);
        Assert.Equal(new decimal?[] { 0m, 15000m, null }, response.Data.Select(x => x.DifferenceValue));
    }

    [Fact]
    public async Task TuChoi_CoLechTheoSoDemTruTonLucDem_VuotTheoNguongLucGui()
    {
        _rig.Stock.Movement(_rig.Coke, _rig.Stock.Main, 0, 9m);
        var id = _rig.Count(EStockCountStatus.PendingApproval, threshold: 20000m);
        _rig.Line(id, _rig.Stock.Beer, expected: 10m, counted: 8m, unitPrice: 30000m);   // |-2| × 30.000 > 20.000
        _rig.Line(id, _rig.Coke, expected: 4m, counted: 5m, unitPrice: 15000m);          // lệch 1 (15.000 đ): không vượt
        _rig.Line(id, _rig.Water, expected: 2m, counted: 2m, unitPrice: 5000m);          // không lệch
        var rejected = await _rig.Request(StockCountRig.SecondPerson).Service.Reject(_rig.Reject(id));
        Assert.True(rejected.Status, rejected.Message);

        Assert.Equal([_rig.Stock.Beer, _rig.Coke], (await Search(id, hasDifference: true)).Products);
        Assert.Equal([_rig.Stock.Beer], (await Search(id, overThreshold: true)).Products);

        var head = await Head(id);
        Assert.Equal(2, head.ViewDiffLineCount);
        Assert.Equal(1, head.OverThresholdLineCount);
    }
}
