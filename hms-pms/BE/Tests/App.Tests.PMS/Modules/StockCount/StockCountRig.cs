using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Stock;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;
using StockCountEntity = App.Modules.PMS.Domain.StockCount;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// Giàn test của module Kiểm kê (#39): dựng trên <see cref="StockRig"/> của #38 (SQLite trong bộ nhớ, hai khách sạn, sản phẩm theo dõi / không theo dõi / đã ngừng, ba kho, ngày hệ thống 21/11/2026 ở khách sạn 1)
/// + hai sản phẩm có GIÁ (để thử ngưỡng CF-21). Dịch vụ dựng bằng repository THẬT; khoá hàng giả (<see cref="FakeStockRowLock"/> của #40 + <see cref="FakeStockCountRowLock"/>) ghi CHUNG một sổ thứ tự khoá.
/// </summary>
public sealed class StockCountRig : IDisposable
{
    public const int Creator = StockRig.ActorId;

    public const int SecondPerson = 8;

    public const int ThirdPerson = 9;

    public const string TodayText = StockRig.TodayText;

    private const string Stamp = "2026-11-21 08:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public StockCountRig()
    {
        Stock = new StockRig();
        Coke = Stock.Base.SeedRaw("Product",
            ("HotelId", 1), ("Code", "COCA"), ("Name", "Coca 330ml"), ("UnitId", Stock.Can), ("Price", "15000.0"), ("ImportPrice", "0.0"),
            ("UseWarehouse", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Water = Stock.Base.SeedRaw("Product",
            ("HotelId", 1), ("Code", "NUOC"), ("Name", "Nước suối"), ("UnitId", Stock.Can), ("Price", "5000.0"), ("ImportPrice", "0.0"),
            ("UseWarehouse", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
    }

    public StockRig Stock { get; }

    /// <summary>Sản phẩm giá 15.000 đ.</summary>
    public int Coke { get; }

    /// <summary>Sản phẩm giá 5.000 đ.</summary>
    public int Water { get; }

    /// <summary>Dựng một «request» của người dùng <paramref name="userId"/> ở khách sạn theo đơn vị <paramref name="departmentId"/>.</summary>
    public StockCountRequest Request(int userId = Creator, int departmentId = StockRig.Dept1)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Stock.Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Stock.Base.Users, Stock.Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var serviceLog = new ListLogger<StockCountService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var timeSystem = new TimeSystemRepository(db, _cache, hotel);
        var locks = new FakeStockRowLock(timeSystem, journal, InTransaction);
        var counts = new StockCountRepository(db, _cache, hotel);
        var countLock = new FakeStockCountRowLock(counts, journal, InTransaction);
        var service = new StockCountService(
            serviceLog, counts, new StockCountLineRepository(db, _cache, hotel), countLock, locks, new StockMovementRepository(db, _cache, hotel),
            new StockSettingRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new WarehouseRepository(db, _cache, hotel), new UnitRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), hotel, new TimeSystemView(timeSystem, hotel), new CommandRequestRepository(db, _cache, hotel), logService, user, transaction, new NoOpUserMappingService());
        return new StockCountRequest(db, service, locks, countLock, transaction, journal, serviceLog);
    }

    /// <summary>Gieo một phiếu (cột theo CK của DDL: Chờ duyệt / Từ chối cần Submitted*; Từ chối cần Resolved*).</summary>
    public int Count(EStockCountStatus status = EStockCountStatus.Draft, int? warehouseId = null, DateTime? countDate = null, int createdUser = Creator, int? submittedUser = null, decimal? threshold = null, int hotelId = 1, string? updated = null)
    {
        var pending = status is EStockCountStatus.PendingApproval or EStockCountStatus.Rejected;
        return Stock.Base.SeedRaw("StockCount",
            ("HotelId", hotelId), ("WarehouseId", warehouseId ?? (hotelId == 1 ? Stock.Main : Stock.OtherWarehouse)), ("Status", (int)status), ("CountDate", StockRig.Text(countDate ?? StockRig.Today)),
            ("Reason", "Kiểm kê cuối tháng"), ("SubmittedUser", pending ? submittedUser ?? createdUser : null), ("SubmittedDate", pending ? Stamp : null),
            ("ThresholdAtSubmit", pending ? Number(threshold ?? 0m) : null), ("CreatedDate", Stamp), ("CreatedUser", createdUser), ("UpdatedDate", updated), ("UpdatedUser", null));
    }

    /// <summary>Gieo một dòng phiếu.</summary>
    public int Line(int countId, int productId, decimal expected, decimal? counted, decimal unitPrice = 0m, EStockCountLineResult result = EStockCountLineResult.NotPosted, int hotelId = 1, decimal? stockAtPosting = null, decimal? difference = null)
        => Stock.Base.SeedRaw("StockCountLine",
            ("StockCountId", countId), ("HotelId", hotelId), ("ProductId", productId), ("ExpectedStock", Number(expected)), ("CountedQuantity", counted is { } c ? Number(c) : null),
            ("UnitPrice", Number(unitPrice)), ("Result", (int)result), ("StockAtPosting", stockAtPosting is { } s ? Number(s) : null), ("Difference", difference is { } d ? Number(d) : null), ("CreatedDate", Stamp), ("CreatedUser", Creator));

    /// <summary>Đặt CF-21 của khách sạn 1 (một dòng StockSetting).</summary>
    public void Threshold(decimal? value)
        => Stock.Base.SeedRaw("StockSetting", ("HotelId", 1), ("CountApprovalThreshold", value is { } v ? Number(v) : null), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Đọc lại một phiếu (ngoài mọi DbContext của dịch vụ).</summary>
    public StockCountEntity? Read(int id)
    {
        using var db = Fresh();
        return db.Set<StockCountEntity>().IgnoreQueryFilters().AsNoTracking().SingleOrDefault(x => x.Id == id);
    }

    /// <summary>Đọc lại các dòng của một phiếu.</summary>
    public List<StockCountLine> Lines(int countId)
    {
        using var db = Fresh();
        return db.Set<StockCountLine>().IgnoreQueryFilters().AsNoTracking().Where(x => x.StockCountId == countId).OrderBy(x => x.Id).ToList();
    }

    /// <summary>Các dòng sổ Điều chỉnh (Type 2) đã ghi.</summary>
    public List<StockMovement> Adjustments()
    {
        using var db = Fresh();
        return db.Set<StockMovement>().IgnoreQueryFilters().AsNoTracking().Where(x => x.Type == EStockMovementType.Adjustment).OrderBy(x => x.Id).ToList();
    }

    /// <summary>Nội dung các dòng nhật ký.</summary>
    public List<string> LogActions()
    {
        using var command = Stock.Base.Connection.CreateCommand();
        command.CommandText = "SELECT \"Action\" FROM \"Log\" ORDER BY \"Id\"";
        using var reader = command.ExecuteReader();
        var list = new List<string>();
        while (reader.Read())
            list.Add(reader.GetString(0));
        return list;
    }

    /// <summary>Lệnh Ghi phiếu theo phiếu đã đọc lại.</summary>
    public PostStockCountCommand Post(int id, string requestId = "post-1", string? expectedDate = TodayText)
    {
        var row = Read(id)!;
        return new PostStockCountCommand { Id = id, ExpectedStatus = row.Status, ExpectedUpdatedDate = row.UpdatedDate, ExpectedDate = expectedDate, RequestId = requestId };
    }

    /// <summary>Lệnh Duyệt theo phiếu đã đọc lại.</summary>
    public ApproveStockCountCommand Approve(int id, string requestId = "approve-1", string? note = "Đã kiểm tra lại")
    {
        var row = Read(id)!;
        return new ApproveStockCountCommand { Id = id, ExpectedStatus = row.Status, ExpectedUpdatedDate = row.UpdatedDate, ExpectedDate = TodayText, RequestId = requestId, Note = note };
    }

    /// <summary>Lệnh Từ chối theo phiếu đã đọc lại.</summary>
    public RejectStockCountCommand Reject(int id, string requestId = "reject-1", string? note = "Đếm sai, đếm lại")
    {
        var row = Read(id)!;
        return new RejectStockCountCommand { Id = id, ExpectedStatus = row.Status, ExpectedUpdatedDate = row.UpdatedDate, ExpectedDate = TodayText, RequestId = requestId, Note = note };
    }

    /// <summary>Lệnh so sánh-rồi-ghi theo phiếu đã đọc lại.</summary>
    public T State<T>(int id, string requestId) where T : StockCountStateCommand, new()
    {
        var row = Read(id)!;
        return new T { Id = id, ExpectedStatus = row.Status, ExpectedUpdatedDate = row.UpdatedDate, RequestId = requestId };
    }

    public static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private ProbeOperationalContext Fresh() => new(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Stock.Base.Connection).Options);

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Stock.Dispose();
    }
}
