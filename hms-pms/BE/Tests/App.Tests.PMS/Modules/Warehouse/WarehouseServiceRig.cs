using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.CatalogStamp;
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
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Warehouse;

/// <summary>
/// Giàn thử cho <c>WarehouseService</c> (module Warehouse #14 — danh mục THEO KHÁCH SẠN): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu)
/// + sáu repository THẬT (<c>WarehouseRepository</c>, <c>ServiceRepository</c>, <c>TransactionItemRepository</c>, <c>StockMovementRepository</c>, <c>StockCountRepository</c>, <c>StockTransferRepository</c>) + <c>HotelContext</c> THẬT
/// + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> / <c>ResponseService</c> THẬT. Hai khách sạn: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (resolver giả).
/// Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm ở đầu action), nên <c>Violation</c> của request này không lẫn sang request khác.
/// Dịch vụ / giao dịch / sổ kho / kiểm kê / chuyển kho nạp bằng SQL THÔ (module #15 / MOD-08 / MOD-12 chưa có dịch vụ ghi); Kho chính nạp bằng SQL thô (K77 của module Hotel là bên tạo thật).
/// </summary>
public sealed class WarehouseServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public WarehouseServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ kho, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public WarehouseRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new CatalogTransactionProbe(new TransactionExecutor(db));   // bộ chạy THẬT + ghi mức cô lập + chỗ «người khác ghi chen» (A-140 C3)
        var serviceLog = new ListLogger<WarehouseService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new WarehouseService(
            serviceLog, new WarehouseRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel),
            new TransactionItemRepository(db, _cache, hotel), new StockMovementRepository(db, _cache, hotel),
            new StockCountRepository(db, _cache, hotel), new StockTransferRepository(db, _cache, hotel),
            new StockReceiptRepository(db, _cache, hotel),
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        return new WarehouseRequest(db, hotel, service, serviceLog) { Transactions = transaction };
    }

    /// <summary>Lệnh Thêm hợp lệ (Sử dụng) — mặc định tên suy từ <paramref name="code"/>.</summary>
    /// <param name="code">Mã kho.</param>
    /// <param name="name">Tên kho; null ⇒ «Kho <paramref name="code"/>».</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateWarehouseCommand NewWarehouse(string code, string? name = null) => new() { Code = code, Name = name ?? "Kho " + code, IsActive = true };

    /// <summary>Lệnh Sửa hợp lệ (giữ Mã / Tên, chỉ đổi trạng thái hoặc tên khi truyền) — mang mốc HIỆN TẠI của kho (<see cref="StampOf"/>, A-140 C2) như giao diện vừa mở hộp.</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="isActive">Trạng thái.</param>
    /// <returns>Lệnh sửa.</returns>
    public EditWarehouseCommand EditOf(int id, string code, string name, bool isActive = true) => new() { Id = id, Code = code, Name = name, IsActive = isActive, ExpectedUpdatedDate = StampOf(id) };

    /// <summary>Thêm kho thường bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <returns>Id kho vừa tạo.</returns>
    public async Task<int> CreateWarehouseAsync(int departmentId, string code, string? name = null)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewWarehouse(code, name));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Nạp THẲNG Kho chính (<c>KHO_CHINH</c>) của một khách sạn bằng SQL thô — đóng vai K77 của module Hotel (module Warehouse KHÔNG tạo Kho chính).</summary>
    /// <param name="hotelId">Khách sạn của kho.</param>
    /// <param name="active">Trạng thái (mặc định Sử dụng).</param>
    /// <returns>Id Kho chính vừa nạp.</returns>
    public int SeedMainWarehouse(int hotelId, bool active = true)
    {
        Execute($"INSERT INTO \"Warehouse\" (HotelId, Code, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, 'KHO_CHINH', 'Kho chính', {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");
        return (int)Count($"SELECT Id FROM \"Warehouse\" WHERE HotelId = {hotelId} AND Code = 'KHO_CHINH'");
    }

    /// <summary>Nạp THẲNG một dịch vụ (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Dịch vụ chưa có; <paramref name="warehouseId"/> null ⇒ dịch vụ không khai kho xuất.</summary>
    /// <param name="hotelId">Khách sạn của dịch vụ.</param>
    /// <param name="code">Mã dịch vụ.</param>
    /// <param name="warehouseId">Kho xuất (null = không khai).</param>
    /// <param name="active">Sử dụng (true) / Ngừng sử dụng (false).</param>
    public void SeedService(int hotelId, string code, int? warehouseId, bool active = true)
        => Execute("INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, WarehouseId, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({hotelId}, 1, '{code}', '{code}', {Nullable(warehouseId)}, 0, 0, 0, 0, 1, 0, 0, 0, 0, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một dòng chi tiết giao dịch (SQL thô) — đóng vai MOD-08 chưa có; <paramref name="warehouseId"/> null ⇒ dòng không ghi kho (hàng NULL không tính vào số đếm).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="warehouseId">Kho của dòng (null = không ghi kho).</param>
    public void SeedTransactionItem(int hotelId, int? warehouseId)
        => Execute($"INSERT INTO \"TransactionItem\" (HotelId, TransactionId, ProductId, ProductName, WarehouseId, Quantity, Price, Total, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, 1, 'Nuoc suoi', {Nullable(warehouseId)}, 1, 10000, 10000, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một dòng sổ biến động kho (SQL thô) — đóng vai MOD-12 chưa có.</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="warehouseId">Kho của dòng.</param>
    public void SeedStockMovement(int hotelId, int warehouseId)
        => Execute($"INSERT INTO \"StockMovement\" (HotelId, ProductId, WarehouseId, Type, Quantity, Date, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, {warehouseId}, 0, 5, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một phiếu kiểm kê (SQL thô) — đóng vai MOD-12 chưa có.</summary>
    /// <param name="hotelId">Khách sạn của phiếu.</param>
    /// <param name="warehouseId">Kho của phiếu.</param>
    public void SeedStockCount(int hotelId, int warehouseId)
        => Execute($"INSERT INTO \"StockCount\" (HotelId, WarehouseId, Status, CountDate, Reason, CreatedDate, CreatedUser) VALUES ({hotelId}, {warehouseId}, 0, '2026-01-01 00:00:00', 'Kiem ke dinh ky', '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một phiếu chuyển kho (SQL thô) — đóng vai MOD-12 chưa có; kho nguồn khác kho đích (<c>CK_StockTransfer_Warehouses</c>).</summary>
    /// <param name="hotelId">Khách sạn của phiếu.</param>
    /// <param name="fromWarehouseId">Kho nguồn.</param>
    /// <param name="toWarehouseId">Kho đích.</param>
    public void SeedStockTransfer(int hotelId, int fromWarehouseId, int toWarehouseId)
        => Execute($"INSERT INTO \"StockTransfer\" (HotelId, FromWarehouseId, ToWarehouseId, ProductId, Quantity, Date, CreatedDate, CreatedUser) VALUES ({hotelId}, {fromWarehouseId}, {toWarehouseId}, 1, 3, '2026-01-01 00:00:00', '2026-01-01 00:00:00', 0)");

    /// <summary>Đọc các dòng (cột → chuỗi nối bằng <c>|</c>) của một câu SQL thô trên kết nối giữ mở.</summary>
    /// <param name="sql">Câu SELECT.</param>
    /// <returns>Mỗi dòng là các cột nối bằng <c>|</c>.</returns>
    public List<string> Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture))));
        return rows;
    }

    /// <summary>Mốc HIỆN TẠI của một kho (<c>UpdatedDate</c>, chưa sửa thì <c>CreatedDate</c> — <c>CatalogEditStamp.Of</c>) đọc thẳng bằng SQL — đóng vai giao diện gửi lại mốc nhận từ GetById (A-140 C2); không còn dòng ⇒ null.</summary>
    /// <param name="id">Id kho.</param>
    /// <returns>Mốc hoặc null.</returns>
    public DateTime? StampOf(int id)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"Warehouse\" WHERE Id = {id}";
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : DateTime.Parse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Đếm số dòng của một câu SQL thô <c>SELECT COUNT(*) …</c> (hoặc lấy MỘT số nguyên bất kỳ).</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số đếm.</returns>
    public long Count(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Chạy một câu SQL thô KHÔNG trả dòng trên kết nối giữ mở.</summary>
    /// <param name="sql">Câu lệnh.</param>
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

    private static string Nullable(int? value) => value is null ? "NULL" : value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
