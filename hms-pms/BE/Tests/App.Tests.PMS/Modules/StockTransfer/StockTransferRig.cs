using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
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

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// Giàn test HÀNH VI của module Chuyển kho (#40): dùng lại SQLite in-memory dựng bằng đúng model EF thật của <see cref="RoomServiceRig"/> (hai khách sạn). Gieo sẵn: khách sạn 1 và 2, đơn vị, sản phẩm theo dõi kho
/// (<see cref="Beer"/>), kho chính / quầy bar / kho đã ngừng của khách sạn 1, một kho + sản phẩm của khách sạn 2, ngày hệ thống <see cref="Today"/> cho khách sạn 1. MỖI <see cref="Request"/> một DbContext riêng như một yêu cầu thật.
/// </summary>
public sealed class StockTransferRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    /// <summary>Ngày hệ thống của khách sạn 1.</summary>
    public static readonly DateTime Today = new(2026, 11, 21);

    /// <summary>Chữ của ngày hệ thống ở lệnh.</summary>
    public const string TodayText = "2026-11-21";

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu + dữ liệu nền. Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public StockTransferRig()
    {
        Base = new RoomServiceRig();
        SeedHotel(1, Dept1, gateRunTimeoutSeconds: null);
        SeedHotel(2, Dept2, gateRunTimeoutSeconds: null);
        Bottle = SeedUnit(1, "CHAI", "chai");
        Beer = SeedProduct(1, "BIA333", "Bia 333 lon", Bottle);
        Main = SeedWarehouse(1, "KHO_CHINH", "Kho chính");
        Bar = SeedWarehouse(1, "BAR", "Quầy bar");
        Closed = SeedWarehouse(1, "CU", "Kho cũ", active: false);
        OtherUnit = SeedUnit(2, "CHAI", "chai");
        OtherProduct = SeedProduct(2, "BIA333", "Bia khách sạn 2", OtherUnit);
        OtherWarehouse = SeedWarehouse(2, "KHO_CHINH", "Kho khách sạn 2");
        SeedSystemDate(1, Today);
    }

    /// <summary>Giàn dữ liệu nền dùng chung (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>Đơn vị tính của khách sạn 1.</summary>
    public int Bottle { get; }

    /// <summary>Sản phẩm theo dõi kho của khách sạn 1.</summary>
    public int Beer { get; }

    /// <summary>Kho chính của khách sạn 1.</summary>
    public int Main { get; }

    /// <summary>Quầy bar của khách sạn 1.</summary>
    public int Bar { get; }

    /// <summary>Kho đã Ngừng sử dụng của khách sạn 1.</summary>
    public int Closed { get; }

    /// <summary>Đơn vị tính của khách sạn 2.</summary>
    public int OtherUnit { get; }

    /// <summary>Sản phẩm của khách sạn 2.</summary>
    public int OtherProduct { get; }

    /// <summary>Kho của khách sạn 2.</summary>
    public int OtherWarehouse { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/> với dịch vụ chuyển kho. Tham số: <paramref name="departmentId"/> — đơn vị của vai trò.
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="userNames">Giả đọc tên người dùng của dịch vụ; trống = không gắn tên.</param>
    /// <returns>Gói yêu cầu.</returns>
    public StockTransferRequest Request(int departmentId = Dept1, IUserMappingService? userNames = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<StockTransferService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var timeSystem = new TimeSystemRepository(db, _cache, hotel);
        var locks = new FakeStockRowLock(timeSystem, journal, InTransaction);
        var movements = new StockMovementRepository(db, _cache, hotel);
        var events = new RecordingStockPublisher(InTransaction, () => db.Set<App.Modules.PMS.Domain.StockMovement>().AsNoTracking().LongCount());

        var service = new StockTransferService(
            serviceLog, new StockTransferRepository(db, _cache, hotel), locks, movements,
            new ProductRepository(db, _cache, hotel), new WarehouseRepository(db, _cache, hotel), new UnitRepository(db, _cache, hotel), new HotelRepository(db, _cache),
            hotel, new TimeSystemView(timeSystem, hotel), new CommandRequestRepository(db, _cache, hotel), events,
            logService, response, user, transaction, userNames ?? new NoOpUserMappingService());
        return new StockTransferRequest(db, hotel, service, locks, events, transaction, journal, serviceLog);
    }

    /// <summary>Hàm làm gì: lệnh chuyển kho hợp lệ mặc định (Kho chính → Quầy bar, ngày hệ thống). Tham số: số lượng, tồn đã hiện, mã yêu cầu. Trả về: lệnh.</summary>
    /// <param name="quantity">Số lượng.</param>
    /// <param name="expectedStock">Tồn kho nguồn đã hiện.</param>
    /// <param name="requestId">Mã yêu cầu.</param>
    /// <returns>Lệnh.</returns>
    public CreateStockTransferCommand Command(decimal? quantity = 10m, decimal? expectedStock = 24m, string requestId = "req-1") => new()
    {
        ProductId = Beer, FromWarehouseId = Main, ToWarehouseId = Bar, Quantity = quantity, ExpectedDate = TodayText, ExpectedStock = expectedStock, RequestId = requestId,
    };

    /// <summary>Hàm làm gì: gieo một dòng sổ kho. Tham số: sản phẩm, kho, loại (0 Nhập · 1 Xuất · 2 Điều chỉnh), số lượng dạng chữ, ngày, khách sạn. Trả về: Id.</summary>
    /// <param name="productId">Sản phẩm.</param>
    /// <param name="warehouseId">Kho.</param>
    /// <param name="type">Loại dòng.</param>
    /// <param name="quantity">Số lượng.</param>
    /// <param name="date">Ngày (mặc định ngày hệ thống).</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Id dòng.</returns>
    public int Movement(int productId, int warehouseId, int type, decimal quantity, DateTime? date = null, int hotelId = 1)
        => Base.SeedRaw("StockMovement",
            ("HotelId", hotelId), ("ProductId", productId), ("WarehouseId", warehouseId), ("Type", type), ("Quantity", Number(quantity)),
            ("Date", Text(date ?? Today)), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Hàm làm gì: gieo một đơn vị tính. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <returns>Id.</returns>
    public int SeedUnit(int hotelId, string code, string name)
        => Base.SeedRaw("Unit", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Hàm làm gì: gieo một sản phẩm. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="unitId">Đơn vị tính.</param>
    /// <param name="tracked">Theo dõi tồn kho.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id.</returns>
    public int SeedProduct(int hotelId, string code, string name, int unitId, bool tracked = true, bool active = true)
        => Base.SeedRaw("Product",
            ("HotelId", hotelId), ("Code", code), ("Name", name), ("UnitId", unitId), ("Price", "0.0"), ("ImportPrice", "0.0"), ("MinimumInventory", null), ("MaximumInventory", null),
            ("UseWarehouse", tracked ? 1 : 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", null), ("UpdatedUser", null));

    /// <summary>Hàm làm gì: gieo một kho. Trả về: Id.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id.</returns>
    public int SeedWarehouse(int hotelId, string code, string name, bool active = true)
        => Base.SeedRaw("Warehouse",
            ("HotelId", hotelId), ("Code", code), ("Name", name), ("IsActive", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", null), ("UpdatedUser", null));

    /// <summary>Hàm làm gì: đặt ngày hệ thống của khách sạn. Trả về: không.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="day">Ngày.</param>
    public void SeedSystemDate(int hotelId, DateTime day) => Base.SeedRaw("TimeSystem", ("HotelId", hotelId), ("Date", Text(day)));

    /// <summary>Hàm làm gì: đặt <c>GateRunTimeoutSeconds</c> của khách sạn 1. Trả về: không.</summary>
    /// <param name="seconds">Số giây.</param>
    public void SetGateRunTimeout(int seconds) => Base.Execute($"UPDATE \"Hotel\" SET GateRunTimeoutSeconds = {seconds} WHERE Id = 1");

    /// <summary>Số phiếu chuyển kho đã lưu.</summary>
    public long Transfers() => Base.Count("SELECT COUNT(*) FROM \"StockTransfer\"");

    /// <summary>Số dòng sổ kho đã lưu.</summary>
    public long Movements() => Base.Count("SELECT COUNT(*) FROM \"StockMovement\"");

    /// <summary>Số dòng <c>CommandRequest</c>.</summary>
    public long Requests() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    /// <summary>Số dòng nhật ký.</summary>
    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    /// <summary>Chữ SQLite của một ngày.</summary>
    /// <param name="value">Ngày.</param>
    /// <returns>Chuỗi.</returns>
    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private void SeedHotel(int id, int departmentId, int? gateRunTimeoutSeconds)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        db.Set<HotelEntity>().Add(new HotelEntity
        {
            Id = id, Code = "H" + id, Name = "Khách sạn " + id, DepartmentMappingId = departmentId, GateRunTimeoutSeconds = gateRunTimeoutSeconds, CreatedDate = Today,
        });
        db.SaveChanges();
    }

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
