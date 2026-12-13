using System.Globalization;
using System.Linq.Expressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Persistence;
using ApplicationUser = PTCore.Modules.Identity.Domain.ApplicationUser;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Giàn test HÀNH VI của module khai báo lưu trú (#37): SQLite in-memory dựng bằng model EF thật (<see cref="RoomServiceRig"/>), hai khách sạn (<see cref="Dept1"/> → 1, <see cref="Dept2"/> → 2),
/// quốc tịch giả (1 VN nội tệ · 2 US · 3 JP ngừng dùng), kho tệp tạm giả trong bộ nhớ, ngày hệ thống giả. MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật.
/// </summary>
public sealed class DeclarationRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Người dùng giả.</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private readonly Dictionary<int, (int Zone, int Floor, int Type)> _basics = [];

    /// <summary>Hàm làm gì: dựng CSDL + hai khách sạn + quốc tịch. Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public DeclarationRig()
    {
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("TaxCode", "0101"), ("DepartmentMappingId", Dept1), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("TaxCode", "0202"), ("DepartmentMappingId", Dept2), ("CreatedDate", "2026-01-01 00:00:00"));
        Nationalities =
        [
            new Nationality { Id = 1, Code = "VN", Name = "Việt Nam", IsMainCurrency = true, Status = true },
            new Nationality { Id = 2, Code = "US", Name = "Hoa Kỳ", Status = true },
            new Nationality { Id = 3, Code = "JP", Name = "Nhật Bản", Status = false },
        ];
    }

    /// <summary>Giàn nền.</summary>
    public RoomServiceRig Base { get; }

    /// <summary>Quốc tịch của lõi (giả).</summary>
    public List<Nationality> Nationalities { get; }

    /// <summary>Nhật ký thứ tự khoá hàng giả (dùng chung mọi yêu cầu).</summary>
    public List<string> LockJournal { get; } = [];

    /// <summary>Người dùng giả để trả tên (người xuất, người khai báo).</summary>
    public List<ApplicationUser> Users { get; } = [new() { Id = ActorId, UserName = "letan", DisplayName = "Lễ tân Một" }];

    /// <summary>Kho tệp tạm giả (dùng chung mọi yêu cầu).</summary>
    public MemoryDeclarationFileStore Files { get; } = new();

    /// <summary>Ngày hệ thống giả (null = khách sạn chưa có).</summary>
    public DateTime? SystemDate { get; set; } = new DateTime(2026, 11, 20);

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>. Tham số: đơn vị; bộ ghi nhật ký thay thế. Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới.
    /// </summary>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="logOverride">Bộ ghi nhật ký thay thế (null = bộ thật của lõi).</param>
    /// <returns>Gói yêu cầu.</returns>
    public DeclarationRequest Request(int departmentId = Dept1, ILogService? logOverride = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = logOverride ?? new LogService(new LogRepository(db, _cache), user);
        var timeSystem = new Mock<ITimeSystemView>();
        timeSystem.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => SystemDate is { } d ? new TimeSystemViewDTO { HotelId = 1, Date = d } : null);
        var export = new Mock<IExportService>();
        export.Setup(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<DeclarationGuestListRowDTO>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.xlsx", Content = [1, 2, 3] }));

        var declarations = new StayDeclarationRepository(db, _cache, hotel);
        var settings = new StayDeclarationSettingRepository(db, _cache, hotel);
        var nationalities = NationalityRepository();
        var rowLock = new FakeDeclarationRowLock(LockJournal, () => db.Database.CurrentTransaction is not null);
        var service = new DeclarationService(
            new ListLogger<DeclarationService>(), declarations, new StayDeclarationHistoryRepository(db, _cache, hotel),
            new StayDeclarationExportRepository(db, _cache, hotel), settings, new ReservationRoomRepository(db, _cache, hotel),
            new ReservationRoomCustomerRepository(db, _cache, hotel), new ReservationRepository(db, _cache, hotel), new CustomerRepository(db, _cache, hotel),
            new RoomRepository(db, _cache, hotel), new HotelRepository(db, _cache), nationalities, new CommandRequestRepository(db, _cache, hotel),
            timeSystem.Object, hotel, logService, user, new TransactionExecutor(db), export.Object, Files, rowLock, UserRepository());
        return new DeclarationRequest(db, service, rowLock,
            new DeclarationOverdueNightAuditCheck(declarations, settings, nationalities), new DeclarationMissingRecordNightAuditCheck(declarations));
    }

    private IUserRepository UserRepository()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _, bool _) => Users.Where(p.Compile()).ToList());
        return mock.Object;
    }

    /// <summary>
    /// Hàm làm gì: gieo một đơn + MỘT phòng-đơn (phòng mới) của khách sạn. Tham số: khách sạn; số phòng; trạng thái phòng-đơn (3 Checkin mặc định); giờ Check-in thực; mã đặt phòng.
    /// Trả về: (Id đơn, Id phòng-đơn). Tác dụng phụ: thêm hàng Reservation, Room, ReservationRoom.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="roomCode">Số phòng.</param>
    /// <param name="status">Trạng thái phòng-đơn.</param>
    /// <param name="checkIn">Giờ Check-in thực.</param>
    /// <param name="booking">Mã đặt phòng.</param>
    /// <returns>Đơn và phòng-đơn.</returns>
    public (int Reservation, int Stay) SeedStay(int hotelId, string roomCode, byte status = 3, DateTime? checkIn = null, string? booking = null)
    {
        if (!_basics.TryGetValue(hotelId, out var basics)) _basics[hotelId] = basics = Base.SeedBasics(hotelId, "D" + hotelId.ToString(CultureInfo.InvariantCulture));
        var room = Base.SeedRoom(hotelId, basics.Zone, basics.Floor, basics.Type, roomCode);
        var at = checkIn ?? new DateTime(2026, 11, 20, 14, 0, 0);
        var reservation = Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", booking ?? "BK-" + roomCode), ("Status", (int)status), ("OrdererFullName", "Người đặt"),
            ("CreatedDate", "2026-11-01 00:00:00"));
        var stay = Base.SeedRaw("ReservationRoom", ("HotelId", hotelId), ("ReservationId", reservation), ("RoomTypeId", basics.Type), ("RoomId", room), ("Status", (int)status),
            ("CheckInTime", Text(at)), ("CheckOutTime", Text(at.AddDays(2))), ("ActualCheckInTime", Text(at)), ("Price", 0), ("CreatedDate", "2026-11-01 00:00:00"));
        return (reservation, stay);
    }

    /// <summary>
    /// Hàm làm gì: gieo khách. Tham số: khách sạn; họ tên; quốc tịch; số giấy tờ; loại (0 CCCD, null = trống); ngày sinh; đã ẩn danh. Trả về: Id khách. Tác dụng phụ: thêm hàng Customer.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="name">Họ tên.</param>
    /// <param name="nationalityId">Quốc tịch.</param>
    /// <param name="card">Số giấy tờ.</param>
    /// <param name="type">Loại giấy tờ.</param>
    /// <param name="birthday">Ngày sinh.</param>
    /// <param name="anonymized">Đã ẩn danh.</param>
    /// <returns>Id khách.</returns>
    public int SeedCustomer(int hotelId, string name, int nationalityId = 1, string? card = "012345678901", int? type = 0, DateTime? birthday = null, bool anonymized = false)
        => Base.SeedRaw("Customer", ("HotelId", hotelId), ("FullName", name), ("NationalityId", nationalityId), ("IdentificationCard", card), ("IdentificationType", type),
            ("Birthday", birthday is { } b ? Text(b) : null), ("IsAnonymized", anonymized ? 1 : 0), ("IdDocRevision", 1), ("Sex", 0), ("CreatedDate", "2026-11-01 00:00:00"));

    /// <summary>Hàm làm gì: gán khách vào phòng-đơn. Tham số: khách sạn; phòng-đơn; khách; tick «Không có giấy tờ». Trả về: Id dòng. Tác dụng phụ: thêm hàng ReservationRoomCustomer.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="stayId">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <param name="noIdDocument">Không có giấy tờ.</param>
    /// <returns>Id dòng.</returns>
    public int SeedGuest(int hotelId, int stayId, int customerId, bool noIdDocument = false)
        => Base.SeedRaw("ReservationRoomCustomer", ("HotelId", hotelId), ("ReservationRoomId", stayId), ("CustomerId", customerId), ("CheckInTime", "2026-11-20 14:00:00"),
            ("NoIdDocument", noIdDocument ? 1 : 0), ("CreatedDate", "2026-11-20 14:00:00"));

    /// <summary>Hàm làm gì: chạy câu SQL tuỳ ý (đổi dữ liệu nguồn giữa hai bước). Tham số: câu SQL. Trả về: không.</summary>
    /// <param name="sql">Câu SQL.</param>
    public void Execute(string sql) => Base.Execute(sql);

    /// <summary>Hàm làm gì: các hồ sơ dạng «Id|CustomerId|Status|MissingCodes|ContentVersion|IsObsolete» theo Id. Tham số: khách sạn. Trả về: dòng chữ.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Dòng chữ.</returns>
    public List<string> Declarations(int hotelId = 1) => Base.Rows(
        "SELECT Id || '|' || COALESCE(CustomerId, '-') || '|' || Status || '|' || COALESCE(MissingCodes, '') || '|' || ContentVersion || '|' || IsObsolete " +
        $"FROM \"StayDeclaration\" WHERE HotelId = {hotelId} ORDER BY Id");

    /// <summary>Hàm làm gì: một cột của một hồ sơ dạng chữ. Tham số: Id; tên cột. Trả về: giá trị ('-' khi NULL).</summary>
    /// <param name="id">Id hồ sơ.</param>
    /// <param name="column">Tên cột.</param>
    /// <returns>Giá trị.</returns>
    public string Column(int id, string column) => Base.Rows($"SELECT COALESCE(CAST(\"{column}\" AS TEXT), '-') FROM \"StayDeclaration\" WHERE Id = {id}").Single();

    /// <summary>Hàm làm gì: Id hồ sơ của một khách (null CustomerId ⇒ dòng thiếu khách của phòng-đơn). Tham số: phòng-đơn; khách. Trả về: Id.</summary>
    /// <param name="stayId">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <returns>Id hồ sơ.</returns>
    public int DeclarationId(int stayId, int? customerId)
        => (int)Base.Count($"SELECT Id FROM \"StayDeclaration\" WHERE ReservationRoomId = {stayId} AND " + (customerId is { } c ? $"CustomerId = {c}" : "CustomerId IS NULL"));

    /// <summary>Hàm làm gì: lịch sử của một hồ sơ dạng «From>To:Trigger:Detail» theo Id tăng. Tham số: Id hồ sơ. Trả về: dòng chữ.</summary>
    /// <param name="id">Id hồ sơ.</param>
    /// <returns>Dòng chữ.</returns>
    public List<string> History(int id) => Base.Rows(
        $"SELECT COALESCE(CAST(FromStatus AS TEXT), '-') || '>' || ToStatus || ':' || \"Trigger\" || ':' || COALESCE(Detail, '') FROM \"StayDeclarationHistory\" WHERE StayDeclarationId = {id} ORDER BY Id");

    /// <summary>Hàm làm gì: số dòng của một bảng. Tham số: tên bảng. Trả về: số dòng.</summary>
    /// <param name="table">Bảng.</param>
    /// <returns>Số dòng.</returns>
    public long Count(string table) => Base.Count($"SELECT COUNT(*) FROM \"{table}\"");

    /// <summary>Hàm làm gì: các dòng nhật ký (cột Action). Trả về: dòng chữ.</summary>
    /// <returns>Dòng nhật ký.</returns>
    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Hàm làm gì: toàn bộ ResultJson của CommandRequest nối lại. Trả về: chuỗi.</summary>
    /// <returns>Chuỗi JSON.</returns>
    public string RequestJson() => string.Join("\n", Base.Rows("SELECT COALESCE(ResultJson, '') FROM \"CommandRequest\""));

    /// <summary>Hàm làm gì: gieo dòng CommandRequest GIỮ CHỖ («PENDING», khoá DeclarationService.PendingKey) của khách sạn 1. Tham số: mã; thời điểm giữ. Trả về: không.</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="createdAt">Thời điểm giữ chỗ.</param>
    public void SeedPendingRequest(string requestId, DateTime createdAt)
        => Base.SeedRaw("CommandRequest", ("HotelId", 1), ("RequestId", DeclarationService.PendingKey(requestId)), ("ResultCode", "OK"), ("ReasonCode", "PENDING"), ("ResultJson", null), ("IsUsed", 0),
            ("CreatedDate", Text(createdAt)));

    /// <summary>Hàm làm gì: dòng CommandRequest dạng «ReasonCode|có kết quả». Tham số: mã. Trả về: các dòng chữ.</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <returns>Dòng chữ.</returns>
    public List<string> RequestRows(string requestId)
        => Base.Rows($"SELECT COALESCE(ReasonCode, '-') || '|' || CASE WHEN ResultJson IS NULL THEN 0 ELSE 1 END FROM \"CommandRequest\" WHERE RequestId = '{requestId}'");

    /// <summary>Hàm làm gì: dọn. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }

    private static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private INationalityRepository NationalityRepository()
    {
        var mock = new Mock<INationalityRepository>();
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> predicate, CancellationToken _, bool _) => Nationalities.Where(predicate.Compile()).ToList());
        return mock.Object;
    }
}
