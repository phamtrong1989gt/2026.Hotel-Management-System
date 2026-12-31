using System.Linq.Expressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Data.Sqlite;
using PTCore.Persistence.Base;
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
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Persistence;
using PTCore.Modules.Platform.Application;
using PTCore.Modules.Platform.Application.Excel;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;
using ApplicationUser = PTCore.Modules.Identity.Domain.ApplicationUser;
using CustomerEntity = App.Modules.PMS.Domain.Customer;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Giàn tối thiểu của module Khách hàng trên SQLite với H1 thật (hai khách sạn): dịch vụ, lệnh CMD, hợp đồng đọc, nguồn xuất, bộ nhập và dịch vụ đối tác THẬT; quốc tịch / người dùng của lõi là bản giả.
/// Dùng cho ca R67, cách ly khách sạn, dữ liệu cá nhân trong nhật ký, xuất, nhập và vài luật ghi (D-32: không test hành vi diện rộng).
/// </summary>
public sealed class CustomerServiceRig : IDisposable
{
    public const int Dept1 = 11;
    public const int Dept2 = 22;
    public const int ActorId = 7;
    public const int Vietnam = 1;
    public const int Usa = 2;
    public const int RetiredNationality = 3;
    public const int Vip = 1;
    public const int RetiredClass = 2;

    /// <summary>Hạng «VIP» của khách sạn 2 (cùng Mã / Tên với <see cref="Vip"/> của khách sạn 1).</summary>
    public const int VipOfHotel2 = 3;

    /// <summary>Hạng chỉ khách sạn 2 có (Mã «KS2»).</summary>
    public const int OnlyHotel2 = 4;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    static CustomerServiceRig() => ExcelPackage.License.SetNonCommercialPersonal("App.Tests.PMS");

    public CustomerServiceRig()
    {
        HttpContextStub.EnsureInit();
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
        // #110 A7: tìm nhanh họ tên qua AccentInsensitiveFilter (COLLATE của SQL Server) — SQLite cần khai bảng so sánh cùng tên để câu CHẠY được (bỏ dấu kiểm ở CustomerQuickSearchAccentTests)
        Connection.CreateCollation(AccentInsensitiveFilter.Collation, (a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));
        using var schema = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        schema.Database.EnsureCreated();
        SeedHotel(1, "KS1", Dept1);
        SeedHotel(2, "KS2", Dept2);
        Execute("INSERT INTO \"PartnerGroup\" (Id, HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser) VALUES (10, 1, 'DAI_LY', 'Dai ly 1', 1, 0, '2026-01-01 00:00:00', 0), (20, 2, 'DAI_LY', 'Dai ly 2', 1, 0, '2026-01-01 00:00:00', 0)");
        // Hạng khách THEO KHÁCH SẠN (A-97): khách sạn 2 có CÙNG Mã / Tên «VIP» (Id khác) và một Mã riêng — cho ca cùng khách sạn / đọc chéo / nhập Excel.
        Execute($"INSERT INTO \"GuestClass\" (Id, HotelId, Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES ({Vip}, 1, 'VIP', 'Khach VIP', 1, 1, '2026-01-01 00:00:00', 0), ({RetiredClass}, 1, 'CU', 'Hang cu', 0, 0, '2026-01-01 00:00:00', 0), ({VipOfHotel2}, 2, 'VIP', 'Khach VIP', 1, 1, '2026-01-01 00:00:00', 0), ({OnlyHotel2}, 2, 'KS2', 'Dai su KS2', 0, 1, '2026-01-01 00:00:00', 0)");
    }

    /// <summary>Vai trò của giàn có quyền Customer/Detail không (A-237 — lọc số giấy tờ kiểu «chứa»).</summary>
    public bool CanViewDetail { get; set; } = true;

    public SqliteConnection Connection { get; }

    public List<Nationality> Nationalities { get; } =
    [
        new() { Id = Vietnam, Code = "VN", Name = "Việt Nam", Status = true },
        new() { Id = Usa, Code = "US", Name = "Hoa Kỳ", Status = true },
        new() { Id = RetiredNationality, Code = "XX", Name = "Cũ", Status = false },
    ];

    public List<ApplicationUser> Users { get; } = [new() { Id = ActorId, UserName = "letan", DisplayName = "Lễ tân 1" }];

    /// <summary>Mức cô lập mỗi giao dịch dịch vụ / lệnh đã xin (mọi request của giàn thử, theo thứ tự) — test A-142 (Serializable).</summary>
    public List<System.Data.IsolationLevel> Isolations { get; } = [];

    /// <summary>Việc chạy MỘT lần ở đầu thân giao dịch kế tiếp (bên trong giao dịch, trên context của request) — vd ném bế tắc 1205. Tự xoá trước khi chạy.</summary>
    public Action<ProbeOperationalContext>? InsideNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần NGAY TRƯỚC giao dịch kế tiếp, NGOÀI mọi giao dịch (vd «lần gửi song song» commit thật rồi ném bế tắc). Tự xoá trước khi chạy.</summary>
    public Func<Task>? BeforeNextTransaction { get; set; }

    /// <summary>Mốc khoá lạc quan hiện tại của một khách (<c>UpdatedDate ?? CreatedDate</c> — CatalogEditStamp), đọc qua GetById của khách sạn <paramref name="departmentId"/>.</summary>
    /// <param name="customerId">Id khách.</param>
    /// <param name="departmentId">Đơn vị của vai trò (mặc định khách sạn 1).</param>
    /// <returns>Mốc để gán <c>ExpectedUpdatedDate</c>.</returns>
    public DateTime Stamp(int customerId, int departmentId = Dept1)
    {
        var dto = Request(departmentId).Service.GetById(customerId, null).GetAwaiter().GetResult().Data!;
        return CatalogEditStamp.Of(dto.UpdatedDate, dto.CreatedDate);
    }

    /// <summary>Đơn vị mà người dùng có vai trò (A-243: chỉ xem được khách sạn của các đơn vị này). Mặc định cả hai khách sạn.</summary>
    public List<int> RoleDepartments { get; } = [Dept1, Dept2];

    public CustomerRequest Request(int departmentId, ILogService? logOverride = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Connection).Options);
        _owned.Add(db);
        var resolver = new FakeHotelResolver(new Dictionary<int, int> { [Dept1] = 1, [Dept2] = 2 });
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), new FakeAuthorizedUserResolver(), resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var permissions = new FakeAuthorizedUserResolver();
        permissions.Actions.Add("Customer/Index");
        if (CanViewDetail)
            permissions.Actions.Add("Customer/Detail");
        var cardAccess = new CustomerCardAccess(user, permissions);
        var logService = logOverride ?? new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new CustomerTransactionProbe(new TransactionExecutor(db), this, db);
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var logs = new ListLogger<CustomerService>();
        var commandLogs = new ListLogger<CustomerCommands>();
        var events = new RecordingEventPublisher();

        var customers = new CustomerRepository(db, _cache, hotel);
        var consents = new CustomerChannelConsentRepository(db, _cache, hotel);
        var hotels = new HotelRepository(db, _cache);
        var guestClasses = new GuestClassRepository(db, _cache, hotel);
        var partners = new PartnerRepository(db, _cache, hotel);
        var groups = new PartnerGroupRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var receipts = new PartnerReceiptRepository(db, _cache, hotel);
        var nationalities = NationalityRepository();
        var users = UserRepository();
        var validator = new CustomerInputValidator(nationalities, guestClasses, users);
        var references = new CustomerReferenceCounter(
            new ReservationRoomCustomerRepository(db, _cache, hotel), reservations, new StayDeclarationRepository(db, _cache, hotel), new NotificationLogRepository(db, _cache, hotel), customers, new EInvoiceRepository(db, _cache, hotel));
        var commands = new CustomerCommands(commandLogs, customers, consents, new CommandRequestRepository(db, _cache, hotel), validator, hotel, logService, user, transaction);
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()))),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);
        var crossHotel = RoleBasedCrossHotelAccess.Create(hotel, user, hotels, RoleDepartments);
        PartnerService PartnerWith(ILogService partnerLog) => new(
            new ListLogger<PartnerService>(), partners, groups, reservations, new ChannelConnectionRepository(db, _cache, hotel), receipts, new EInvoiceRepository(db, _cache, hotel), hotels, hotel, crossHotel, partnerLog, response, user, mapper, transaction, batch, new NoOpUserMappingService());
        var gateway = new CustomerPartnerGateway(logService, PartnerWith);
        var service = new CustomerService(
            logs, customers, consents, hotels, guestClasses, nationalities, users, validator, references, commands, gateway, hotel, crossHotel,
            logService, response, user, mapper, transaction, new NoOpUserMappingService(), events, cardAccess);
        var import = new CustomerImportService(new ExcelImportService(NullLogger<ExcelImportService>.Instance), service, customers, validator, nationalities, guestClasses, NullLogger<CustomerImportService>.Instance);
        var export = new CustomerExportSource(new ListLogger<CustomerExportSource>(), customers, consents, guestClasses, nationalities, hotel, logService, mapper, cardAccess);
        var directory = new CustomerDirectory(new ListLogger<CustomerDirectory>(), customers, consents, hotel, cardAccess);
        return new CustomerRequest(hotel, db, service, commands, directory, export, import, customers, consents, response, logService, logs, commandLogs, events, PartnerWith(logService));
    }

    /// <summary>Lệnh thêm hợp lệ tối thiểu (không số giấy tờ, không điện thoại).</summary>
    public static CreateCustomerCommand NewCustomer(string name, string? card = null, string? phone = null, int nationalityId = Vietnam) => new()
    {
        FullName = name,
        Sex = ESex.Male,
        NationalityId = nationalityId,
        IdentificationCard = card,
        IdentificationType = card == null ? null : EIdentificationType.CitizenId,
        Phone = phone,
    };

    /// <summary>Thêm một khách và trả Id (đỏ nếu bị từ chối).</summary>
    public async Task<int> CreateAsync(int departmentId, CreateCustomerCommand command)
    {
        var request = Request(departmentId);
        var result = await request.Service.CreateCustomer(command);
        result.Status.Should().BeTrue(result.Message + request.Errors);
        return result.Data!.Id;
    }

    public static MemoryStream ImportFile(CustomerImportService import, params object?[][] rows)
    {
        var spec = import.GetImportSpec();
        var excel = new ExcelImportService(NullLogger<ExcelImportService>.Instance);
        using var package = new ExcelPackage(new MemoryStream(excel.BuildTemplate(spec)));
        var sheet = package.Workbook.Worksheets[0];
        var row = spec.Notes.Count + 1 + 3;   // tiêu đề + dòng chú thích + dòng ví dụ
        foreach (var cells in rows)
        {
            for (var c = 0; c < cells.Length; c++)
            {
                if (cells[c] is string) sheet.Cells[row, c + 1].Style.Numberformat.Format = "@";
                sheet.Cells[row, c + 1].Value = cells[c];
            }
            row++;
        }
        return new MemoryStream(package.GetAsByteArray());
    }

    public void MarkAnonymized(int customerId)
        => Execute($"UPDATE \"Customer\" SET IsAnonymized = 1, FullName = 'ĐÃ ẨN DANH', IdentificationCard = NULL, Phone = NULL, Email = NULL, Address = NULL, Birthday = NULL, Note = NULL WHERE Id = {customerId}");

    /// <summary>Hồ sơ đã bị gộp vào <paramref name="keeperId"/> (CSDL buộc cờ ẩn danh đi cùng).</summary>
    public void MarkMerged(int customerId, int keeperId)
        => Execute($"UPDATE \"Customer\" SET IsAnonymized = 1, MergedIntoId = {keeperId} WHERE Id = {customerId}");

    /// <summary>Tham chiếu MỚI xuất hiện đúng lúc hàng khách bị xoá (mô phỏng MOD-06 chen vào giữa lần đếm trước và lần đếm lại trong giao dịch).</summary>
    public void AddReferenceWhenCustomerDeleted()
        => Execute("CREATE TRIGGER trg_new_reference AFTER DELETE ON \"Customer\" BEGIN INSERT INTO \"ReservationRoomCustomer\" (ReservationRoomId, HotelId, CustomerId, CheckInTime, NoIdDocument, CreatedDate, CreatedUser) " +
                   "VALUES (1, OLD.HotelId, OLD.Id, '2026-01-01 00:00:00', 0, '2026-01-01 00:00:00', 0); END");

    public void SeedRoomGuest(int hotelId, int customerId)
        => Execute($"INSERT INTO \"ReservationRoomCustomer\" (ReservationRoomId, HotelId, CustomerId, CheckInTime, NoIdDocument, CreatedDate, CreatedUser) VALUES (1, {hotelId}, {customerId}, '2026-01-01 00:00:00', 0, '2026-01-01 00:00:00', 0)");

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

    /// <summary>Toàn bộ nhật ký thao tác: «Object|ObjectId|Action».</summary>
    public List<string> ActivityLog() => Rows("SELECT Object, ObjectId, Action FROM \"Log\" ORDER BY Id");

    private INationalityRepository NationalityRepository()
    {
        var mock = new Mock<INationalityRepository>();
        mock.Setup(x => x.GetByIdAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((int id, bool _, CancellationToken _, bool _) => Nationalities.FirstOrDefault(x => x.Id == id));
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> p, CancellationToken _, bool _) => Nationalities.Where(p.Compile()).ToList());
        return mock.Object;
    }

    private IUserRepository UserRepository()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(x => x.AnyAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _) => Users.Any(p.Compile()));
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _, bool _) => Users.Where(p.Compile()).ToList());
        return mock.Object;
    }

    private void SeedHotel(int id, string code, int departmentId)
        => Execute("INSERT INTO Hotel (Id, Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) " +
                   $"VALUES ({id}, '{code}', {departmentId}, 'Khach san {id}', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-01-01 00:00:00', 0)");

    private void Execute(string sql)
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
}
