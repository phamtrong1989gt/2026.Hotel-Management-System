using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// ĐIỂM NỐI Folio → Kho (A-118 DEV CHỐT 2) chạy bằng <see cref="FolioService"/> THẬT (giàn <see cref="FolioRig"/>) có tiêm <see cref="StockFolioSink"/>: ghi dịch vụ bán sản phẩm theo dõi kho ⇒ dòng Export trong CÙNG giao dịch;
/// huỷ ⇒ dòng Import đối ứng; bên nhận lỗi ⇒ giao dịch tiền KHÔNG được ghi; Replace / Adjust qua Folio thật; khoá Product do FOLIO lấy TRƯỚC (hợp sản phẩm, Id tăng dần, một lần, sau khoá Transaction — R-12-05-16 / 19).
/// Đột biến: bỏ lời gọi trong <c>FolioService.InsertAsync</c> / bỏ <c>LockStockProductsAsync</c> / bên nhận tự khoá thêm ⇒ đỏ.
/// </summary>
public sealed class StockFolioWiringTests : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly FolioRig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private readonly int _service;
    private readonly int _product;
    private readonly int _product2;
    private readonly int _main;

    public StockFolioWiringTests()
    {
        _service = _rig.SeedService(_rig.RevenueType, "MINIBAR", "Minibar", billItems: true);
        _product = _rig.Base.SeedRaw("Product", ("HotelId", 1), ("Code", "COCA"), ("Name", "Coca"), ("UnitId", 0), ("Price", "10000.0"), ("ImportPrice", "0.0"), ("UseWarehouse", 1), ("Status", 1),
            ("CreatedDate", Stamp), ("CreatedUser", 0));
        _rig.Base.SeedRaw("ProductsService", ("ProductId", _product), ("ServiceId", _service));
        _product2 = _rig.Base.SeedRaw("Product", ("HotelId", 1), ("Code", "PEPSI"), ("Name", "Pepsi"), ("UnitId", 0), ("Price", "12000.0"), ("ImportPrice", "0.0"), ("UseWarehouse", 1), ("Status", 1),
            ("CreatedDate", Stamp), ("CreatedUser", 0));
        _rig.Base.SeedRaw("ProductsService", ("ProductId", _product2), ("ServiceId", _service));
        _main = _rig.Base.SeedRaw("Warehouse", ("HotelId", 1), ("Code", "KHO_CHINH"), ("Name", "Kho chính"), ("IsActive", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        _rig.Dispose();
    }

    /// <summary>Dựng FolioService như <c>FolioRig.Request</c> nhưng THÊM bên nhận kho (tham số tuỳ chọn cuối).</summary>
    private (FolioService Folio, ProbeOperationalContext Db, List<string> Journal) Build(bool withSink = true, bool failingWarehouse = false)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(_rig.Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(StockRig.Dept1), _rig.Base.Users, _rig.Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(StockRig.Dept1) { UserId = FolioRig.Owner };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        IUserMappingService users = new NoOpUserMappingService();
        var response = new ResponseService(PTCoreMapping.CreateMapper(new PmsMappingProfile()), users);
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var rooms = new ReservationRoomRepository(db, _cache, hotel);
        var timeSystem = new TimeSystemRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(timeSystem, hotel);
        var balance = new FolioBalanceView(transactions, reservations, rooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var gate = new FolioCheckoutGate(transactions, rooms, balance, new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel));
        var items = new TransactionItemRepository(db, _cache, hotel);
        var warehouses = new WarehouseRepository(db, _cache, hotel);
        IFolioStockSink? sink = withSink
            ? new StockFolioSink(new ListLogger<StockFolioSink>(), new StockMovementRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), warehouses, items,
                timeView, new FakeStockRowLock(timeSystem, journal, InTransaction), new RecordingStockPublisher(InTransaction, () => 0))
            : null;
        if (failingWarehouse)
            _rig.Base.Execute($"UPDATE \"Warehouse\" SET HotelId = 2 WHERE Id = {_main.ToString(CultureInfo.InvariantCulture)}");
        var folio = new FolioService(
            new ListLogger<FolioService>(), transactions, items, new FolioPageInfoRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), new FakeFolioRowLock(journal, InTransaction, FolioRig.Today),
            reservations, rooms, new RoomRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel), new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel),
            new ProductRepository(db, _cache, hotel), new ProductsServiceRepository(db, _cache), warehouses, new PartnerRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel, timeView, logService, response, user, transaction, users, balance, gate, sink);
        return (folio, db, journal);
    }

    private PostFolioServiceCommand Sale(string requestId, decimal quantity) => _rig.Service(_service, 0m, requestId, products: [new FolioProductLine { ProductId = _product, Quantity = quantity }]);

    private long Count(string sql) => _rig.Base.Count(sql);

    /// <summary>Các sản phẩm bị khoá theo thứ tự (nhật ký khoá giả dùng chung với khoá Folio).</summary>
    private static List<int> ProductLocks(List<string> journal)
        => journal.Where(x => x.StartsWith("product:", StringComparison.Ordinal)).Select(x => int.Parse(x.Split(':')[1], CultureInfo.InvariantCulture)).ToList();

    /// <summary>Khoá Product nằm SAU mọi khoá của Folio (TimeSystem → Reservation → Shift → Transaction) và liền một khối.</summary>
    private static void AssertProductsAfterFolioLocks(List<string> journal)
    {
        var firstProduct = journal.FindIndex(x => x.StartsWith("product:", StringComparison.Ordinal));
        var lastFolio = journal.FindLastIndex(x => !x.StartsWith("product:", StringComparison.Ordinal));
        Assert.True(firstProduct > lastFolio, string.Join(" | ", journal));
    }

    [Fact]
    public async Task HaiLenhCheoTapSanPham_KhoaProductTangDan_CungTap_MotLan_SauKhoaFolio()
    {
        var (first, _, journal1) = Build();
        var a = await first.PostService(_rig.Service(_service, 0m, "x-1", products: [new FolioProductLine { ProductId = _product2, Quantity = 1m }, new FolioProductLine { ProductId = _product, Quantity = 1m }]));
        var (second, _, journal2) = Build();
        var b = await second.PostService(_rig.Service(_service, 0m, "x-2", products: [new FolioProductLine { ProductId = _product, Quantity = 1m }, new FolioProductLine { ProductId = _product2, Quantity = 1m }]));

        Assert.True(a.Status, a.Message);
        Assert.True(b.Status, b.Message);
        var expected = new[] { _product, _product2 }.Order().ToList();
        Assert.Equal(expected, ProductLocks(journal1));
        Assert.Equal(expected, ProductLocks(journal2));
        AssertProductsAfterFolioLocks(journal1);
        AssertProductsAfterFolioLocks(journal2);
        Assert.Equal(4, Count("SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 1"));
    }

    [Fact]
    public async Task ThayThe_P5SangP3_KhoaHopMotLan_TangDan_SoGiuCaDongDaoVaDongMoi()
    {
        var (folio, _, _) = Build();
        var sale = await folio.PostService(_rig.Service(_service, 0m, "s-1", products: [new FolioProductLine { ProductId = _product2, Quantity = 2m }]));
        Assert.True(sale.Status, sale.Message);
        var (replaceFolio, _, journal) = Build();
        var command = _rig.ReplaceService(sale.Data.TransactionIds[0], "r-1", _service);
        command.Products = [new FolioProductLine { ProductId = _product, Quantity = 3m }];

        var replaced = await replaceFolio.ReplaceTransaction(command);

        Assert.True(replaced.Status, replaced.Message);
        Assert.Equal(new[] { _product, _product2 }.Order().ToList(), ProductLocks(journal));   // {P3, P5} một lần, tăng dần
        AssertProductsAfterFolioLocks(journal);
        Assert.Contains(journal, x => x.StartsWith("transactions:", StringComparison.Ordinal));
        // Sổ giữ CẢ dòng đảo (Import P5) và dòng mới (Export P3) — không gộp chênh lệch (R-12-05-19)
        Assert.Equal(1, Count($"SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 1 AND ProductId = {_product2}"));
        Assert.Equal(1, Count($"SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 0 AND ProductId = {_product2} AND CAST(Quantity AS REAL) = 2"));
        Assert.Equal(1, Count($"SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 1 AND ProductId = {_product} AND CAST(Quantity AS REAL) = 3"));
        Assert.True(Count($"SELECT MAX(Id) FROM \"StockMovement\" WHERE ProductId = {_product2}") < Count($"SELECT MAX(Id) FROM \"StockMovement\" WHERE ProductId = {_product}"), "Import ghi trước Export");
    }

    [Fact]
    public async Task DieuChinhTraHangMotPhan_QuaFolioThat_GhiImport_SauKhoaTransaction()
    {
        var (folio, _, _) = Build();
        var sale = await folio.PostService(Sale("s-1", 2m));
        Assert.True(sale.Status, sale.Message);
        var (adjustFolio, _, journal) = Build();
        var command = new AdjustFolioPartialCommand
        {
            ReservationId = _rig.Reservation, TransactionIds = [sale.Data.TransactionIds[0]], Mode = "products", Reason = "Khách trả lại", ExpectedDate = FolioRig.Today, RequestId = "adj-1",
            Products = [new FolioProductLine { ProductId = _product, Quantity = 1m }],
        };

        var adjusted = await adjustFolio.AdjustPartial(command);

        Assert.True(adjusted.Status, adjusted.Message);
        var returnedItem = Count("SELECT MAX(Id) FROM \"TransactionItem\"");
        Assert.Equal(1, Count($"SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 0 AND CAST(Quantity AS REAL) = 1 AND ReferenceTransactionItemId = {returnedItem}"));
        Assert.Equal([_product], ProductLocks(journal));
        AssertProductsAfterFolioLocks(journal);
    }

    [Fact]
    public async Task BanSanPham_QuaFolioThat_GhiExportCungGiaoDich()
    {
        var (folio, _, _) = Build();

        var result = await folio.PostService(Sale("s-1", 2m));

        Assert.True(result.Status, result.Message);
        var itemId = Count("SELECT MAX(Id) FROM \"TransactionItem\"");
        Assert.Equal(1, Count($"SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 1 AND CAST(Quantity AS REAL) = 2 AND ReferenceTransactionItemId = {itemId} AND WarehouseId = {_main}"));
    }

    [Fact]
    public async Task HuyGiaoDichBan_QuaFolioThat_GhiImportDoiUng_TonVeKhong()
    {
        var (folio, _, _) = Build();
        var sale = await folio.PostService(Sale("s-1", 2m));
        Assert.True(sale.Status, sale.Message);

        var cancel = await folio.CancelTransaction(_rig.Cancel("c-1", "Ghi nhầm", sale.Data.TransactionIds[0]));

        Assert.True(cancel.Status, cancel.Message);
        Assert.Equal(1, Count("SELECT COUNT(*) FROM \"StockMovement\" WHERE Type = 0"));
        Assert.Equal(0, Count("SELECT CAST(SUM(CASE WHEN Type = 1 THEN -Quantity ELSE Quantity END) AS INTEGER) FROM \"StockMovement\""));
    }

    [Fact]
    public async Task BenNhanLoi_GiaoDichTienKhongDuocGhi()
    {
        var (folio, _, _) = Build(failingWarehouse: true);   // Kho chính không còn thuộc khách sạn ⇒ bên nhận ném

        var result = await folio.PostService(Sale("s-1", 2m));

        Assert.False(result.Status);
        Assert.Equal(0, Count("SELECT COUNT(*) FROM \"Transaction\" WHERE ServiceId = " + _service.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(0, Count("SELECT COUNT(*) FROM \"StockMovement\""));
    }

    [Fact]
    public async Task KhongTiemBenNhan_FolioGhiBinhThuong_KhongCoDongKho()
    {
        var (folio, _, _) = Build(withSink: false);

        var result = await folio.PostService(Sale("s-1", 2m));

        Assert.True(result.Status, result.Message);
        Assert.Equal(0, Count("SELECT COUNT(*) FROM \"StockMovement\""));
    }
}
