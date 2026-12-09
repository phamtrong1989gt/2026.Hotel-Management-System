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
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Zone;

/// <summary>
/// Giàn thử cho <c>ZoneService</c> (module Zone #8 — danh mục THEO KHÁCH SẠN ĐẦU TIÊN của bộ sinh): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu)
/// + ba repository THẬT (<c>ZoneRepository</c>, <c>FloorRepository</c>, <c>RoomRepository</c>) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (resolver giả). Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm ở đầu action),
/// nên <c>Violation</c> của request này không lẫn sang request khác. Tầng / phòng nạp bằng SQL THÔ (không có dịch vụ ghi Floor / Room ở module này).
/// </summary>
public sealed class ZoneServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    static ZoneServiceRig()
    {
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
    }

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public ZoneServiceRig()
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

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ khu vực + bộ nhập Excel, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: bộ ba request. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public ZoneRequest Request(int departmentId)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Users, Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new IsolationRecorder(new TransactionExecutor(db), Isolations, () => { var inside = InsideNextTransaction; InsideNextTransaction = null; inside?.Invoke(db); });
        var zones = new ZoneRepository(db, _cache, hotel);
        var serviceLog = new ListLogger<ZoneService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new ZoneService(
            serviceLog, zones, new FloorRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), logService,
            response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new ZoneImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, zones, NullLogger<ZoneImportService>.Instance);
        return new ZoneRequest(db, hotel, service, import, serviceLog, zones, response, logService);
    }

    /// <summary>Lệnh Thêm hợp lệ (Loại Hotel, Sử dụng) — mặc định mã / tên suy từ <paramref name="code"/>.</summary>
    /// <param name="code">Mã khu vực.</param>
    /// <param name="name">Tên khu vực; null ⇒ «Khu <paramref name="code"/>».</param>
    /// <param name="type">Loại.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateZoneCommand NewZone(string code, string? name = null, EZoneType type = EZoneType.Hotel) => new() { Code = code, Name = name ?? "Khu " + code, Type = type, Status = true };

    /// <summary>Thêm khu vực bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <param name="type">Loại.</param>
    /// <returns>Id khu vực vừa tạo.</returns>
    public async Task<int> CreateZoneAsync(int departmentId, string code, string? name = null, EZoneType type = EZoneType.Hotel)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewZone(code, name, type));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Nạp THẲNG một tầng (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Tầng chưa có.</summary>
    /// <param name="hotelId">Khách sạn của tầng.</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="code">Mã tầng.</param>
    /// <param name="active">Đang Sử dụng.</param>
    public void SeedFloor(int hotelId, int zoneId, string code, bool active)
        => Execute($"INSERT INTO \"Floor\" (HotelId, ZoneId, Code, Name, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, '{code}', 'Tang {code}', 0, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một phòng (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Phòng chưa có.</summary>
    /// <param name="hotelId">Khách sạn của phòng.</param>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="code">Số phòng.</param>
    /// <param name="active">Đang Sử dụng.</param>
    public void SeedRoom(int hotelId, int zoneId, string code, bool active)
        => Execute($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {zoneId}, 1, 1, '{code}', 0, 0, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Tệp .xlsx nhập khu vực: mẫu sinh từ spec + các dòng (Mã, Tên, Loại, Trạng thái) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(ZoneImportService import, params object?[][] rows)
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

    /// <summary>Đếm số dòng của một câu SQL thô <c>SELECT COUNT(*) …</c>.</summary>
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

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ khu vực + bộ nhập Excel + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ khu vực cần thử.</param>
/// <param name="Import">Bộ nhập Excel keyed «Zone».</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
/// <param name="Repository">Repository khu vực có phạm vi của request (đóng vai <c>IEntityBaseRepository&lt;Zone&gt;</c> mà <c>ExportService</c> lấy từ DI).</param>
/// <param name="Response">Bộ dựng phản hồi thật của lõi.</param>
/// <param name="Log">Nhật ký thao tác thật.</param>
public sealed record ZoneRequest(ProbeOperationalContext Db, HotelContext Hotel, ZoneService Service, ZoneImportService Import, ListLogger<ZoneService> ServiceLog, ZoneRepository Repository, IResponseService Response, ILogService Log)
{
    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));

    /// <summary>Hàm làm gì: gọi Sửa như giao diện — gửi lại mốc ĐANG lưu (<c>UpdatedDate ?? CreatedDate</c>) khi lệnh chưa gán <c>ExpectedUpdatedDate</c> (A-140 C2). Tham số: <paramref name="model"/> — lệnh sửa. Trả về: phản hồi của dịch vụ. Tác dụng phụ: một câu SELECT + lệnh Sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <returns>Phản hồi Sửa.</returns>
    public Task<APIResponse<App.Modules.PMS.Application.DTO.ZoneDTO>> EditStamped(EditZoneCommand model)
    {
        model.ExpectedUpdatedDate ??= App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Zone>(Db, model.Id);
        return Service.Edit(model);
    }
}
