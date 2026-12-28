using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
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

namespace App.Tests.PMS.Modules.PartnerGroup;

/// <summary>
/// Giàn thử cho <c>PartnerGroupService</c> (module PartnerGroup #18 — danh mục THEO KHÁCH SẠN có ĐỌC CHÉO CHỈ-ĐỌC): SQLite in-memory (MỘT kết nối giữ mở) + <c>OperationalContext</c> THẬT của host (qua <see cref="ProbeOperationalContext"/>: bộ lọc phạm vi khách sạn + concurrency token + kiểm lúc lưu)
/// + repository THẬT (<c>PartnerGroupRepository</c>, <c>PartnerRepository</c>, <c>ReservationRepository</c>, ba bảng giá, <c>HotelRepository</c>) + <c>HotelContext</c> THẬT + <c>TransactionExecutor</c> / <c>LogService</c> / <c>BatchActionExecutor</c> THẬT.
/// Hai khách sạn có dòng <c>Hotel</c> thật: đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2 (resolver giả); khách sạn 3 (<see cref="HotelStopped"/>) đã Ngừng sử dụng. Mỗi «request» (<see cref="Request"/>) dựng context + ngữ cảnh khách sạn MỚI
/// (đã phân giải trước như <c>HotelScopeViolationFilter</c> làm ở đầu action) nên <c>Violation</c> của request này không lẫn sang request khác. Đối tác / đơn / bảng giá nạp bằng SQL THÔ / EF thường (không có dịch vụ ghi ở module này).
/// </summary>
public sealed class PartnerGroupServiceRig : IDisposable
{
    /// <summary>Đơn vị ánh xạ tới khách sạn 1.</summary>
    public const int Dept1 = 11;

    /// <summary>Đơn vị ánh xạ tới khách sạn 2.</summary>
    public const int Dept2 = 22;

    /// <summary>Id khách sạn đã Ngừng sử dụng (không có trong danh sách chọn, không xem được).</summary>
    public const int HotelStopped = 3;

    /// <summary>Người dùng đang đăng nhập của dịch vụ.</summary>
    public const int ActorId = 7;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    static PartnerGroupServiceRig()
    {
        ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");   // EPPlus 8 đòi khai giấy phép trước khi mở workbook (host khai ở MvcServiceExtensions)
    }

    /// <summary>Dựng giàn thử + schema + ba khách sạn (một lần, bằng context không gắn khách sạn).</summary>
    public PartnerGroupServiceRig()
    {
        HttpContextStub.EnsureInit();   // nhật ký / bộ chạy lô của lõi cần AppHttpContext
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        Resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        Users = new FakeAuthorizedUserResolver();
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS1", "Khach san Mot", Dept1, active: true);
        SeedHotel(2, "KS2", "Khach san Hai", Dept2, active: true);
        SeedHotel(HotelStopped, "KS3", "Khach san Ba", 33, active: false);
    }

    /// <summary>Kết nối SQLite giữ mở (đóng là mất dữ liệu).</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Resolver giả «đơn vị → khách sạn».</summary>
    public FakeHotelResolver Resolver { get; }

    /// <summary>Bộ kiểm vai trò giả (mặc định giữ mọi vai trò).</summary>
    public FakeAuthorizedUserResolver Users { get; }

    /// <summary>Đơn vị mà người dùng có vai trò (A-243: chỉ xem được khách sạn của các đơn vị này). Mặc định cả ba, kể cả khách sạn đã Ngừng (33).</summary>
    public List<int> RoleDepartments { get; } = [Dept1, Dept2, 33];

    /// <summary>
    /// Hàm làm gì: dựng MỘT request của vai trò thuộc đơn vị <paramref name="departmentId"/> — context mới + ngữ cảnh khách sạn đã phân giải + dịch vụ nhóm đối tác + bộ nhập Excel, đều trên repository THẬT.
    /// Tham số: <paramref name="departmentId"/> — <see cref="Dept1"/> / <see cref="Dept2"/> / đơn vị chưa ánh xạ. Trả về: request giả. Tác dụng phụ: mở context trên kết nối chung (rig tự dispose); gọi resolver giả một lần.
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò đang dùng.</param>
    /// <returns>Request giả.</returns>
    public PartnerGroupRequest Request(int departmentId)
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
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var serviceLog = new ListLogger<PartnerGroupService>();
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var service = new PartnerGroupService(
            serviceLog, groups, new PartnerRepository(db, _cache, hotel), new ReservationRepository(db, _cache, hotel),
            new TicketPriceForDayRepository(db, _cache, hotel), new TicketPriceForHourRepository(db, _cache, hotel), new TicketPriceEALCheckInRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), hotel, RoleBasedCrossHotelAccess.Create(hotel, user, new HotelRepository(db, _cache), RoleDepartments), logService, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var import = new PartnerGroupImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, groups, NullLogger<PartnerGroupImportService>.Instance);
        return new PartnerGroupRequest(db, hotel, service, import, serviceLog, groups, response, logService) { Transactions = transaction };
    }

    /// <summary>Lệnh Thêm hợp lệ (không OTA, Sử dụng) — mặc định tên suy từ <paramref name="code"/>.</summary>
    /// <param name="code">Mã nhóm.</param>
    /// <param name="name">Tên nhóm; null ⇒ «Nhom <paramref name="code"/>».</param>
    /// <param name="isOta">Cờ Nhóm OTA.</param>
    /// <returns>Lệnh thêm.</returns>
    public static CreatePartnerGroupCommand NewGroup(string code, string? name = null, bool isOta = false) => new() { Code = code, Name = name ?? "Nhom " + code, IsOta = isOta, Status = true };

    /// <summary>Thêm nhóm bằng dịch vụ của khách sạn của <paramref name="departmentId"/>; khẳng định thành công.</summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên (null ⇒ suy từ mã).</param>
    /// <param name="isOta">Cờ Nhóm OTA.</param>
    /// <returns>Id nhóm vừa tạo.</returns>
    public async Task<int> CreateGroupAsync(int departmentId, string code, string? name = null, bool isOta = false)
    {
        var request = Request(departmentId);
        var response = await request.Service.Create(NewGroup(code, name, isOta));
        if (!response.Status) throw new InvalidOperationException("Create thất bại: " + response.Message + " " + request.Errors);
        return response.Data!.Id;
    }

    /// <summary>Thêm một khách sạn (SQL thô — cùng cột bắt buộc với DDL).</summary>
    /// <param name="id">Id khách sạn.</param>
    /// <param name="code">Mã.</param>
    /// <param name="name">Tên.</param>
    /// <param name="departmentId">Đơn vị ánh xạ.</param>
    /// <param name="active">Sử dụng (true) / Ngừng sử dụng (false).</param>
    public void SeedHotel(int id, string code, string name, int departmentId, bool active)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({id}, '{code}', {departmentId}, '{name}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, {(active ? 1 : 0)}, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một đối tác (SQL thô, bỏ qua mọi lớp phạm vi) — đóng vai module Đối tác chưa có.</summary>
    /// <param name="hotelId">Khách sạn của đối tác.</param>
    /// <param name="groupId">Nhóm đối tác.</param>
    /// <param name="code">Mã đối tác.</param>
    public void SeedPartner(int hotelId, int groupId, string code)
        => Execute($"INSERT INTO \"Partner\" (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser) VALUES ({hotelId}, {groupId}, '{code}', 'Doi tac {code}', 0, 1, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một đơn đặt phòng (EF thường — <c>Reservation</c> chưa <c>IHotelScoped</c>) trỏ tới nhóm — đóng vai MOD-06 chưa có.</summary>
    /// <param name="hotelId">Khách sạn của đơn.</param>
    /// <param name="groupId">Nhóm đối tác.</param>
    /// <param name="reference">Mã đặt phòng (duy nhất).</param>
    public void SeedReservation(int hotelId, int groupId, string reference)
    {
        // Gieo THẲNG bằng SQL (Reservation đã có phạm vi khách sạn từ module Đặt phòng #28: ghi bằng EF cần ngữ cảnh khách sạn).
        Execute($"INSERT INTO \"Reservation\" (HotelId, BookingReference, Status, PartnerId, PartnerGroupId, OrdererFullName, IsVisitors, RentalType, AutoMoveToMain, IsHold, IsBreakfast, CreatedDate, CreatedUser) VALUES ({hotelId}, '{reference}', 1, 1, {groupId}, 'Khach', 0, 0, 0, 0, 0, '2026-01-01 00:00:00', 0)");
    }

    /// <summary>Nạp THẲNG một dòng giá theo ngày (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="groupId">Nhóm đối tác.</param>
    public void SeedTicketPriceForDay(int hotelId, int groupId)
        => Execute($"INSERT INTO \"TicketPriceForDay\" (HotelId, PartnerGroupId, RoomTypeId, \"Date\", Price, CreatedDate, CreatedUser) VALUES ({hotelId}, {groupId}, 1, '2026-01-01 00:00:00', 100000, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một tiêu đề giá theo giờ (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="groupId">Nhóm đối tác.</param>
    public void SeedTicketPriceForHour(int hotelId, int groupId)
        => Execute($"INSERT INTO \"TicketPriceForHour\" (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, {groupId}, 1, 'Gia gio {hotelId}-{groupId}', 0, '2026-01-01 00:00:00', 0)");

    /// <summary>Nạp THẲNG một tiêu đề phụ phí đến sớm / về muộn (SQL thô).</summary>
    /// <param name="hotelId">Khách sạn của dòng.</param>
    /// <param name="groupId">Nhóm đối tác.</param>
    public void SeedTicketPriceEALCheckIn(int hotelId, int groupId)
        => Execute($"INSERT INTO \"TicketPriceEALCheckIn\" (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser) VALUES ({hotelId}, {groupId}, 1, 'Phu phi {hotelId}-{groupId}', 0, '2026-01-01 00:00:00', 0)");

    /// <summary>Tệp .xlsx nhập nhóm đối tác: mẫu sinh từ spec + các dòng (Mã, Tên, Nhóm OTA, Trạng thái) — đúng cách người dùng điền vào mẫu (dòng ví dụ của mẫu còn nguyên bị bỏ qua).</summary>
    /// <param name="import">Bộ nhập (lấy spec).</param>
    /// <param name="rows">Các dòng dữ liệu.</param>
    /// <returns>Luồng .xlsx.</returns>
    public static MemoryStream ImportFile(PartnerGroupImportService import, params object?[][] rows)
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

    /// <summary>Mốc HIỆN TẠI của một nhóm (<c>UpdatedDate</c>, chưa sửa thì <c>CreatedDate</c> — <c>CatalogEditStamp.Of</c>) đọc thẳng bằng SQL — đóng vai giao diện gửi lại mốc nhận từ GetById (A-140 C2); không còn dòng ⇒ null.</summary>
    /// <param name="id">Id nhóm.</param>
    /// <returns>Mốc hoặc null.</returns>
    public DateTime? StampOf(int id)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = $"SELECT COALESCE(UpdatedDate, CreatedDate) FROM \"PartnerGroup\" WHERE Id = {id}";
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : DateTime.Parse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, System.Globalization.CultureInfo.InvariantCulture);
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

/// <summary>Một request giả: context + ngữ cảnh khách sạn + dịch vụ nhóm đối tác + bộ nhập Excel + nhật ký kỹ thuật của dịch vụ.</summary>
/// <param name="Db">DbContext (OperationalContext thật) của request.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn (đã phân giải) — <c>Violation</c> cho biết repository / context đã chặn gì.</param>
/// <param name="Service">Dịch vụ nhóm đối tác cần thử.</param>
/// <param name="Import">Bộ nhập Excel keyed «PartnerGroup».</param>
/// <param name="ServiceLog">Nhật ký kỹ thuật của dịch vụ.</param>
/// <param name="Repository">Repository nhóm có phạm vi của request (đóng vai <c>IEntityBaseRepository&lt;PartnerGroup&gt;</c> mà <c>ExportService</c> lấy từ DI).</param>
/// <param name="Response">Bộ dựng phản hồi thật của lõi.</param>
/// <param name="Log">Nhật ký thao tác thật.</param>
public sealed record PartnerGroupRequest(ProbeOperationalContext Db, HotelContext Hotel, PartnerGroupService Service, PartnerGroupImportService Import, ListLogger<PartnerGroupService> ServiceLog, PartnerGroupRepository Repository, IResponseService Response, ILogService Log)
{
    /// <summary>Bộ chạy giao dịch của request (bọc bộ chạy THẬT): mức cô lập đã xin + việc «người khác ghi chen» trước giao dịch đầu tiên (A-140 C3).</summary>    public App.Tests.PMS.Modules.CatalogStamp.CatalogTransactionProbe Transactions { get; init; } = null!;
    public App.Tests.PMS.Modules.CatalogStamp.CatalogTransactionProbe Transactions { get; init; } = null!;

    /// <summary>Lỗi kỹ thuật đã ghi (đưa vào thông điệp assertion để biết nguyên nhân khi dịch vụ đổi ngoại lệ thành thông báo chung).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));
}
