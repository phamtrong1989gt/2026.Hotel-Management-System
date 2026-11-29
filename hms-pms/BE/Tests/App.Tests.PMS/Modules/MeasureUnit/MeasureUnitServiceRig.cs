using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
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
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.MeasureUnit;

/// <summary>
/// Giàn thử cho <c>UnitService</c> (đơn vị tính THEO KHÁCH SẠN — A-97): SQLite in-memory + <c>OperationalContext</c> THẬT của host (bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu) + repository THẬT
/// (<c>UnitRepository</c>, <c>ServiceRepository</c>, <c>ProductRepository</c>) + <c>HotelContext</c> / <c>TransactionExecutor</c> / <c>LogService</c> THẬT. Đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2.
/// </summary>
public sealed class MeasureUnitServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public MeasureUnitServiceRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/>. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose).</summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng (chưa ánh xạ ⇒ ngữ cảnh rỗng).</param>
    /// <returns>Request giả.</returns>
    public MeasureUnitRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = 7 };
        var logs = new ListLogger<UnitService>();
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var service = new UnitService(
            logs, new UnitRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new LogService(new LogRepository(db, _cache), user),
            new ResponseService(mapper, new NoOpUserMappingService()), user, mapper, new TransactionExecutor(db), new NoOpUserMappingService());
        return new MeasureUnitRequest(hotel, service, logs);
    }

    /// <summary>Hàm làm gì: thêm đơn vị tính bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công. Trả về: Id đơn vị vừa tạo.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <returns>Id.</returns>
    public async Task<int> CreateAsync(int departmentId, string code, string name)
    {
        var request = Request(departmentId);
        var result = await request.Service.Create(new CreateUnitCommand { Code = code, Name = name });
        result.Status.Should().BeTrue(result.Message + " " + request.Errors);
        return result.Data!.Id;
    }

    /// <summary>Hàm làm gì: nạp THẲNG một dịch vụ gán đơn vị (SQL thô, bỏ qua mọi lớp phạm vi). Tác dụng phụ: một dòng <c>Service</c>.</summary>
    /// <param name="hotelId">Khách sạn của dịch vụ.</param>
    /// <param name="code">Mã dịch vụ.</param>
    /// <param name="unitId">Đơn vị được gán.</param>
    public void SeedService(int hotelId, string code, int unitId)
        => Execute("INSERT INTO \"Service\" (HotelId, ServiceTypeId, Code, Name, UnitId, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({hotelId}, 1, '{code}', 'Dich vu {code}', {unitId}, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Hàm làm gì: nạp THẲNG một sản phẩm gán đơn vị (SQL thô). Tác dụng phụ: một dòng <c>Product</c>.</summary>
    /// <param name="hotelId">Khách sạn của sản phẩm.</param>
    /// <param name="code">Mã sản phẩm.</param>
    /// <param name="unitId">Đơn vị được gán.</param>
    public void SeedProduct(int hotelId, string code, int unitId)
        => Execute("INSERT INTO \"Product\" (HotelId, Code, Name, UnitId, Price, ImportPrice, UseWarehouse, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({hotelId}, '{code}', 'San pham {code}', {unitId}, 1, 1, 0, 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Hàm làm gì: đọc kết quả một câu SELECT thành «a|b|c» mỗi dòng.</summary>
    /// <param name="sql">Câu đọc.</param>
    /// <returns>Các dòng.</returns>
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

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var item in _owned) item.Dispose();
        _cache.Dispose();
        Connection.Dispose();
    }

    private void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
