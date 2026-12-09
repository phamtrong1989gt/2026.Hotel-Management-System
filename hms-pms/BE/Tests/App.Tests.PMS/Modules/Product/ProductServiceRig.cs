using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OfficeOpenXml;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Product;

/// <summary>Giàn test module Sản phẩm trên SQLite trong bộ nhớ: hai khách sạn, repository + dịch vụ THẬT (cùng khuôn giàn module Dịch vụ).</summary>
public sealed class ProductServiceRig : IDisposable
{
    public const int Dept1 = 11;

    public const int Dept2 = 22;

    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly MemoryDistributedCache _batchCache = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly List<IDisposable> _owned = [];

    public ProductServiceRig()
    {
        HttpContextStub.EnsureInit();
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS01", Dept1);
        SeedHotel(2, "KS02", Dept2);
    }

    public SqliteConnection Connection { get; }

    public FakeHotelResolver Resolver { get; }

    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Mức cô lập mà dịch vụ xin cho từng giao dịch (theo thứ tự) — test Serializable (A-140 C3 / A-142).</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở ĐẦU thân giao dịch kế tiếp (bên TRONG giao dịch) — dựng ca «người khác ghi chen» / bế tắc giả; tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    public ProductRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var serviceLog = new ListLogger<ProductService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(_batchCache),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);

        var products = new ProductRepository(db, _cache, hotel);
        var services = new ServiceRepository(db, _cache, hotel);
        var units = new UnitRepository(db, _cache, hotel);
        var service = new ProductService(
            serviceLog, products, new ProductsServiceRepository(db, _cache), services, units, new WarehouseRepository(db, _cache, hotel),
            new TransactionItemRepository(db, _cache, hotel), new StockMovementRepository(db, _cache, hotel), new StockCountLineRepository(db, _cache, hotel), new StockTransferRepository(db, _cache, hotel),
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new ProductImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, products, units, services, NullLogger<ProductImportService>.Instance);
        return new ProductRequest(db, hotel, service, import, serviceLog);
    }

    // ─── dữ liệu nền ────────────────────────────────────────────────────────────

    public void SeedHotel(int id, string code, int departmentId)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({id}, '{code}', {departmentId}, 'Khach san {code}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm một đơn vị tính của khách sạn <paramref name="hotelId"/> (SQL thô) và trả Id.</summary>
    public int SeedUnit(string code, bool active = true, int hotelId = 1)
    {
        Execute($"INSERT INTO \"Unit\" (HotelId, Code, Name, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Don vi {code}', {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Unit\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    public int SeedService(int hotelId, string code, byte billType = 1, bool active = true)
    {
        Execute("INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, Status, CreatedDate, CreatedUser) " +
                $"VALUES ({hotelId}, 1, '{code}', 'Dich vu {code}', 0, 0, 0, 1, {billType}, 0, 0, 0, 0, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Service\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    public void SeedWarehouse(int hotelId, string code, bool active = true)
        => Execute($"INSERT INTO \"Warehouse\" (HotelId, Code, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Kho {code}', {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm một dòng sổ kho (SQL thô): <paramref name="type"/> "0" Nhập · "1" Xuất · "2" Điều chỉnh (số có dấu); <paramref name="date"/> dạng yyyy-MM-dd.</summary>
    public void SeedStock(int hotelId, int productId, int warehouseId, string type, decimal quantity, string date)
        => Execute($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES ({hotelId}, {productId}, {warehouseId}, {type}, {quantity.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '{date} 00:00:00', '2026-01-01 00:00:00', 0)");

    public void SeedStockMovement(int hotelId, int productId)
        => Execute($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES ({hotelId}, {productId}, 1, 0, 1, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");

    public void SeedStockCountLine(int hotelId, int productId)
        => Execute($"INSERT INTO \"StockCountLine\" (StockCountId, HotelId, ProductId, ExpectedStock, UnitPrice, Result, CreatedDate, CreatedUser) VALUES (1, {hotelId}, {productId}, 0, 0, 0, '2026-01-01 00:00:00', 0)");

    // ─── lệnh mẫu ───────────────────────────────────────────────────────────────

    public static CreateProductCommand New(int unitId, string code, bool useWarehouse, params int[] serviceIds)
        => new() { Code = code, Name = "San pham " + code, UnitId = unitId, Price = 25000, ImportPrice = 18000, UseWarehouse = useWarehouse, ServiceIds = [.. serviceIds], Status = true };

    public static EditProductCommand EditOf(App.Modules.PMS.Application.DTO.ProductDTO current)
        => new()
        {
            Id = current.Id, Code = current.Code, Name = current.Name, UnitId = current.UnitId, MinimumInventory = current.MinimumInventory, MaximumInventory = current.MaximumInventory,
            ServiceIds = [.. current.ServiceIds], Status = current.Status,
            ExpectedUpdatedDate = CatalogEditStamp.Of(current.UpdatedDate, current.CreatedDate),   // như giao diện: gửi lại mốc của bản vừa nạp (A-142)
        };

    /// <summary>Lệnh ĐỔI GIÁ mang mốc của bản vừa nạp <paramref name="current"/> (như hộp Đổi giá — A-142).</summary>
    public static EditProductPricingCommand PricingOf(App.Modules.PMS.Application.DTO.ProductDTO current, decimal price, decimal importPrice, bool useWarehouse)
        => new() { Id = current.Id, Price = price, ImportPrice = importPrice, UseWarehouse = useWarehouse, ExpectedUpdatedDate = CatalogEditStamp.Of(current.UpdatedDate, current.CreatedDate) };

    public async Task<App.Modules.PMS.Application.DTO.ProductDTO> CreateAsync(int departmentId, CreateProductCommand command)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(command);
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!;
    }

    public static MemoryStream ImportFile(ProductImportService import, params object?[][] rows)
    {
        var spec = import.GetImportSpec();
        var excel = new ExcelImportService(NullLogger<ExcelImportService>.Instance);
        using var package = new ExcelPackage(new MemoryStream(excel.BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var row = spec.Notes.Count + 1 + 3;   // tiêu đề + dòng chú thích + dòng ví dụ
        foreach (var cells in rows)
        {
            for (var c = 0; c < cells.Length; c++) sheet.Cells[row, c + 1].Value = cells[c];
            row++;
        }
        return new MemoryStream(package.GetAsByteArray());
    }

    // ─── truy vấn thô ───────────────────────────────────────────────────────────

    public List<string> Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Cell(reader.GetValue(i)))));
        return rows;
    }

    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return (long)Convert.ToDecimal(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    private static string Cell(object value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        return System.Text.RegularExpressions.Regex.IsMatch(text, @"^-?\d+\.0+$") ? text[..text.IndexOf('.')] : text;
    }
}
