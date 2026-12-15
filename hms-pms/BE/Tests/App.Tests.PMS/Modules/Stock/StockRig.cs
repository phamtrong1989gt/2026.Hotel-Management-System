using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// Giàn test của module Kho (#38): SQLite trong bộ nhớ (lược đồ dựng từ model EF), hai khách sạn (đơn vị 1 / 2), sản phẩm theo dõi kho + không theo dõi + đã ngừng, ba kho (chính · bar · đã ngừng),
/// ngày hệ thống 21/11/2026 ở khách sạn 1. Dịch vụ / bên nhận K59 / bộ thu vướng dựng bằng repository THẬT; khoá hàng giả (<see cref="FakeStockRowLock"/> của #40) ghi nhật ký thứ tự khoá.
/// </summary>
public sealed class StockRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;

    public const int Dept2 = RoomServiceRig.Dept2;

    public const int ActorId = RoomServiceRig.ActorId;

    public static readonly DateTime Today = new(2026, 11, 21);

    public const string TodayText = "2026-11-21";

    public const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public StockRig()
    {
        Base = new RoomServiceRig();
        SeedHotel(1, Dept1);
        SeedHotel(2, Dept2);
        Can = SeedUnit(1, "LON", "lon");
        Beer = SeedProduct(1, "BIA333", "Bia 333 lon", Can, minimum: 5m, maximum: 50m);
        Peanut = SeedProduct(1, "LAC01", "Lạc rang", Can);
        Untracked = SeedProduct(1, "KHAN", "Khăn lạnh", Can, tracked: false);
        Stopped = SeedProduct(1, "CU01", "Hàng cũ", Can, active: false);
        Main = SeedWarehouse(1, "KHO_CHINH", "Kho chính");
        Bar = SeedWarehouse(1, "BAR", "Quầy bar");
        Closed = SeedWarehouse(1, "CU", "Kho cũ", active: false);
        OtherUnit = SeedUnit(2, "LON", "lon");
        OtherProduct = SeedProduct(2, "BIA333", "Bia khách sạn 2", OtherUnit);
        OtherWarehouse = SeedWarehouse(2, "KHO_CHINH", "Kho khách sạn 2");
        SeedSystemDate(1, Today);
    }

    public RoomServiceRig Base { get; }

    public int Can { get; }

    public int Beer { get; }

    public int Peanut { get; }

    public int Untracked { get; }

    public int Stopped { get; }

    public int Main { get; }

    public int Bar { get; }

    public int Closed { get; }

    public int OtherUnit { get; }

    public int OtherProduct { get; }

    public int OtherWarehouse { get; }

    /// <summary>Dựng một «request» của khách sạn theo đơn vị <paramref name="departmentId"/>: dịch vụ kho, bên nhận K59, bộ thu vướng, khoá giả, bộ phát sự kiện ghi nhận.</summary>
    public StockRequest Request(int departmentId = Dept1, Dictionary<int, string>? names = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var serviceLog = new ListLogger<StockService>();
        var receiptLog = new ListLogger<StockReceiptService>();
        IUserMappingService mapping = names is null ? new NoOpUserMappingService() : new NamedStockUserMappingService(names);
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var timeSystem = new TimeSystemRepository(db, _cache, hotel);
        var locks = new FakeStockRowLock(timeSystem, journal, InTransaction);
        var movements = new StockMovementRepository(db, _cache, hotel);
        var events = new RecordingStockPublisher(InTransaction, () => db.Set<App.Modules.PMS.Domain.StockMovement>().AsNoTracking().LongCount());
        var products = new ProductRepository(db, _cache, hotel);
        var warehouses = new WarehouseRepository(db, _cache, hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var items = new TransactionItemRepository(db, _cache, hotel);
        var hotels = new HotelRepository(db, _cache);
        var timeView = new TimeSystemView(timeSystem, hotel);
        var collector = new StockIntegrityCollector(movements, new StockCountRepository(db, _cache, hotel), products, warehouses, transactions, items);

        var units = new UnitRepository(db, _cache, hotel);
        var service = new StockService(
            serviceLog, movements, products, warehouses, units, transactions, items, new ServiceRepository(db, _cache, hotel),
            new NightAuditLogRepository(db, _cache, hotel), timeView, mapping, collector, new StockCountLineRepository(db, _cache, hotel));
        var receipts = new StockReceiptService(
            receiptLog, new StockReceiptRepository(db, _cache, hotel), locks, movements, products, warehouses, units, hotels, hotel, timeView,
            new CommandRequestRepository(db, _cache, hotel), events, logService, user, transaction, mapping);
        var sink = new StockFolioSink(new ListLogger<StockFolioSink>(), movements, products, warehouses, items, timeView, locks, events);
        return new StockRequest(db, hotel, service, receipts, sink, collector, locks, events, transaction, journal, serviceLog, receiptLog);
    }

    /// <summary>Lệnh lập phiếu nhập: kho chính + ngày hệ thống + RequestId mặc định; <paramref name="lines"/> trống = một dòng Bia 10 lon.</summary>
    public CreateStockReceiptCommand Receipt(int? warehouseId = -1, string requestId = "req-1", string? expected = TodayText, string? supplier = null, string? note = null, params (int? ProductId, decimal? Quantity)[] lines) => new()
    {
        WarehouseId = warehouseId == -1 ? Main : warehouseId, SupplierName = supplier, Note = note, ExpectedDate = expected, RequestId = requestId,
        Lines = (lines.Length == 0 ? [(Beer, 10m)] : lines).Select(x => new StockReceiptLineItem { ProductId = x.ProductId, Quantity = x.Quantity }).ToList(),
    };

    /// <summary>Lệnh huỷ phiếu.</summary>
    public CancelStockReceiptCommand CancelReceipt(int? id, string? reason = "Nhập nhầm", string requestId = "cancel-1") => new() { Id = id, Reason = reason, RequestId = requestId };

    public int Movement(int productId, int warehouseId, int type, decimal quantity, DateTime? date = null, int hotelId = 1, int? referenceItemId = null, string createdDate = Stamp, int createdUser = 0, int? transferId = null, int? receiptId = null)
        => Base.SeedRaw("StockMovement",
            ("HotelId", hotelId), ("ProductId", productId), ("WarehouseId", warehouseId), ("Type", type), ("Quantity", Number(quantity)),
            ("Date", Text(date ?? Today)), ("ReferenceTransactionItemId", referenceItemId), ("TransferId", transferId), ("StockReceiptId", receiptId), ("Note", type == 2 ? "điều chỉnh" : null), ("CreatedDate", createdDate), ("CreatedUser", createdUser));

    /// <summary>Gieo một giao dịch (bán sản phẩm) — chỉ các cột bộ nhận / kiểm đọc; cột NOT NULL khác lấy mặc định của giàn.</summary>
    public int Transaction(int hotelId = 1, DateTime? date = null, int page = 1, int? referentId = null, byte? referentType = null, int serviceId = 0, int createdUser = ActorId)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", 0), ("ServiceId", serviceId), ("ServiceName", "Bán nước"), ("Page", page), ("ReferentId", referentId), ("ReferentType", referentType),
            ("IsDiscountTrans", 0), ("Nature", 0), ("IsCash", 0), ("BillType", 1), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("DiscountRate", "0.0"), ("DiscountPrice", "0.0"), ("TotalDiscount", "0.0"),
            ("TotalFirstTax", "0.0"), ("TotalService", "0.0"), ("TotalTax", "0.0"), ("IsNET", 0), ("PostMode", 0), ("HasRealCash", 1),
            ("Price", "0.0"), ("Quantity", "1.0"), ("Total", "0.0"), ("DateSystem", Text(date ?? Today)), ("CreatedDate", Stamp), ("CreatedUser", createdUser));

    public int Item(int transactionId, int productId, decimal quantity, int? warehouseId, int hotelId = 1)
        => Base.SeedRaw("TransactionItem", ("HotelId", hotelId), ("TransactionId", transactionId), ("ProductId", productId), ("ProductName", "sp"), ("WarehouseId", warehouseId),
            ("Quantity", Number(quantity)), ("Price", "0.0"), ("Total", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", ActorId));

    public int SeedUnit(int hotelId, string code, string name)
        => Base.SeedRaw("Unit", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    public int SeedProduct(int hotelId, string code, string name, int unitId, bool tracked = true, bool active = true, decimal? minimum = null, decimal? maximum = null)
        => Base.SeedRaw("Product",
            ("HotelId", hotelId), ("Code", code), ("Name", name), ("UnitId", unitId), ("Price", "0.0"), ("ImportPrice", "0.0"),
            ("MinimumInventory", minimum is { } min ? Number(min) : null), ("MaximumInventory", maximum is { } max ? Number(max) : null),
            ("UseWarehouse", tracked ? 1 : 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", null), ("UpdatedUser", null));

    public int SeedWarehouse(int hotelId, string code, string name, bool active = true)
        => Base.SeedRaw("Warehouse",
            ("HotelId", hotelId), ("Code", code), ("Name", name), ("IsActive", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", null), ("UpdatedUser", null));

    public void SeedSystemDate(int hotelId, DateTime day) => Base.SeedRaw("TimeSystem", ("HotelId", hotelId), ("Date", Text(day)));

    public long Movements() => Base.Count("SELECT COUNT(*) FROM \"StockMovement\"");

    public long Requests() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private void SeedHotel(int id, int departmentId)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        db.Set<HotelEntity>().Add(new HotelEntity { Id = id, Code = "H" + id, Name = "Khách sạn " + id, DepartmentMappingId = departmentId, CreatedDate = Today });
        db.SaveChanges();
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
