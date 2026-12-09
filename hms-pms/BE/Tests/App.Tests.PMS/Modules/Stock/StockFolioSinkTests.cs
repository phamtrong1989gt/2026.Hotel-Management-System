using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// HÀNH VI của bên nhận K59 (F-12-05 R-12-05-4…17; A-118 DEV CHỐT 2, 5): bán ⇒ Export (tồn giảm), trả hàng một phần ⇒ Import, huỷ ⇒ dòng đối ứng ở CHÍNH kho gốc (tồn về như cũ),
/// bỏ qua đúng chỗ, không ghi trùng, lỗi ⇒ <see cref="FolioAbortException"/> (Folio hoàn cả giao dịch tiền).
/// </summary>
public sealed class StockFolioSinkTests : IDisposable
{
    private readonly StockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private List<StockMovement> Rows(StockRequest request) => request.Db.Set<StockMovement>().AsNoTracking().OrderBy(x => x.Id).ToList();

    /// <summary>Như Folio (R-12-05-16 / 19): khoá TRƯỚC hợp sản phẩm của dòng sắp chèn + dòng của giao dịch gốc (đảo / trả hàng), RỒI mới gọi bên nhận.</summary>
    private static async Task SinkAsync(StockRequest request, int transactionId)
    {
        var tx = request.Tx(transactionId);
        var ids = request.Items(transactionId).Select(x => x.ProductId).ToList();
        if (tx.ReferentId is { } origin)
            ids.AddRange(request.Items(origin).Select(x => x.ProductId));
        await request.Sink.LockProductsAsync(ids, TimeSpan.FromSeconds(65), CancellationToken.None);
        await request.Sink.OnTransactionInsertedAsync(tx, request.Items(transactionId), CancellationToken.None);
    }

    private static List<int> LockedProducts(StockRequest request)
        => request.Journal.Where(x => x.StartsWith("product:", StringComparison.Ordinal)).Select(x => int.Parse(x.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture)).ToList();

    [Fact]
    public async Task KhongKhoaTruoc_BenNhanKhongTuKhoa_FailClosed_KhongGhi()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Beer, 2m, _rig.Main);
        var request = _rig.Request();

        await Assert.ThrowsAsync<InvalidOperationException>(() => request.Sink.OnTransactionInsertedAsync(request.Tx(tx), request.Items(tx), CancellationToken.None));

        Assert.Empty(LockedProducts(request));   // R-12-05-19: KHÔNG lấy khoá Product ngoài tập lệnh Folio đã giữ
        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task KhoaTruoc_TangDan_MotLan_BoSanPhamKhongTheoDoiChuaCoDong()
    {
        _rig.Movement(_rig.Untracked, _rig.Main, 1, 1m, referenceItemId: 900);   // đã tắt theo dõi nhưng có dòng tự sinh ⇒ vẫn khoá (dòng đảo theo dòng gốc)
        var request = _rig.Request();

        await request.Sink.LockProductsAsync([_rig.Peanut, _rig.Beer, _rig.Untracked, _rig.Beer], TimeSpan.FromSeconds(65), CancellationToken.None);
        await request.Sink.LockProductsAsync([_rig.Beer, _rig.Peanut], TimeSpan.FromSeconds(65), CancellationToken.None);

        var expected = new[] { _rig.Beer, _rig.Peanut, _rig.Untracked }.Order().ToList();
        Assert.Equal(expected, LockedProducts(request));
        Assert.DoesNotContain(_rig.OtherProduct, LockedProducts(request));
    }

    [Fact]
    public async Task KhoaTruoc_ChoQuaHan_ErrBusy()
    {
        var request = _rig.Request();
        request.Locks.TimeoutOnProduct = true;

        var error = await Assert.ThrowsAsync<FolioAbortException>(() => request.Sink.LockProductsAsync([_rig.Beer], TimeSpan.FromSeconds(65), CancellationToken.None));

        Assert.Equal(FolioRules.CodeErrBusy, error.Code);
    }

    private async Task<decimal> StockAsync(StockRequest request, int productId, int warehouseId)
        => (await request.Db.Set<StockMovement>().AsNoTracking().Where(x => x.ProductId == productId && x.WarehouseId == warehouseId).ToListAsync())
            .Sum(x => x.Type == EStockMovementType.Export ? -x.Quantity : x.Quantity);

    [Fact]
    public async Task Ban_SanPhamTheoDoiKho_GhiExport_TonGiam_VaPhatEV13KhiAm()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 1m);
        var tx = _rig.Transaction();
        var item = _rig.Item(tx, _rig.Beer, 3m, _rig.Bar);
        var request = _rig.Request();

        await SinkAsync(request, tx);

        var export = Rows(request).Single(x => x.ReferenceTransactionItemId == item);
        Assert.Equal(EStockMovementType.Export, export.Type);
        Assert.Equal(3m, export.Quantity);
        Assert.Equal(_rig.Bar, export.WarehouseId);
        Assert.Equal(StockRig.Today, export.Date);
        Assert.Equal(StockRig.ActorId, export.CreatedUser);
        Assert.Equal(-2m, await StockAsync(request, _rig.Beer, _rig.Bar));
        Assert.Equal(-2m, Assert.Single(request.Events.Events).Event.CurrentStock);
    }

    [Fact]
    public async Task Ban_DongChiTietKhongCoKho_GhiVaoKhoChinh()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Beer, 2m, null);
        var request = _rig.Request();

        await SinkAsync(request, tx);

        Assert.Equal(_rig.Main, Assert.Single(Rows(request)).WarehouseId);
    }

    [Fact]
    public async Task Ban_SanPhamKhongTheoDoiKho_BoQua_KhongLoi()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Untracked, 2m, _rig.Main);
        var request = _rig.Request();

        await SinkAsync(request, tx);

        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task GoiLai_CungGiaoDich_KhongGhiTrung()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Beer, 2m, _rig.Main);

        await SinkAsync(_rig.Request(), tx);
        await SinkAsync(_rig.Request(), tx);

        Assert.Equal(1, _rig.Movements());
    }

    [Fact]
    public async Task TraHangMotPhan_GiaoDichGocDaXuat_GhiImportVaoKhoDongAm()
    {
        var origin = _rig.Transaction();
        var sold = _rig.Item(origin, _rig.Beer, 5m, _rig.Bar);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 5m, referenceItemId: sold);
        var adjust = _rig.Transaction(referentId: origin, referentType: StockRules.ReferentEdit);
        var returned = _rig.Item(adjust, _rig.Beer, -2m, _rig.Bar);
        var request = _rig.Request();

        await SinkAsync(request, adjust);

        var import = Rows(request).Single(x => x.ReferenceTransactionItemId == returned);
        Assert.Equal(EStockMovementType.Import, import.Type);
        Assert.Equal(2m, import.Quantity);
        Assert.Equal(StockRules.PartialReturnNote(origin), import.Note);
        Assert.Equal(-3m, await StockAsync(request, _rig.Beer, _rig.Bar));
    }

    [Fact]
    public async Task TraHangMotPhan_GiaoDichGocChuaXuat_BoQua()
    {
        var origin = _rig.Transaction();
        _rig.Item(origin, _rig.Beer, 5m, _rig.Bar);   // bán lúc chưa bật kho ⇒ không có dòng Export gốc
        var adjust = _rig.Transaction(referentId: origin, referentType: StockRules.ReferentEdit);
        _rig.Item(adjust, _rig.Beer, -2m, _rig.Bar);
        var request = _rig.Request();

        await SinkAsync(request, adjust);

        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task DongAm_GiaoDichKhongPhaiEdit_BoQua()
    {
        var origin = _rig.Transaction();
        var sold = _rig.Item(origin, _rig.Beer, 5m, _rig.Bar);
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 5m, referenceItemId: sold);
        var replace = _rig.Transaction(referentId: origin, referentType: 3);
        _rig.Item(replace, _rig.Beer, -2m, _rig.Bar);
        var request = _rig.Request();

        await SinkAsync(request, replace);

        Assert.Single(Rows(request));   // chỉ dòng Export đã gieo
    }

    [Fact]
    public async Task Huy_GhiDongDoiUng_VaoChinhKhoGoc_TonVeNhuCu()
    {
        var origin = _rig.Transaction();
        var sold = _rig.Item(origin, _rig.Beer, 3m, _rig.Main);   // kho dòng chi tiết là Kho chính …
        _rig.Movement(_rig.Beer, _rig.Bar, 1, 3m, referenceItemId: sold);   // … nhưng dòng kho gốc ghi ở Bar ⇒ đối ứng PHẢI về Bar (R-12-05-10)
        var reversal = _rig.Transaction(referentId: origin, referentType: StockRules.ReferentCreateCancel);
        _rig.Item(reversal, _rig.Beer, -3m, _rig.Main);
        var request = _rig.Request();

        await SinkAsync(request, reversal);

        var counter = Rows(request).Single(x => x.Type == EStockMovementType.Import);
        Assert.Equal(sold, counter.ReferenceTransactionItemId);
        Assert.Equal(_rig.Bar, counter.WarehouseId);
        Assert.Equal(3m, counter.Quantity);
        Assert.Equal(StockRules.CancelNote(reversal), counter.Note);
        Assert.Equal(0m, await StockAsync(request, _rig.Beer, _rig.Bar));
        Assert.Equal(0m, await StockAsync(request, _rig.Beer, _rig.Main));
    }

    [Fact]
    public async Task Huy_DongChiTietChuaSinhDongKho_KhongGhi_TonKhongTangAo()
    {
        var origin = _rig.Transaction();
        _rig.Item(origin, _rig.Beer, 3m, _rig.Main);
        var reversal = _rig.Transaction(referentId: origin, referentType: StockRules.ReferentCreateCancel);
        var request = _rig.Request();

        await SinkAsync(request, reversal);

        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task Huy_GiaoDichTraHang_GhiExportDoiUng()
    {
        var adjust = _rig.Transaction(referentId: 999, referentType: StockRules.ReferentEdit);
        var returned = _rig.Item(adjust, _rig.Beer, -2m, _rig.Bar);
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 2m, referenceItemId: returned);
        var reversal = _rig.Transaction(referentId: adjust, referentType: StockRules.ReferentCreateCancel);
        var request = _rig.Request();

        await SinkAsync(request, reversal);

        var counter = Rows(request).Single(x => x.Type == EStockMovementType.Export);
        Assert.Equal(returned, counter.ReferenceTransactionItemId);
        Assert.Equal(2m, counter.Quantity);
    }

    [Fact]
    public async Task NgayGiaoDichKhacNgayHeThong_ErrDay_LamHongGiaoDichTien()
    {
        var tx = _rig.Transaction(date: StockRig.Today.AddDays(-1));
        _rig.Item(tx, _rig.Beer, 2m, _rig.Main);
        var request = _rig.Request();

        var error = await Assert.ThrowsAsync<FolioAbortException>(() => SinkAsync(request, tx));

        Assert.Equal(FolioRules.CodeErrDay, error.Code);
        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task SanPhamKhachSanKhac_HotelMismatch_LamHongGiaoDichTien()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.OtherProduct, 2m, _rig.Main);
        var request = _rig.Request();

        var error = await Assert.ThrowsAsync<FolioAbortException>(() => SinkAsync(request, tx));

        Assert.Equal(StockRules.CodeHotelMismatch, error.Code);
        Assert.Empty(Rows(request));
    }

    [Fact]
    public async Task KhoKhachSanKhac_HotelMismatch_LamHongGiaoDichTien()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Beer, 2m, _rig.OtherWarehouse);
        var request = _rig.Request();

        var error = await Assert.ThrowsAsync<FolioAbortException>(() => SinkAsync(request, tx));

        Assert.Equal(StockRules.CodeHotelMismatch, error.Code);
    }

    [Fact]
    public async Task NhieuDong_KhoaSanPhamTheoThuTuProductIdTang()
    {
        var tx = _rig.Transaction();
        _rig.Item(tx, _rig.Peanut, 1m, _rig.Main);
        _rig.Item(tx, _rig.Beer, 1m, _rig.Main);
        var request = _rig.Request();

        await SinkAsync(request, tx);

        var locked = request.Journal.Where(x => x.StartsWith("product:", StringComparison.Ordinal)).Select(x => int.Parse(x.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture)).ToList();
        Assert.Equal(locked.Order().ToList(), locked);
        Assert.Equal(2, locked.Count);
    }
}
