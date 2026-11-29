using System.Linq.Expressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.ShiftDefinition;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>
/// Giàn test HÀNH VI của module cấu hình khai báo lưu trú (#36): dùng lại SQLite in-memory dựng bằng đúng model EF thật của <see cref="RoomServiceRig"/> (đơn vị <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2);
/// MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật. Quốc tịch của lõi giả bằng danh sách trong bộ nhớ (<see cref="Nationalities"/>).
/// </summary>
public sealed class DeclarationSettingRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu + hai khách sạn + bốn quốc tịch (VN nội tệ; US; JP đã ngừng dùng). Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public DeclarationSettingRig()
    {
        Base = new RoomServiceRig();
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("CreatedDate", "2026-01-01 00:00:00"));
        Nationalities =
        [
            new Nationality { Id = 1, Code = "VN", Name = "Việt Nam", IsMainCurrency = true, Status = true },
            new Nationality { Id = 2, Code = "US", Name = "Hoa Kỳ", Status = true },
            new Nationality { Id = 3, Code = "JP", Name = "Nhật Bản", Status = false },
        ];
    }

    /// <summary>Giàn dữ liệu nền dùng chung (truy vấn thô, gieo dòng).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>Danh mục quốc tịch của lõi (giả).</summary>
    public List<Nationality> Nationalities { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/>. Tham số: <paramref name="departmentId"/> — đơn vị; <paramref name="logOverride"/> — bộ ghi nhật ký thay thế (mô phỏng lỗi ghi); <paramref name="beforeTransaction"/> — việc chạy một lần ngay trước giao dịch ghi; <paramref name="staleFirstRead"/> — lần đọc cấu hình đầu tiên trả «chưa có hàng».
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="logOverride">Bộ ghi nhật ký thay thế; null = bộ thật của lõi.</param>
    /// <param name="beforeTransaction">Việc chạy MỘT LẦN ngay trước giao dịch ghi (người khác commit chen vào).</param>
    /// <param name="staleFirstRead">Dùng <see cref="StaleReadSettingRepository"/> (hàng được người khác chèn giữa lúc đọc và lúc lưu).</param>
    /// <returns>Gói yêu cầu.</returns>
    public DeclarationSettingRequest Request(int departmentId = Dept1, ILogService? logOverride = null, Action? beforeTransaction = null, bool staleFirstRead = false)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = logOverride ?? new LogService(new LogRepository(db, _cache), user);
        ITransactionExecutor transaction = new TransactionExecutor(db);
        if (beforeTransaction is not null)
            transaction = new HookTransactionExecutor(transaction, beforeTransaction);

        IStayDeclarationSettingRepository settings = staleFirstRead ? new StaleReadSettingRepository(db, _cache, hotel) : new StayDeclarationSettingRepository(db, _cache, hotel);
        var service = new DeclarationSettingService(
            new ListLogger<DeclarationSettingService>(), settings, new StayDeclarationRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), NationalityRepository(), new CommandRequestRepository(db, _cache, hotel), hotel, logService, user, transaction);
        return new DeclarationSettingRequest(db, service);
    }

    /// <summary>Hàm làm gì: lệnh Lưu hợp lệ mang bảy giá trị MẶC ĐỊNH và một <c>RequestId</c>. Tham số: <paramref name="requestId"/> — mã ý định. Trả về: lệnh (đổi trường tuỳ ca). Tác dụng phụ: không.</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <returns>Lệnh Lưu.</returns>
    public static EditDeclarationSettingCommand Command(string requestId) => new()
    {
        DomesticCutoffTime = "23:00",
        DomesticNextDayDeadlineTime = "08:00",
        ForeignDeadlineHours = 12,
        ExportFileRetentionHours = 4,
        RecordRetentionYears = 10,
        NoIdAgeThreshold = 12,
        FormatCode = null,
        RequestId = requestId,
    };

    /// <summary>
    /// Hàm làm gì: gieo MỘT hồ sơ khai báo thẳng bằng SQL. Tham số: khách sạn, phòng-đơn (khoá duy nhất cùng khách), khách (trống = dòng thiếu khách), quốc tịch, cờ không còn dùng, cờ đã dọn. Trả về: Id hồ sơ.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="reservationRoomId">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <param name="nationalityId">Quốc tịch.</param>
    /// <param name="obsolete">Không còn dùng.</param>
    /// <param name="cleared">Đã dọn dữ liệu cá nhân.</param>
    /// <returns>Id hồ sơ.</returns>
    public int SeedDeclaration(int hotelId, int reservationRoomId, int? customerId, int? nationalityId, bool obsolete = false, bool cleared = false)
        => Base.SeedRaw("StayDeclaration",
            ("HotelId", hotelId), ("ReservationRoomId", reservationRoomId), ("CustomerId", customerId), ("NationalityId", nationalityId),
            ("IsObsolete", obsolete ? 1 : 0), ("IsPersonalDataCleared", cleared ? 1 : 0), ("ContentVersion", 1));

    /// <summary>Hàm làm gì: số hàng cấu hình đã lưu (mọi khách sạn). Trả về: số hàng.</summary>
    /// <returns>Số hàng.</returns>
    public long SettingCount() => Base.Count("SELECT COUNT(*) FROM \"StayDeclarationSetting\"");

    /// <summary>Hàm làm gì: hàng cấu hình của MỘT khách sạn dạng chữ «cutoff|nextDay|foreign|retention|years|age|format». Tham số: Id khách sạn. Trả về: dòng chữ.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Dòng chữ.</returns>
    public string Row(int hotelId) => Base.Rows(
        "SELECT DomesticCutoffTime, DomesticNextDayDeadlineTime, ForeignDeadlineHours, ExportFileRetentionHours, RecordRetentionYears, NoIdAgeThreshold, COALESCE(FormatCode, '-') " +
        $"FROM \"StayDeclarationSetting\" WHERE HotelId = {hotelId}").Single();

    /// <summary>Hàm làm gì: số dòng <c>CommandRequest</c>. Trả về: số dòng.</summary>
    /// <returns>Số dòng.</returns>
    public long RequestCount() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    /// <summary>Hàm làm gì: các dòng nhật ký (cột <c>Action</c>) theo thứ tự ghi. Trả về: các dòng chữ.</summary>
    /// <returns>Các dòng nhật ký.</returns>
    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Hàm làm gì: cặp «ObjectId|DepartmentId» khác nhau của các dòng nhật ký. Trả về: các cặp.</summary>
    /// <returns>Các cặp.</returns>
    public List<string> LogTargets() => Base.Rows("SELECT DISTINCT ObjectId, DepartmentId FROM \"Log\" ORDER BY ObjectId");

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }

    private INationalityRepository NationalityRepository()
    {
        var mock = new Mock<INationalityRepository>();
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> predicate, CancellationToken _, bool _) => Nationalities.Where(predicate.Compile()).ToList());
        return mock.Object;
    }
}
