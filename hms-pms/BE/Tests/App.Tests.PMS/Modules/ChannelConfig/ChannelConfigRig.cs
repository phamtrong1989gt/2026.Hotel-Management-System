using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ChannelConfig;

using BookingStatusEntity = App.Modules.PMS.Domain.BookingStatus;
using PartnerEntity = App.Modules.PMS.Domain.Partner;
using PaymentEntity = App.Modules.PMS.Domain.Payment;
using RoomEntity = App.Modules.PMS.Domain.Room;
using RoomTypeEntity = App.Modules.PMS.Domain.RoomType;
using ZoneEntity = App.Modules.PMS.Domain.Zone;

/// <summary>
/// Giàn test HÀNH VI của Cấu hình Hotel Link: SQLite in-memory theo model EF thật, hai khách sạn, repository / kho tình trạng / bộ ghi nhật ký / bộ gọi THẬT; chỉ máy chủ Hotel Link và cổng công tắc là giả.
/// Khoá xác thực đi qua bộ mã hoá cột của lõi nên lớp test dùng giàn này thuộc collection <see cref="EInvoiceRig.EncryptionCollection"/>.
/// </summary>
public sealed class ChannelConfigRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;
    public const int Dept2 = RoomServiceRig.Dept2;
    public const string BaseUrl = "https://api.example.test";

    public static readonly DateOnly Today = new(2026, 3, 10);

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public ChannelConfigRig()
    {
        EInvoiceRig.RestoreKey();
        Base = new RoomServiceRig();
        Base.Users.Actions.Add("ChannelConfig/Edit");
        Base.SeedRaw("Hotel", ("Id", 1), ("Code", "H1"), ("Name", "Khách sạn Một"), ("DepartmentMappingId", Dept1), ("CreatedDate", "2026-01-01 00:00:00"));
        Base.SeedRaw("Hotel", ("Id", 2), ("Code", "H2"), ("Name", "Khách sạn Hai"), ("DepartmentMappingId", Dept2), ("CreatedDate", "2026-01-01 00:00:00"));
        Switch = new FakeHotelChannelSwitch(Base);
    }

    public RoomServiceRig Base { get; }

    public HotelLinkHarness Link { get; } = new();

    public FakeHotelChannelSwitch Switch { get; }

    public RecordingChannelOrderRequeue Requeue { get; } = new();

    /// <summary>Đồng hồ của bộ chặn «5 giây một lần».</summary>
    public FakeHotelLinkClock ThrottleClock { get; } = new();

    public bool Available { get; set; } = true;

    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>Ngày hệ thống của khách sạn; null = khách sạn chưa có.</summary>
    public DateOnly? SystemDate { get; set; } = Today;

    private ChannelActionThrottle? _throttle;

    public ProbeOperationalContext Db(int departmentId = Dept1)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        return db;
    }

    /// <summary>Một yêu cầu mới của vai trò thuộc <paramref name="departmentId"/>: DbContext và dịch vụ riêng.</summary>
    public ChannelConfigService Service(int departmentId = Dept1)
    {
        var db = Db(departmentId);
        var hotel = db.Ambient!;
        var user = new FakeCurrentUserService(departmentId) { UserId = RoomServiceRig.ActorId };
        var states = new ChannelConnectionStateRepository(db, _cache, hotel);
        var time = new Mock<ITimeSystemView>();
        time.Setup(x => x.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(SystemDate is { } day ? new TimeSystemViewDTO { HotelId = 1, Date = day.ToDateTime(TimeOnly.MinValue) } : null);
        _throttle ??= new ChannelActionThrottle(ThrottleClock);
        return new ChannelConfigService(
            new ListLogger<ChannelConfigService>(), new ChannelConnectionRepository(db, _cache, hotel), states, new ChannelRoomMapRepository(db, _cache, hotel),
            new ChannelChangeRepository(db, _cache, hotel), new RoomTypeRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), new ZoneRepository(db, _cache, hotel),
            new BookingStatusRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new PaymentRepository(db, _cache, hotel), new HotelRepository(db, _cache),
            hotel, time.Object, Switch, new ChannelConnectionStateStore(states),
            new ChannelSyncLogWriter(new ChannelSyncLogRepository(db, _cache, hotel), user, NullLogger<ChannelSyncLogWriter>.Instance), Requeue, Link.Client, _throttle,
            Options.Create(new HotelLinkOptions { PublicBaseUrl = PublicBaseUrl }), Options.Create(new ChannelConnectionOptions { Available = Available }),
            user, Base.Users, new LogService(new LogRepository(db, _cache), user), new TransactionExecutor(db));
    }

    public T Add<T>(T entity, int departmentId = Dept1) where T : class
    {
        var db = Db(departmentId);
        db.Add(entity);
        db.SaveChanges();
        return entity;
    }

    /// <summary>Loại phòng kèm <paramref name="rooms"/> phòng cho thuê đang Sử dụng.</summary>
    public int RoomType(string name, int rooms, bool active = true, int hotelId = 1)
    {
        var dept = hotelId == 1 ? Dept1 : Dept2;
        var type = Add(new RoomTypeEntity { HotelId = hotelId, Code = name, Name = name, GuestNumber = 2, Status = active }, dept);
        var zone = Add(new ZoneEntity { HotelId = hotelId, Code = "Z" + name, Name = "Khu " + name, Type = EZoneType.Hotel, Status = true }, dept);
        for (var i = 0; i < rooms; i++)
            Add(new RoomEntity { HotelId = hotelId, ZoneId = zone.Id, FloorId = 1, RoomTypeId = type.Id, Code = $"{name}-{i}", Status = true }, dept);
        return type.Id;
    }

    /// <summary>Ba bản ghi mặc định đang sử dụng của một khách sạn.</summary>
    public SaveChannelDefaultsCommand Defaults(int hotelId = 1, bool active = true)
    {
        var dept = hotelId == 1 ? Dept1 : Dept2;
        return new SaveChannelDefaultsCommand
        {
            ExpectedUpdatedDate = Stamp(dept),
            BookingStatusId = Add(new BookingStatusEntity { HotelId = hotelId, Code = "OTA" + hotelId, Name = "Kênh bán", Status = active }, dept).Id,
            PartnerId = Add(new PartnerEntity { HotelId = hotelId, PartnerGroupId = 1, Code = "HL" + hotelId, Name = "Hotel Link", Status = active }, dept).Id,
            PaymentId = Add(new PaymentEntity { HotelId = hotelId, Code = "OT" + hotelId, Name = "Thu hộ", Status = active }, dept).Id,
        };
    }

    /// <summary>Mốc khoá lạc quan như trang vừa nạp; null = chưa có dòng cấu hình.</summary>
    public DateTime? Stamp(int departmentId = Dept1)
    {
        var row = Db(departmentId).Set<ChannelConnection>().Where(x => x.HotelId == (departmentId == Dept1 ? 1 : 2)).Select(x => new { x.UpdatedDate, x.CreatedDate }).SingleOrDefault();
        return row is null ? null : CatalogEditStamp.Of(row.UpdatedDate, row.CreatedDate);
    }

    public SaveChannelConnectionCommand Connection(EChannelMode mode = EChannelMode.Test, string code = "KS-001", string? key = HotelLinkHarness.AuthKey)
        => new() { PropertyCode = code, AuthKey = key, Mode = mode, ExpectedUpdatedDate = Stamp() };

    public SaveChannelRoomMapCommand Map(params (int RoomTypeId, string? Code, int Reserve)[] lines)
        => new() { Lines = lines.Select(x => new ChannelRoomMapLineCommand { RoomTypeId = x.RoomTypeId, ChannelRoomCode = x.Code, ReserveRooms = x.Reserve }).ToList(), ExpectedUpdatedDate = Stamp() };

    /// <summary>Máy chủ giả trả hai loại phòng 101 · 102 rồi lấy về qua dịch vụ.</summary>
    public async Task FetchAsync()
    {
        Link.Replies.Clear();
        Link.Reply("{\"result\":true,\"data\":{\"Rooms\":[{\"RoomId\":101,\"Name\":\"Deluxe\"},{\"RoomId\":102,\"Name\":\"Suite\"}]}}");
        ThrottleClock.Now = ThrottleClock.Now.AddSeconds(10);
        var fetched = await Service().FetchRoomTypes();
        if (!fetched.Status)
            throw new InvalidOperationException(fetched.Message);
    }

    public async Task<ChannelConnectionDTO> GetAsync(int departmentId = Dept1) => (await Service(departmentId).GetAsync(BaseUrl)).Data!;

    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    public long Count(string table, string where = "1 = 1") => Base.Count($"SELECT COUNT(*) FROM \"{table}\" WHERE {where}");

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Link.Dispose();
        Base.Dispose();
    }
}
