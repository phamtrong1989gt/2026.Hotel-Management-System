using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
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
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Floor;

/// <summary>
/// Giàn thử cho <c>FloorService</c> (module Floor #9 — danh mục THEO KHÁCH SẠN có khoá ngoại LOGIC tới khu vực, khuôn <c>RoomTypeServiceRig</c> / <c>ZoneServiceRig</c>): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host
/// (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu) + ba repository THẬT (<c>FloorRepository</c>, <c>ZoneRepository</c>, <c>RoomRepository</c>) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (resolver giả). Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm ở đầu action),
/// nên <c>Violation</c> của request này không lẫn sang request khác. Khu vực và phòng nạp bằng SQL THÔ (module Khu vực chỉ cần dòng đã có; không có dịch vụ ghi Room ở module này); tầng tạo bằng dịch vụ THẬT.
/// </summary>
public sealed class FloorServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    private const string Stamp = "'2026-01-01 00:00:00'";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public FloorServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
    }

    /// <summary>Mức cô lập mỗi giao dịch đã xin (dịch vụ + bộ chạy lô, mọi request của giàn thử, theo thứ tự) — test A-140 C3 / lessons #26.</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — để «người khác» chèn bản ghi tham chiếu chen vào giữa (A-140 C3). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần NGAY TRƯỚC khi mở giao dịch kế tiếp (NGOÀI giao dịch — tự commit, như «người khác» đã lưu xong) — dựng ca «hàng bị sửa / xoá chen giữa lúc nạp và lúc xoá» (A-145, <see cref="App.Tests.PMS.Modules.Service.BeforeTransactionHook"/>). Tự xoá sau khi chạy.</summary>
    public Action<ProbeOperationalContext>? BeforeNextTransaction { get; set; }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ tầng, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public FloorRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Service.BeforeTransactionHook(
            new App.Tests.PMS.Modules.Zone.IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); }),
            () => { var before = BeforeNextTransaction; BeforeNextTransaction = null; before?.Invoke(db); });
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<FloorService>();
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new FloorService(
            serviceLog, new FloorRepository(db, _cache, hotel), new ZoneRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel),
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        return new FloorRequest(db, hotel, service, serviceLog);
    }

    /// <summary>Lệnh Thêm hợp lệ (Sử dụng) — tên mặc định suy từ <paramref name="code"/>.</summary>
    /// <param name="zoneId">Khu vực của tầng.</param>
    /// <param name="code">Mã tầng.</param>
    /// <param name="name">Tên tầng; null ⇒ «Tang <paramref name="code"/>».</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateFloorCommand NewFloor(int zoneId, string code, string? name = null, int order = 1)
        => new() { ZoneId = zoneId, Code = code, Name = name ?? "Tang " + code, Order = order, Status = true };

    /// <summary>Lệnh Sửa giữ nguyên Mã / Tên / Thứ tự, chỉ đặt Trạng thái — dùng cho thử bật / tắt.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="code">Mã hiện có.</param>
    /// <param name="name">Tên hiện có.</param>
    /// <param name="order">Thứ tự hiện có.</param>
    /// <param name="status">Trạng thái mới.</param>
    /// <returns>Lệnh sửa.</returns>
    public static EditFloorCommand Edit(int id, string code, string name, int order, bool status)
        => new() { Id = id, Code = code, Name = name, Order = order, Status = status };

    /// <summary>Thêm tầng bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="zoneId">Khu vực của tầng.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Id tầng vừa tạo.</returns>
    public async Task<int> CreateFloorAsync(int departmentId, int zoneId, string code, string? name = null, int order = 1)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewFloor(zoneId, code, name, order));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Nạp THẲNG một khu vực (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Khu vực đã có dữ liệu.</summary>
    /// <param name="hotelId">Khách sạn của khu vực.</param>
    /// <param name="code">Mã khu vực.</param>
    /// <param name="name">Tên khu vực.</param>
    /// <param name="active">Đang Sử dụng.</param>
    /// <returns>Id khu vực vừa nạp.</returns>
    public int SeedZone(int hotelId, string code, string name, bool active = true)
    {
        Execute($"INSERT INTO \"Zone\" (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, '{code}', '{name}', 0, {(active ? 1 : 0)}, {Stamp}, 0)");
        return (int)Count("SELECT last_insert_rowid()");
    }

    /// <summary>Đổi trạng thái một khu vực bằng SQL thô — đóng vai quản trị viên khác ngừng / dùng lại khu vực.</summary>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="active">Trạng thái mới.</param>
    public void SetZoneStatus(int zoneId, bool active) => Execute($"UPDATE \"Zone\" SET Status = {(active ? 1 : 0)} WHERE Id = {zoneId}");

    /// <summary>Nạp THẲNG nhiều tầng (SQL thô, MỘT giao dịch) cho test phân trang — mã <c>T001…</c>, Thứ tự = số thứ tự, Sử dụng.</summary>
    /// <param name="hotelId">Khách sạn của các tầng.</param>
    /// <param name="zoneId">Khu vực của các tầng.</param>
    /// <param name="count">Số dòng cần nạp.</param>
    /// <param name="prefix">Tiền tố mã / tên.</param>
    public void SeedFloors(int hotelId, int zoneId, int count, string prefix = "T")
    {
        Execute("BEGIN");
        for (var i = 1; i <= count; i++)
            Execute($"INSERT INTO \"Floor\" (HotelId, ZoneId, Code, Name, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, '{prefix}{i:D3}', 'Tang {prefix}{i:D3}', {i}, 1, {Stamp}, 0)");
        Execute("COMMIT");
    }

    /// <summary>Nạp THẲNG một phòng (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Phòng chưa có.</summary>
    /// <param name="hotelId">Khách sạn của phòng.</param>
    /// <param name="zoneId">Khu vực của phòng.</param>
    /// <param name="floorId">Tầng của phòng.</param>
    /// <param name="code">Số phòng.</param>
    /// <param name="active">Đang Sử dụng.</param>
    public void SeedRoom(int hotelId, int zoneId, int floorId, string code, bool active)
        => Execute($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, {floorId}, 1, '{code}', 0, 0, {(active ? 1 : 0)}, {Stamp}, 0)");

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

    /// <summary>Đếm số dòng của một câu SQL thô <c>SELECT COUNT(*) …</c> (hoặc đọc một số nguyên).</summary>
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
}

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ tầng + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ tầng cần thử.</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
public sealed record FloorRequest(ProbeOperationalContext Db, HotelContext Hotel, FloorService Service, ListLogger<FloorService> ServiceLog)
{
    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));

    /// <summary>Hàm làm gì: gọi Sửa như giao diện — gửi lại mốc ĐANG lưu (<c>UpdatedDate ?? CreatedDate</c>) khi lệnh chưa gán <c>ExpectedUpdatedDate</c> (A-140 C2). Tham số: <paramref name="model"/> — lệnh sửa. Trả về: phản hồi của dịch vụ. Tác dụng phụ: một câu SELECT + lệnh Sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <returns>Phản hồi Sửa.</returns>
    public Task<APIResponse<App.Modules.PMS.Application.DTO.FloorDTO>> EditStamped(EditFloorCommand model)
    {
        model.ExpectedUpdatedDate ??= App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Floor>(Db, model.Id);
        return Service.Edit(model);
    }
}
