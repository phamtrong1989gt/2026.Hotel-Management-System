using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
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
using PTCore.Application.Import;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Service;

/// <summary>
/// Giàn thử module Dịch vụ + Gán dịch vụ cấu hình: SQLite in-memory dựng từ mô hình EF THẬT (<c>ProbeOperationalContext</c>) + mọi repository PMS THẬT (có phạm vi khách sạn) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> · <c>LogService</c> · <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn cố định: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (đúng khuôn rig Warehouse / Zone). Mỗi lần gọi <see cref="Request"/> là MỘT request của người dùng ở một khách sạn.
/// Dữ liệu của bảng module khác (loại dịch vụ, kho, đơn vị, giao dịch…) nạp bằng SQL thô — cùng cột với DDL.
/// </summary>
public sealed class ServiceServiceRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người đăng nhập giả (CreatedUser / UpdatedUser).</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly MemoryDistributedCache _batchCache = new(Options.Create(new MemoryDistributedCacheOptions()));   // kho idempotency của lô DÙNG CHUNG giữa các request (đúng như máy chủ thật)
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng CSDL SQLite in-memory + lược đồ từ mô hình EF thật + hai khách sạn (Id 1 và 2).</summary>
    public ServiceServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions) — rig TỰ khai, không dựa vào test khác chạy trước
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS01", "Khach san 01", Dept1);
        SeedHotel(2, "KS02", "Khach san 02", Dept2);
    }

    /// <summary>Kết nối SQLite giữ mở suốt đời rig.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Bộ phân giải khách sạn giả (đơn vị → khách sạn).</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm quyền người dùng giả.</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Mức cô lập mà dịch vụ xin cho từng giao dịch (theo thứ tự) — test Serializable (A-140 C3 / A-142).</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở ĐẦU thân giao dịch kế tiếp (bên TRONG giao dịch) — dựng ca «người khác ghi chen» / bế tắc giả; tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần NGAY TRƯỚC khi mở giao dịch kế tiếp (NGOÀI giao dịch — tự commit) — dựng ca «hàng bị xoá chen giữa lúc nạp và lúc ghi» (<see cref="BeforeTransactionHook"/>); tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? BeforeNextTransaction { get; set; }

    /// <summary>MỘT request của người dùng thuộc đơn vị <paramref name="departmentId"/> (khách sạn của vai trò đó).</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="onUserIdRead">Móc chạy MỘT lần ở lần đầu dịch vụ đọc <c>UserId</c> (giữa lúc nạp bản ghi và lúc lưu) — dựng ca «hàng bị đổi / xoá xen giữa»; null = không móc.</param>
    /// <returns>Request với dịch vụ Dịch vụ + dịch vụ Gán cấu hình + bộ nhập Excel, dùng riêng DbContext của request.</returns>
    public ServiceRequest Request(int departmentId, Action? onUserIdRead = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        ICurrentUserService user = onUserIdRead is null
            ? new FakeCurrentUserService(departmentId) { UserId = ActorId }
            : new HookableCurrentUserService(departmentId) { UserId = ActorId, OnUserIdRead = onUserIdRead };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new BeforeTransactionHook(
            new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); }),
            () => { var before = BeforeNextTransaction; BeforeNextTransaction = null; before?.Invoke(db); });
        var serviceLog = new ListLogger<ServiceService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(_batchCache),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);

        var services = new ServiceRepository(db, _cache, hotel);
        var types = new ServiceTypeRepository(db, _cache, hotel);
        var warehouses = new WarehouseRepository(db, _cache, hotel);
        var bindings = new HotelServiceBindingRepository(db, _cache, hotel);
        var units = new UnitRepository(db, _cache, hotel);
        var service = new ServiceService(
            serviceLog, services, types, warehouses, units, new TaxAndServiceChargeRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel,
            bindings, new ProductsServiceRepository(db, _cache), new TransactionRepository(db, _cache, hotel), new PartnerReceiptRepository(db, _cache, hotel), new TimeSystemRepository(db, _cache, hotel),
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var bindingLog = new ListLogger<HotelServiceBindingService>();
        var binding = new HotelServiceBindingService(bindingLog, bindings, services, types, new HotelRepository(db, _cache), hotel, logService, user, transaction);
        var import = new ServiceImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, services, types, units, NullLogger<ServiceImportService>.Instance);
        return new ServiceRequest(db, hotel, service, binding, import, serviceLog, bindingLog);
    }

    // ─── dữ liệu nền ────────────────────────────────────────────────────────────

    /// <summary>Thêm một khách sạn (SQL thô — cùng cột bắt buộc với DDL).</summary>
    public void SeedHotel(int id, string code, string name, int departmentId, decimal? defaultTax = null, decimal? defaultCharge = null)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser, DefaultTaxRate, DefaultServiceCharge) " +
                   $"VALUES ({id}, '{code}', {departmentId}, '{name}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0, {Num(defaultTax)}, {Num(defaultCharge)})");

    /// <summary>Thêm một đơn vị tính của khách sạn <paramref name="hotelId"/> (SQL thô) và trả Id.</summary>
    public int SeedUnit(string code, string name, bool active = true, int hotelId = 1)
    {
        Execute($"INSERT INTO \"Unit\" (HotelId, Code, Name, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', '{name}', {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Unit\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    /// <summary>Thêm một loại dịch vụ của khách sạn và trả Id (<paramref name="nature"/> 0 Revenue / 1 Payment; <paramref name="paymentKind"/> 0 Payment · 1 Deposit · 2 Refund · 3 Receivable).</summary>
    public int SeedType(int hotelId, string code, byte nature, bool requireRoom = false, byte? paymentKind = null, bool active = true)
    {
        Execute("INSERT INTO \"ServiceType\" (HotelId, Code, Name, Nature, RequireRoom, PaymentKind, Status, CreatedDate, CreatedUser) " +
                $"VALUES ({hotelId}, '{code}', 'Loai {code}', {nature}, {(requireRoom ? 1 : 0)}, {(paymentKind is null ? "NULL" : paymentKind.Value.ToString(CultureInfo.InvariantCulture))}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"ServiceType\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    /// <summary>Thêm một kho của khách sạn và trả Id.</summary>
    public int SeedWarehouse(int hotelId, string code, bool active = true)
    {
        Execute($"INSERT INTO \"Warehouse\" (HotelId, Code, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', 'Kho {code}', {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Warehouse\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    /// <summary>Thêm một mức thuế / phí (<paramref name="type"/> 0 Tax · 1 ServiceCharge).</summary>
    public void SeedRateLevel(int hotelId, byte type, decimal percentage, bool active = true)
        => Execute($"INSERT INTO \"TaxAndServiceCharge\" (HotelId, Type, Percentage, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {type}, {Num(percentage)}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm một dịch vụ bằng SQL thô (bỏ qua luật) — cho ca cần dữ liệu «đã có sẵn» khó dựng qua Create.</summary>
    public int SeedService(int hotelId, int typeId, string code, int? unitId = null, byte billType = 0, bool isDiscount = false, bool isNet = true, bool active = true, int? warehouseId = null, bool isCash = false)
    {
        Execute("INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, UnitId, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, WarehouseId, Status, CreatedDate, CreatedUser) " +
                $"VALUES ({hotelId}, {typeId}, '{code}', 'Dich vu {code}', {Id(unitId)}, 100000, 10, 5, {(isNet ? 1 : 0)}, {billType}, 0, {(isDiscount ? 1 : 0)}, {(isCash ? 1 : 0)}, 0, {Id(warehouseId)}, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Service\" WHERE HotelId = {hotelId} AND Code = '{code}'");
    }

    /// <summary>Thêm một giao dịch tiền tham chiếu dịch vụ (đủ cột NOT NULL).</summary>
    public void SeedTransaction(int hotelId, int serviceId)
        => Execute("INSERT INTO \"Transaction\" (HotelId, ReservationId, ServiceId, ServiceName, IsDiscountTrans, Nature, IsCash, BillType, Page, Price, Quantity, TaxRate, ServiceRate, TotalDiscount, TotalFirstTax, TotalService, TotalTax, Total, IsNET, DateSystem, HasRealCash, CreatedDate, CreatedUser) " +
                   $"VALUES ({hotelId}, 1, {serviceId}, 'Dich vu', 0, 0, 0, 0, 1, 100, 1, 10, 5, 0, 100, 5, 10, 115, 1, '2026-01-01 00:00:00', 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm một phiếu thu đối tác tham chiếu dịch vụ.</summary>
    public void SeedReceipt(int hotelId, int serviceId)
        => Execute($"INSERT INTO \"PartnerReceipt\" (HotelId, PartnerId, ServiceId, Kind, Amount, DateSystem, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, {serviceId}, 0, 100, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");

    /// <summary>Thêm một liên kết sản phẩm ↔ dịch vụ.</summary>
    public void SeedProductLink(int productId, int serviceId)
        => Execute($"INSERT INTO \"ProductsService\" (ProductId, ServiceId) VALUES ({productId}, {serviceId})");

    /// <summary>Đặt ngày hệ thống của khách sạn (giờ 00:00:00).</summary>
    public void SeedBusinessDate(int hotelId, string date)
        => Execute($"INSERT INTO \"TimeSystem\" (HotelId, Date) VALUES ({hotelId}, '{date} 00:00:00')");

    /// <summary>Gán trực tiếp bằng SQL thô một dịch vụ cho một mã cấu hình.</summary>
    public void SeedBinding(int hotelId, string code, int serviceId)
        => Execute($"INSERT INTO \"HotelServiceBinding\" (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', {serviceId}, '2026-01-01 00:00:00', 0)");

    // ─── lệnh mẫu ───────────────────────────────────────────────────────────────

    /// <summary>Lệnh THÊM dịch vụ Revenue hợp lệ.</summary>
    public static CreateServiceCommand NewRevenue(int typeId, int unitId, string code, string? name = null, decimal price = 100000, decimal tax = 10, decimal charge = 5)
        => new() { ServiceTypeId = typeId, Code = code, Name = name ?? "Dich vu " + code, UnitId = unitId, Price = price, TaxRate = tax, ServiceCharge = charge, IsNET = true, BillType = EBillType.Default, Status = true };

    /// <summary>Lệnh THÊM dịch vụ Payment hợp lệ (<paramref name="isCash"/> null = không gửi).</summary>
    public static CreateServiceCommand NewPayment(int typeId, string code, bool? isCash, string? name = null)
        => new() { ServiceTypeId = typeId, Code = code, Name = name ?? "Thanh toan " + code, IsCash = isCash, Status = true };

    /// <summary>Lệnh SỬA từ một DTO (giữ nguyên giá trị đang có).</summary>
    public static EditServiceCommand EditOf(App.Modules.PMS.Application.DTO.ServiceDTO current)
        => new()
        {
            Id = current.Id, Code = current.Code, Name = current.Name, UnitId = current.UnitId, BillType = current.BillType, IsAllowEditPrice = current.IsAllowEditPrice,
            IsDiscountTrans = current.IsDiscountTrans, IsCash = current.IsCash, RequirePaymentRef = current.RequirePaymentRef, WarehouseId = current.WarehouseId,
            ValidFrom = current.ValidFrom, ValidTo = current.ValidTo, Status = current.Status,
            ExpectedUpdatedDate = CatalogEditStamp.Of(current.UpdatedDate, current.CreatedDate),   // như giao diện: gửi lại mốc của bản vừa nạp (A-142)
        };

    /// <summary>Mốc hiện tại của dịch vụ <paramref name="id"/> đọc thẳng từ CSDL (như giao diện gửi lại mốc vừa nạp — A-142). Trả về: mốc, hoặc null khi không có.</summary>
    public DateTime? StampOf(int id)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        return App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Service>(db, id);
    }

    /// <summary>Thêm một dịch vụ Revenue qua <c>Create</c> (ném khi lỗi) và trả Id.</summary>
    public async Task<int> CreateRevenueAsync(int departmentId, int typeId, int unitId, string code, string? name = null)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewRevenue(typeId, unitId, code, name));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Thêm một dịch vụ Payment qua <c>Create</c> (ném khi lỗi) và trả Id.</summary>
    public async Task<int> CreatePaymentAsync(int departmentId, int typeId, string code, bool? isCash)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewPayment(typeId, code, isCash));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Dựng tệp .xlsx nhập từ mẫu của bộ nhập (các dòng dữ liệu viết từ dòng sau dòng ví dụ).</summary>
    public static MemoryStream ImportFile(ServiceImportService import, params object?[][] rows)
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

    /// <summary>Đọc các dòng (cột nối bằng <c>|</c>) của một câu SELECT thô.</summary>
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

    /// <summary>Giá trị số nguyên đầu tiên của một câu SELECT thô.</summary>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return (long)Convert.ToDecimal(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Chạy một câu lệnh thô.</summary>
    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    /// <summary>Hàm làm gì: in một ô SQLite — cột decimal của EF SQLite lưu CHỮ «100000.0» nên bỏ đuôi «.0» để so với số nguyên cho dễ đọc. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    private static string Cell(object value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        return System.Text.RegularExpressions.Regex.IsMatch(text, @"^-?\d+\.0+$") ? text[..text.IndexOf('.')] : text;
    }

    private static string Id(int? value) => value is null ? "NULL" : value.Value.ToString(CultureInfo.InvariantCulture);

    private static string Num(decimal? value) => value is null ? "NULL" : value.Value.ToString(CultureInfo.InvariantCulture);
}
