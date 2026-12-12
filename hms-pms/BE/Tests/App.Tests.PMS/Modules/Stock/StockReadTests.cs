using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// HÀNH VI của các đường đọc (F-12-01 tồn kho, F-12-02 sổ, F-12-05 đối soát): tồn tính ra đúng, Tình trạng, tập sản phẩm của R-12-01-5, IDOR khách sạn khác ở bộ lọc và ở xem một dòng.
/// </summary>
public sealed class StockReadTests : IDisposable
{
    private readonly StockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task TonKho_CongCacKho_TapSanPhamDungR5_TinhTrangDung()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 10m);
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 5m);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 2m);
        _rig.Movement(_rig.Peanut, _rig.Main, 1, 1m);
        _rig.Movement(_rig.Untracked, _rig.Main, 0, 4m);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 99m, date: StockRig.Today.AddDays(1));   // sau ngày tra ⇒ không tính

        var result = await _rig.Request().Service.SearchInventory(new StockInventorySearchCommand());

        Assert.True(result.Status, result.Message);
        var rows = result.Data.ToDictionary(x => x.ProductId);
        Assert.Equal(13m, rows[_rig.Beer].Stock);
        Assert.Equal(EStockLevel.Normal, rows[_rig.Beer].Level);
        Assert.Equal(EStockLevel.Negative, rows[_rig.Peanut].Level);
        Assert.Equal(EStockLevel.Disabled, rows[_rig.Untracked].Level);   // tắt theo dõi nhưng có dòng cũ ⇒ vẫn hiện
        Assert.True(rows.ContainsKey(_rig.Stopped));                      // theo dõi kho, chưa có dòng ⇒ tồn 0
        Assert.Equal(0m, rows[_rig.Stopped].Stock);
        Assert.DoesNotContain(_rig.OtherProduct, rows.Keys);
    }

    [Fact]
    public async Task TonKho_LocMotSanPham_DungChoLoiSuaTuDongNgay_KhongDocKhachSanKhac()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 10m);
        _rig.Movement(_rig.Peanut, _rig.Main, 1, 1m);
        var service = _rig.Request().Service;

        var one = await service.SearchInventory(new StockInventorySearchCommand { ProductId = _rig.Peanut });
        var other = await service.SearchInventory(new StockInventorySearchCommand { ProductId = _rig.OtherProduct });

        Assert.Equal(_rig.Peanut, Assert.Single(one.Data).ProductId);
        Assert.Empty(other.Data);
    }

    [Fact]
    public async Task TonKho_TheoTungKho_ChiCapCoDong_VaLocTinhTrang()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 10m);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 2m);
        var service = _rig.Request().Service;

        var split = await service.SearchInventory(new StockInventorySearchCommand { ByWarehouse = true });
        var negative = await service.SearchInventory(new StockInventorySearchCommand { ByWarehouse = true, Level = [(int)EStockLevel.Negative] });
        var chips = await service.CountInventory(new StockInventorySearchCommand { ByWarehouse = true });

        Assert.Equal(2, split.Data.Count);
        var row = Assert.Single(negative.Data);
        Assert.Equal((_rig.Bar, -2m), (row.WarehouseId!.Value, row.Stock));
        Assert.Equal(2, chips.Data.Single(x => x.Status == null).Count);
        Assert.Equal(1, chips.Data.Single(x => x.Status == EStockLevel.Negative).Count);
    }

    [Fact]
    public async Task TonKho_DuoiToiThieu_VuotToiDa_TheoNguongSanPham()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 3m);
        var below = await _rig.Request().Service.SearchInventory(new StockInventorySearchCommand { Key = "bia" });
        _rig.Movement(_rig.Beer, _rig.Main, 0, 60m);
        var above = await _rig.Request().Service.SearchInventory(new StockInventorySearchCommand { Key = "BIA333" });

        Assert.Equal(EStockLevel.BelowMinimum, Assert.Single(below.Data).Level);
        Assert.Equal(EStockLevel.AboveMaximum, Assert.Single(above.Data).Level);
    }

    [Fact]
    public async Task TonKho_KhoKhachSanKhacTrongBoLoc_TuChoi_KhongDoc()
    {
        var result = await _rig.Request().Service.SearchInventory(new StockInventorySearchCommand { WarehouseId = [_rig.Main, _rig.OtherWarehouse] });

        Assert.False(result.Status);
        Assert.Equal(StockTransferRules.MsgFilterInvalid, result.Message);
    }

    [Fact]
    public async Task So_LocKetHop_TuDenSai_SanPhamKhachSanKhac()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 10m);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 2m, referenceItemId: 5);
        _rig.Movement(_rig.Peanut, _rig.Main, 2, -1m);
        var service = _rig.Request().Service;

        var auto = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { Source = StockRules.SourceAuto });
        var beer = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { ProductId = _rig.Beer, Type = [0] });
        var range = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { DateFrom = new DateOnly(2026, 11, 22), DateTo = new DateOnly(2026, 11, 21) });
        var foreign = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { ProductId = _rig.OtherProduct });
        var chips = await service.Count(new StockMovementSearchPagedCommand());
        var beerChips = await service.Count(new StockMovementSearchPagedCommand { ProductId = _rig.Beer, Type = [1] });   // Loại bị bỏ qua, bộ lọc khác vẫn áp (một GROUP BY)

        var row = Assert.Single(auto.Data);
        Assert.Equal((EStockMovementType.Export, -2m, true), (row.Type, row.StockChange, row.IsAuto));
        Assert.Single(beer.Data);
        Assert.Equal(StockTransferRules.MsgRangeInvalid, range.Message);
        Assert.Equal(StockTransferRules.MsgFilterInvalid, foreign.Message);
        Assert.Equal(3, chips.Data.Single(x => x.Status == null).Count);
        Assert.Equal(2, beerChips.Data.Single(x => x.Status == null).Count);
        Assert.Equal((1, 1, 0), (beerChips.Data.Single(x => x.Status == EStockMovementType.Import).Count, beerChips.Data.Single(x => x.Status == EStockMovementType.Export).Count, beerChips.Data.Single(x => x.Status == EStockMovementType.Adjustment).Count));
    }

    [Fact]
    public async Task XemMotDong_KhachSanKhac_KhongTonTai()
    {
        var foreign = _rig.Movement(_rig.OtherProduct, _rig.OtherWarehouse, 0, 1m, hotelId: 2);
        var own = _rig.Movement(_rig.Beer, _rig.Main, 0, 1m);
        var service = _rig.Request().Service;

        var denied = await service.GetById(foreign);
        var ok = await service.GetById(own);

        Assert.False(denied.Status);
        Assert.True(ok.Status, ok.Message);
        Assert.Equal("lon", ok.Data.UnitName);
    }

    [Fact]
    public async Task DoiSoat_ChiDongTuSinh_KemNguonDong()
    {
        var tx = _rig.Transaction();
        var item = _rig.Item(tx, _rig.Beer, 2m, _rig.Main);
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m, referenceItemId: item);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 2m, referenceItemId: item);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 9m);   // thủ công ⇒ không hiện
        var service = _rig.Request().Service;

        var result = await service.SearchReconciliation(new StockReconciliationSearchCommand());
        var manualDetail = await service.GetReconciliationById((int)_rig.Movements());

        Assert.Equal(2, result.Data.Count);
        Assert.Contains(result.Data, x => x.SourceKind == EStockSourceKind.Sale && x.TransactionId == tx);
        Assert.Contains(result.Data, x => x.SourceKind == EStockSourceKind.SaleCancelled);
        Assert.False(manualDetail.Status);
    }
}
