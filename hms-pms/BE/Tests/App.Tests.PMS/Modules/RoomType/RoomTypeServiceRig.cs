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
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.RoomType;

/// <summary>
/// Giàn thử cho <c>RoomTypeService</c> (module RoomType #10 — danh mục THEO KHÁCH SẠN, khuôn <c>ZoneServiceRig</c>): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu)
/// + tám repository THẬT (loại phòng + bảy bảng chỉ-đọc để đếm) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (resolver giả). Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm ở đầu action),
/// nên <c>Violation</c> của request này không lẫn sang request khác. Phòng / phòng-đơn / lịch sử đổi phòng / giá / số phòng trống đã chốt nạp bằng SQL THÔ (không có dịch vụ ghi các bảng đó ở module này).
/// </summary>
public sealed class RoomTypeServiceRig : IDisposable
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

    static RoomTypeServiceRig()
    {
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
    }

    /// <summary>Dựng giàn thử + schema (một lần, bằng context không gắn khách sạn).</summary>
    public RoomTypeServiceRig()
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

    /// <summary>Nhật ký DÙNG CHUNG của khoá tồn giả — mọi request của giàn thử ghi vào đây theo thứ tự thật (đề bài «tồn phòng» 2026-12-26).</summary>
    public List<string> Journal { get; } = [];

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Hàng đợi đẩy lại số phòng GIẢ: ghi lại loại phòng được yêu cầu xếp.</summary>
    public RecordingChannelStockQueue ChannelStock { get; } = new();

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ loại phòng + bộ nhập Excel, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: bộ ba request. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public RoomTypeRequest Request(int departmentId)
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
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var stockLock = new App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock(Journal, () => db.Database.CurrentTransaction is not null);
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<RoomTypeService>();
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new RoomTypeService(
            serviceLog, roomTypes,
            new RoomRepository(db, _cache, hotel), new ReservationRoomRepository(db, _cache, hotel), new RoomMoveHistoryRepository(db, _cache, hotel),
            new TicketPriceForDayRepository(db, _cache, hotel), new TicketPriceForHourRepository(db, _cache, hotel), new TicketPriceEALCheckInRepository(db, _cache, hotel),
            new NightAuditAvailabilityRepository(db, _cache), new ChannelRoomMapRepository(db, _cache, hotel), stockLock, ChannelStock,
            logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new RoomTypeImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, roomTypes, NullLogger<RoomTypeImportService>.Instance);
        return new RoomTypeRequest(db, hotel, service, import, serviceLog, roomTypes, response, logService) { Locks = stockLock };
    }

    /// <summary>Lệnh Thêm hợp lệ (Sức chứa 2, Sử dụng) — tên mặc định suy từ <paramref name="code"/>.</summary>
    /// <param name="code">Mã loại phòng.</param>
    /// <param name="name">Tên loại phòng; null ⇒ «Loai <paramref name="code"/>».</param>
    /// <param name="order">Thứ tự.</param>
    /// <param name="guestNumber">Sức chứa.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreateRoomTypeCommand NewRoomType(string code, string? name = null, int order = 1, int guestNumber = 2)
        => new() { Code = code, Name = name ?? "Loai " + code, GuestNumber = guestNumber, Order = order, Status = true };

    /// <summary>Thêm loại phòng bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <param name="order">Thứ tự.</param>
    /// <returns>Id loại phòng vừa tạo.</returns>
    public async Task<int> CreateRoomTypeAsync(int departmentId, string code, string? name = null, int order = 1)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewRoomType(code, name, order));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Nạp THẲNG nhiều loại phòng (SQL thô, MỘT giao dịch) cho test phân trang — mã <c>LP001…</c>, Thứ tự = số thứ tự, Sử dụng.</summary>
    /// <param name="hotelId">Khách sạn của các loại phòng.</param>
    /// <param name="count">Số dòng cần nạp.</param>
    public void SeedRoomTypes(int hotelId, int count)
    {
        Execute("BEGIN");
        for (var i = 1; i <= count; i++)
            Execute($"INSERT INTO \"RoomType\" (HotelId, Code, Name, GuestNumber, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, 'LP{i:D3}', 'Loai {i:D3}', 2, {i}, 1, {Stamp}, 0)");
        Execute("COMMIT");
    }

    /// <summary>Nạp THẲNG một phòng (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Phòng chưa có.</summary>
    /// <param name="hotelId">Khách sạn của phòng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="code">Số phòng.</param>
    /// <param name="active">Đang Sử dụng.</param>
    public void SeedRoom(int hotelId, int roomTypeId, string code, bool active)
        => Execute($"INSERT INTO \"Room\" (HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, \"Order\", Status, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, 1, {roomTypeId}, '{code}', 0, 0, {(active ? 1 : 0)}, {Stamp}, 0)");

    /// <summary>Nạp THẲNG một phòng-đơn (SQL thô) — đóng vai module Đặt phòng chưa có.</summary>
    /// <param name="hotelId">Khách sạn của phòng-đơn.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="status">Trạng thái phòng-đơn (<c>EReservationRoomStatus</c> — 1 = Booked mặc định, 3 = Checkin, 4 = Checkout).</param>
    public void SeedReservationRoom(int hotelId, int roomTypeId, int status = 1)
        => Execute($"INSERT INTO \"ReservationRoom\" (ReservationId, HotelId, RoomTypeId, Status, RentalType, CheckInTime, CheckOutTime, Adults, Childrens, Babies, IsBreakfast, IsDefaultPrice, Price, CheckInUndoCount, CreatedDate, CreatedUser) VALUES (1, {hotelId}, {roomTypeId}, {status}, 0, {Stamp}, {Stamp}, 2, 0, 0, 0, 1, 0, 0, {Stamp}, 0)");

    /// <summary>Nạp THẲNG một dòng lịch sử đổi phòng (SQL thô); loại phòng cũ / mới có thể NULL.</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="fromRoomTypeId">Loại phòng của phòng cũ (null = NULL).</param>
    /// <param name="toRoomTypeId">Loại phòng của phòng mới (null = NULL).</param>
    public void SeedRoomMove(int hotelId, int? fromRoomTypeId, int? toRoomTypeId)
        => Execute($"INSERT INTO \"RoomMoveHistory\" (ReservationRoomId, HotelId, FromRoomId, ToRoomId, FromRoomTypeId, ToRoomTypeId, MovedDate, Reason, CreatedDate, CreatedUser) VALUES (1, {hotelId}, 1, 2, {Sql(fromRoomTypeId)}, {Sql(toRoomTypeId)}, {Stamp}, 'Doi phong', {Stamp}, 0)");

    /// <summary>Nạp THẲNG một dòng giá theo ngày (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    public void SeedTicketPriceForDay(int hotelId, int roomTypeId)
        => Execute($"INSERT INTO \"TicketPriceForDay\" (HotelId, PartnerGroupId, RoomTypeId, \"Date\", Price, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, {roomTypeId}, {Stamp}, 100000, {Stamp}, 0)");

    /// <summary>Nạp THẲNG một tiêu đề giá theo giờ (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    public void SeedTicketPriceForHour(int hotelId, int roomTypeId)
        => Execute($"INSERT INTO \"TicketPriceForHour\" (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, {roomTypeId}, 'Gia gio {hotelId}-{roomTypeId}', 0, {Stamp}, 0)");

    /// <summary>Nạp THẲNG một tiêu đề phụ phí đến sớm / về muộn (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    public void SeedTicketPriceEALCheckIn(int hotelId, int roomTypeId)
        => Execute($"INSERT INTO \"TicketPriceEALCheckIn\" (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, 1, {roomTypeId}, 'Phu phi {hotelId}-{roomTypeId}', 0, {Stamp}, 0)");

    /// <summary>Nạp THẲNG một dòng số phòng trống đã chốt (SQL thô; bảng không có khách sạn).</summary>
    /// <param name="nightAuditLogId">Mã dòng Close của nhật ký đóng ngày.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    public void SeedNightAuditAvailability(int nightAuditLogId, int roomTypeId)
        => Execute($"INSERT INTO \"NightAuditAvailability\" (NightAuditLogId, RoomTypeId, AvailableRooms) VALUES ({nightAuditLogId}, {roomTypeId}, 5)");

    /// <summary>Tệp .xlsx nhập loại phòng: mẫu sinh từ spec + các dòng (Mã, Tên, Sức chứa, Thứ tự, Trạng thái) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(RoomTypeImportService import, params object?[][] rows)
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

    /// <summary>Hàm làm gì: chữ SQL của một số nguyên có thể NULL. Trả về: số hoặc <c>NULL</c>.</summary>
    /// <param name="value">Giá trị.</param>
    /// <returns>Chữ SQL.</returns>
    private static string Sql(int? value) => value is null ? "NULL" : value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ loại phòng + bộ nhập Excel + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ loại phòng cần thử.</param>
/// <param name="Import">Bộ nhập Excel keyed «RoomType».</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
/// <param name="Repository">Repository loại phòng CÓ PHẠM VI của request — cũng là <c>IEntityBaseRepository&lt;RoomType&gt;</c> mà <c>ExportService</c> lấy từ DI.</param>
/// <param name="Response">Bộ dựng phản hồi / ánh xạ phân trang THẬT của lõi.</param>
/// <param name="Log">Dịch vụ nhật ký thao tác thật (cho <c>ExportService</c>).</param>
public sealed record RoomTypeRequest(ProbeOperationalContext Db, HotelContext Hotel, RoomTypeService Service, RoomTypeImportService Import, ListLogger<RoomTypeService> ServiceLog, RoomTypeRepository Repository, IResponseService Response, ILogService Log)
{
    /// <summary>Khoá tồn GIẢ của request: ghi lại lời gọi (đề bài «tồn phòng» 2026-12-26).</summary>
    public App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock Locks { get; init; } = null!;

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));

    /// <summary>Hàm làm gì: gọi Sửa như giao diện — gửi lại mốc ĐANG lưu (<c>UpdatedDate ?? CreatedDate</c>) khi lệnh chưa gán <c>ExpectedUpdatedDate</c> (A-140 C2). Tham số: <paramref name="model"/> — lệnh sửa. Trả về: phản hồi của dịch vụ. Tác dụng phụ: một câu SELECT + lệnh Sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <returns>Phản hồi Sửa.</returns>
    public Task<APIResponse<App.Modules.PMS.Application.DTO.RoomTypeDTO>> EditStamped(EditRoomTypeCommand model)
    {
        model.ExpectedUpdatedDate ??= App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.RoomType>(Db, model.Id);
        return Service.Edit(model);
    }
}

/// <summary>Ghi lại lời gọi xếp hàng đẩy số phòng.</summary>
public sealed class RecordingChannelStockQueue : IChannelStockQueue
{
    public List<int> RoomTypes { get; } = [];

    public Task EnqueueOrdersAsync(IReadOnlyCollection<int> orderIds, CancellationToken ct = default) => Task.CompletedTask;

    public Task EnqueueRoomTypesAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        RoomTypes.AddRange(roomTypeIds);
        return Task.CompletedTask;
    }
}
