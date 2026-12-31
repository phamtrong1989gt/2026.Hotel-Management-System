using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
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

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Giàn test HÀNH VI của module Khoá phòng (#12): dùng lại SQLite in-memory + dữ liệu nền của <see cref="RoomServiceRig"/> (khu vực · tầng · loại phòng · phòng, HAI khách sạn: <see cref="Dept1"/> → khách sạn 1, <see cref="Dept2"/> → khách sạn 2),
/// thêm ngày hệ thống (<c>TimeSystem</c>) và khoá gieo thẳng bằng SQL; MỖI <see cref="Request"/> một DbContext + ngữ cảnh khách sạn riêng như một yêu cầu thật. Cổng GATE-08 và bộ phát sự kiện là bản GIẢ (<see cref="ScriptedBlockGate"/>, <see cref="RecordingBlockEventPublisher"/>).
/// </summary>
public sealed class RoomBlockRig : IDisposable
{
    /// <summary>Đơn vị của khách sạn 1.</summary>
    public const int Dept1 = RoomServiceRig.Dept1;

    /// <summary>Đơn vị của khách sạn 2.</summary>
    public const int Dept2 = RoomServiceRig.Dept2;

    /// <summary>Id người dùng đang đăng nhập (giả).</summary>
    public const int ActorId = RoomServiceRig.ActorId;

    /// <summary>Ngày hệ thống mặc định của khách sạn 1 trong các test.</summary>
    public static readonly DateTime Today = new(2026, 11, 23);

    private const string Stamp = "'2026-01-01 00:00:00'";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly MemoryDistributedCache _batchCache = new(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly List<IDisposable> _owned = [];

    /// <summary>Hàm làm gì: dựng cơ sở dữ liệu + dữ liệu nền (một khách sạn 1 với ngày hệ thống = <see cref="Today"/>). Trả về: không. Tác dụng phụ: mở kết nối SQLite.</summary>
    public RoomBlockRig()
    {
        Base = new RoomServiceRig();
        SeedSystemDate(1, Today);
    }

    /// <summary>Việc chạy MỘT lần NGAY TRƯỚC khi mở giao dịch kế tiếp (NGOÀI giao dịch — tự commit, như «người khác» đã lưu xong) — dựng ca «khoá chen giữa lúc nạp và lúc ghi» sau khi cổng GATE-08 chuyển vào TRONG giao dịch (đề bài «tồn phòng» 2026-12-26). Tự xoá sau khi chạy.</summary>
    public Action? BeforeNextTransaction { get; set; }

    /// <summary>Việc chạy MỘT lần NGAY SAU lần tra <c>RequestId</c> kế tiếp (<c>GetByRequestIdAsync</c> đã trả «chưa có») — dựng ca hai lần gửi CÙNG <c>RequestId</c> chạy song song: lần đầu ghi xong khi lần sau đã tra rồi. Tự xoá TRƯỚC khi chạy nên yêu cầu lồng bên trong không gọi lại nó.</summary>
    public Action? AfterNextLookup { get; set; }

    /// <summary>Giàn dữ liệu nền dùng chung (gieo khu vực / tầng / loại phòng / phòng, truy vấn thô).</summary>
    public RoomServiceRig Base { get; }

    /// <summary>
    /// Hàm làm gì: dựng MỘT yêu cầu của vai trò thuộc <paramref name="departmentId"/> với dịch vụ Khoá phòng. Tham số: <paramref name="departmentId"/> — đơn vị; <paramref name="gate"/> — cổng GATE-08 giả (mặc định: bản cho qua của lõi).
    /// Trả về: gói yêu cầu. Tác dụng phụ: mở DbContext mới (dọn khi <see cref="Dispose"/>).
    /// </summary>
    /// <param name="departmentId">Đơn vị của vai trò.</param>
    /// <param name="gate">Cổng GATE-08 giả; <c>null</c> = <see cref="AllowAllRoomChangeGate"/>.</param>
    /// <param name="wrapLog">Bộ bọc dịch vụ nhật ký của DỊCH VỤ khoá phòng (vd ném lỗi theo điều kiện); <c>null</c> = nhật ký thật. Bộ chạy lô vẫn dùng nhật ký thật.</param>
    /// <param name="userMapping">Ánh xạ người dùng giả; <c>null</c> = không gắn gì.</param>
    /// <param name="timeSystem">Repository ngày hệ thống giả (để chèn «người khác» vào giữa các bước); <c>null</c> = bản thật.</param>
    /// <returns>Gói yêu cầu.</returns>
    public RoomBlockRequest Request(int departmentId, IRoomChangeGate? gate = null, Func<ILogService, ILogService>? wrapLog = null, IUserMappingService? userMapping = null, ITimeSystemRepository? timeSystem = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();   // như HotelScopeViolationFilter: phân giải TRƯỚC khi repository / EF cần
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new App.Tests.PMS.Modules.Service.BeforeTransactionHook(new TransactionExecutor(db), () => { var before = BeforeNextTransaction; BeforeNextTransaction = null; before?.Invoke(); });
        var response = new ResponseService(mapper, new NoOpUserMappingService());
        var serviceLog = new ListLogger<RoomBlockService>();
        var batch = new BatchActionExecutor(
            (IDbContext)db, user, logService, new Mock<IMemoryCacheService>().Object,
            new BatchIdempotencyStore(_batchCache),
            transaction, new Mock<ILogger<BatchActionExecutor>>().Object);

        var events = new RecordingBlockEventPublisher();
        var usedGate = gate ?? new AllowAllRoomChangeGate(NullLogger<AllowAllRoomChangeGate>.Instance);
        var stockLock = new App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock(Base.Journal, () => db.Database.CurrentTransaction is not null);
        var service = new RoomBlockService(
            serviceLog, new RoomBlockRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), timeSystem ?? new TimeSystemRepository(db, _cache, hotel), new HookedCommandRequests(this, db, _cache, hotel),
            usedGate, stockLock, events, wrapLog is null ? logService : wrapLog(logService), response, user, mapper, transaction, batch, userMapping ?? new NoOpUserMappingService());
        return new RoomBlockRequest(db, hotel, service, events, serviceLog) { Locks = stockLock };
    }

    /// <summary>Hàm làm gì: bộ nền một khách sạn + MỘT phòng hoạt động. Trả về: Id phòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="suffix">Hậu tố mã (khu vực / tầng / loại phòng).</param>
    /// <param name="code">Mã phòng.</param>
    /// <returns>Id phòng.</returns>
    public int SeedRoom(int hotelId, string suffix, string code)
    {
        var (zone, floor, type) = Base.SeedBasics(hotelId, suffix);
        return Base.SeedRoom(hotelId, zone, floor, type, code);
    }

    /// <summary>Hàm làm gì: thêm thêm một phòng vào bộ nền đã có (cùng tầng / loại của phòng mẫu). Trả về: Id phòng.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="sampleRoomId">Phòng mẫu (lấy khu vực / tầng / loại).</param>
    /// <param name="code">Mã phòng.</param>
    /// <returns>Id phòng.</returns>
    public int SeedSiblingRoom(int hotelId, int sampleRoomId, string code)
    {
        var row = Base.Rows($"SELECT ZoneId, FloorId, RoomTypeId FROM \"Room\" WHERE Id = {sampleRoomId}").Single().Split('|').Select(int.Parse).ToArray();
        return Base.SeedRoom(hotelId, row[0], row[1], row[2], code);
    }

    /// <summary>Hàm làm gì: gieo ngày hệ thống của một khách sạn (<c>TimeSystem</c>). Tham số: khách sạn + ngày.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="date">Ngày hệ thống.</param>
    public void SeedSystemDate(int hotelId, DateTime date)
        => Base.SeedRaw("TimeSystem", ("HotelId", hotelId), ("Date", date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture)));

    /// <summary>
    /// Hàm làm gì: gieo MỘT khoá thẳng bằng SQL (bỏ qua dịch vụ). Tham số: khách sạn, phòng, loại (0 / 1), ngày bắt đầu, ngày cuối dự kiến, ngày đóng, lý do. Trả về: Id khoá.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="roomId">Phòng.</param>
    /// <param name="type">Loại 0 = OutOfOrder, 1 = OutOfService.</param>
    /// <param name="start">Ngày bắt đầu.</param>
    /// <param name="planned">Ngày cuối dự kiến.</param>
    /// <param name="actual">Ngày đóng thực tế.</param>
    /// <param name="reason">Lý do.</param>
    /// <returns>Id khoá.</returns>
    public int SeedBlock(int hotelId, int roomId, byte type, DateTime start, DateTime? planned = null, DateTime? actual = null, string reason = "Hong dieu hoa")
        => Base.SeedRaw("RoomBlock",
            ("HotelId", hotelId), ("RoomId", roomId), ("Type", type), ("Reason", reason),
            ("StartDate", Text(start)), ("PlannedEndDate", planned is null ? null : Text(planned.Value)), ("ActualEndDate", actual is null ? null : Text(actual.Value)),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    /// <summary>Hàm làm gì: số khoá của một phòng. Tham số: phòng. Trả về: số dòng.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <returns>Số khoá.</returns>
    public long BlockCount(int roomId) => Base.Count($"SELECT COUNT(*) FROM \"RoomBlock\" WHERE RoomId = {roomId}");

    /// <summary>Hàm làm gì: số dòng <c>CommandRequest</c> (chỉ lưu OK / ERR-STATE). Trả về: số dòng.</summary>
    /// <returns>Số dòng.</returns>
    public long RequestCount() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    /// <summary>Hàm làm gì: ngày dạng chữ SQLite. Tham số: ngày. Trả về: «yyyy-MM-dd 00:00:00».</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chữ ngày.</returns>
    public static string Text(DateTime date) => date.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture);

    /// <summary>Hàm làm gì: dọn DbContext, cache và giàn nền. Trả về: không.</summary>
    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }

    /// <summary>Repository <c>CommandRequest</c> THẬT, chỉ thêm móc <see cref="AfterNextLookup"/> sau lần tra.</summary>
    private sealed class HookedCommandRequests(RoomBlockRig rig, DbContext context, IMemoryCache cache, IHotelContext hotel) : CommandRequestRepository(context, cache, hotel), ICommandRequestRepository
    {
        async Task<CommandRequest?> ICommandRequestRepository.GetByRequestIdAsync(string requestId, CancellationToken ct)
        {
            var found = await GetByRequestIdAsync(requestId, ct);
            var after = rig.AfterNextLookup;
            rig.AfterNextLookup = null;
            after?.Invoke();
            return found;
        }
    }
}
