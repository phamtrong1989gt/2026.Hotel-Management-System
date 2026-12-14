using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Application;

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
        var beerChips = await service.Count(new StockMovementSearchPagedCommand { ProductId = _rig.Beer, OperationGroup = [3] });   // nhóm Nghiệp vụ bị bỏ qua, bộ lọc khác vẫn áp (một GROUP BY)

        var row = Assert.Single(auto.Data);
        Assert.Equal((EStockMovementType.Export, -2m, true), (row.Type, row.StockChange, row.IsAuto));
        Assert.Single(beer.Data);
        Assert.Equal(StockTransferRules.MsgRangeInvalid, range.Message);
        Assert.Equal(StockTransferRules.MsgFilterInvalid, foreign.Message);
        Assert.Equal(3, chips.Data.Single(x => x.Status == null).Count);
        Assert.Equal(2, beerChips.Data.Single(x => x.Status == null).Count);
        Assert.Equal((1, 1, 0, 0), Groups(beerChips.Data));
    }

    private static (int Receive, int Sale, int Transfer, int Count) Groups(List<StatusCountDTO<EStockOperationGroup>> chips)
    {
        int Of(EStockOperationGroup group) => chips.Single(x => x.Status == group).Count;
        return (Of(EStockOperationGroup.Receive), Of(EStockOperationGroup.Sale), Of(EStockOperationGroup.Transfer), Of(EStockOperationGroup.Count));
    }

    /// <summary>Một dòng cho MỖI nơi ghi sổ: nhập tay · bốn loại dòng tự sinh · hai đầu phiếu chuyển · kiểm kê (có dòng phiếu) · dòng tự sinh mất dòng chi tiết.</summary>
    private (int Receive, int Sale, int Return, int SaleCancelled, int ReturnCancelled, int Out, int In, int Counted, int Orphan, int Slip, int Tx) SeedEveryOrigin()
    {
        var tx = _rig.Transaction();
        var sold = _rig.Item(tx, _rig.Beer, 2m, _rig.Bar);
        var returned = _rig.Item(tx, _rig.Beer, -1m, _rig.Bar);
        var receive = _rig.Movement(_rig.Beer, _rig.Main, 0, 10m, createdUser: StockRig.ActorId);
        var sale = _rig.Movement(_rig.Beer, _rig.Bar, 1, 2m, referenceItemId: sold);
        var back = _rig.Movement(_rig.Beer, _rig.Bar, 0, 1m, referenceItemId: returned);
        var saleCancelled = _rig.Movement(_rig.Beer, _rig.Bar, 0, 2m, referenceItemId: sold);
        var returnCancelled = _rig.Movement(_rig.Beer, _rig.Bar, 1, 1m, referenceItemId: returned);
        var outLine = _rig.Movement(_rig.Peanut, _rig.Main, 1, 3m, transferId: 7);
        var inLine = _rig.Movement(_rig.Peanut, _rig.Bar, 0, 3m, transferId: 7);
        var counted = _rig.Movement(_rig.Peanut, _rig.Main, 2, -1m);
        var orphan = _rig.Movement(_rig.Beer, _rig.Main, 1, 1m, referenceItemId: 999999);
        var slip = CountSlip(1);
        CountLine(slip, _rig.Peanut, counted, 1);
        return (receive, sale, back, saleCancelled, returnCancelled, outLine, inLine, counted, orphan, slip, tx);
    }

    private int CountSlip(int hotelId) => _rig.Base.SeedRaw("StockCount",
        ("HotelId", hotelId), ("WarehouseId", hotelId == 1 ? _rig.Main : _rig.OtherWarehouse), ("Status", 2), ("CountDate", StockRig.Text(StockRig.Today)),
        ("Reason", "Kiểm kê"), ("SubmittedUser", null), ("SubmittedDate", null), ("ThresholdAtSubmit", null), ("CreatedDate", StockRig.Stamp), ("CreatedUser", 0), ("UpdatedDate", null), ("UpdatedUser", null));

    private void CountLine(int countId, int productId, int movementId, int hotelId) => _rig.Base.SeedRaw("StockCountLine",
        ("StockCountId", countId), ("HotelId", hotelId), ("ProductId", productId), ("ExpectedStock", "1.0"), ("CountedQuantity", "0.0"),
        ("UnitPrice", "0.0"), ("Result", 0), ("StockMovementId", movementId), ("StockAtPosting", null), ("CreatedDate", StockRig.Stamp), ("CreatedUser", 0));

    [Fact]
    public async Task So_NghiepVuVaChungTu_TungNoiGhi()
    {
        var seed = SeedEveryOrigin();

        var rows = (await _rig.Request().Service.SearchPagedAsync(new StockMovementSearchPagedCommand { PageSize = 50 })).Data.ToDictionary(x => x.Id);

        Assert.Equal(EStockOperation.Receive, rows[seed.Receive].Operation);
        Assert.Equal(EStockOperation.Sale, rows[seed.Sale].Operation);
        Assert.Equal(EStockOperation.Return, rows[seed.Return].Operation);
        Assert.Equal(EStockOperation.SaleCancelled, rows[seed.SaleCancelled].Operation);
        Assert.Equal(EStockOperation.ReturnCancelled, rows[seed.ReturnCancelled].Operation);
        Assert.Equal(EStockOperation.TransferOut, rows[seed.Out].Operation);
        Assert.Equal(EStockOperation.TransferIn, rows[seed.In].Operation);
        Assert.Equal(EStockOperation.Count, rows[seed.Counted].Operation);
        Assert.Null(rows[seed.Orphan].Operation);
        Assert.Equal((seed.Tx, (int?)null), (rows[seed.Sale].TransactionId!.Value, rows[seed.Orphan].TransactionId));
        Assert.Equal(seed.Slip, rows[seed.Counted].StockCountId);
        Assert.All(rows.Values.Where(x => x.Id != seed.Counted), x => Assert.Null(x.StockCountId));
    }

    [Fact]
    public async Task So_LocNhomNghiepVu_VaDemChip_KhopNhau()
    {
        var seed = SeedEveryOrigin();
        var service = _rig.Request().Service;

        async Task<int[]> Ids(params int[] groups) => (await service.SearchPagedAsync(new StockMovementSearchPagedCommand { OperationGroup = [.. groups], PageSize = 50 })).Data.Select(x => x.Id).Order().ToArray();

        Assert.Equal([seed.Receive], await Ids(0));
        Assert.Equal(new[] { seed.Sale, seed.Return, seed.SaleCancelled, seed.ReturnCancelled, seed.Orphan }.Order().ToArray(), await Ids(1));
        Assert.Equal(new[] { seed.Out, seed.In }.Order().ToArray(), await Ids(2));
        Assert.Equal([seed.Counted], await Ids(3));
        Assert.Equal(new[] { seed.Receive, seed.Counted }.Order().ToArray(), await Ids(0, 3));

        var all = (await service.Count(new StockMovementSearchPagedCommand { OperationGroup = [2] })).Data;
        Assert.Equal((1, 5, 2, 1), Groups(all));
        Assert.Equal(9, all.Single(x => x.Status == null).Count);
        var bar = (await service.Count(new StockMovementSearchPagedCommand { WarehouseId = [_rig.Bar] })).Data;
        Assert.Equal((0, 4, 1, 0), Groups(bar));

        var wrong = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { OperationGroup = [4] });
        Assert.Equal(StockTransferRules.MsgFilterInvalid, wrong.Message);
        Assert.Equal(StockTransferRules.MsgFilterInvalid, (await service.Count(new StockMovementSearchPagedCommand { CreatedUser = -1 })).Message);
    }

    [Fact]
    public async Task So_LocNguoiGhi_CaHeThong()
    {
        var seed = SeedEveryOrigin();
        var service = _rig.Request().Service;

        var mine = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { CreatedUser = StockRig.ActorId, PageSize = 50 });
        var system = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { CreatedUser = 0, PageSize = 50 });

        Assert.Equal([seed.Receive], mine.Data.Select(x => x.Id).ToArray());
        Assert.Equal(8, system.Data.Count);
    }

    [Fact]
    public async Task So_PhieuKiemKeKhachSanKhac_KhongLoChungTu()
    {
        var counted = _rig.Movement(_rig.Peanut, _rig.Main, 2, -1m);
        CountLine(CountSlip(2), _rig.Peanut, counted, 2);   // dòng phiếu của khách sạn 2 trỏ dòng sổ khách sạn 1
        var service = _rig.Request().Service;

        var page = await service.SearchPagedAsync(new StockMovementSearchPagedCommand());
        var one = await service.GetById(counted);

        Assert.Null(Assert.Single(page.Data).StockCountId);
        Assert.Null(one.Data.StockCountId);
        Assert.Equal(EStockOperation.Count, one.Data.Operation);
    }

    [Fact]
    public async Task OLoc_NapSan_ChiKhachSanDangLam_NguoiGhiCoHeThong()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, createdUser: StockRig.ActorId);
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, createdUser: 0);
        _rig.Movement(_rig.OtherProduct, _rig.OtherWarehouse, 0, 1m, hotelId: 2, createdUser: 4242);

        var options = (await _rig.Request().Service.GetFilterOptions()).Data;

        Assert.Contains(options.Products, x => x.Id == _rig.Untracked);
        Assert.Contains(options.Products, x => x.Id == _rig.Stopped);
        Assert.DoesNotContain(options.Products, x => x.Id == _rig.OtherProduct);
        Assert.Equal([0, StockRig.ActorId], options.Creators.Select(x => x.Id).ToArray());
        Assert.Equal(StockRules.SystemUserName, options.Creators[0].Name);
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
