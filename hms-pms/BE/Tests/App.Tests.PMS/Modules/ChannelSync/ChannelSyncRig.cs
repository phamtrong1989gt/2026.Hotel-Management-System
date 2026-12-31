using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.ChannelConfig;
using App.Tests.PMS.Modules.ChannelOrder;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Modules.Identity.Domain;
using PTCore.Modules.Identity.Persistence;

namespace App.Tests.PMS.Modules.ChannelSync;

/// <summary>
/// Giàn test HÀNH VI của đồng bộ phòng trống trên giàn đơn kênh (SQLite, dịch vụ Đặt phòng thật): khách sạn 1 Chạy thật, loại phòng của giàn (hai phòng 101 · 102) ghép mã «DLX».
/// Chỉ Hotel Link là giả.
/// </summary>
public sealed class ChannelSyncRig : IDisposable
{
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public ChannelSyncRig(bool defaults = true)
    {
        Base = new ChannelOrderRig(defaults);
        Throttle = new ChannelActionThrottle(Clock);
    }

    public ChannelOrderRig Base { get; }

    public FakeSyncHotelLink Link { get; } = new();

    public FakeHotelLinkClock Clock { get; } = new();

    /// <summary>Đồng hồ ứng dụng: mặc định cùng ngày với ngày hệ thống của giàn.</summary>
    public FakeAppClock App { get; } = new() { Now = ReservationRig.Today.AddHours(8) };

    public ChannelActionThrottle Throttle { get; }

    /// <summary>Thay lượt kéo đơn thật khi test cần kết quả kéo cụ thể.</summary>
    public IChannelPullRunner? Pull { get; set; }

    public static DateTime Today => ReservationRig.Today;

    public static DateTime Day(int offset) => ReservationRig.Today.AddDays(offset);

    public static DateOnly Night(int offset) => DateOnly.FromDateTime(Day(offset));

    public int Type => Base.Rig.Type;

    public SyncSide Side(int departmentId = ReservationRig.Dept1, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? spy = null)
    {
        var orders = Base.Side(departmentId);
        var request = spy is null ? orders.Reservation : Base.Rig.Request(departmentId, spy: spy);
        var db = request.Db;
        var hotel = request.Hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = ReservationRig.ActorId };
        var maps = new ChannelRoomMapRepository(db, _cache, hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var zones = new ZoneRepository(db, _cache, hotel);
        var blocks = new RoomBlockRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var orderRepository = new ChannelOrderRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var availability = new ReservationAvailability(rooms, roomTypes, zones, blocks, reservationRooms, timeView);
        var numbers = new ChannelRoomNumbers(maps, roomTypes, rooms, zones, blocks, reservationRooms, reservations, orderRepository, availability,
            new ChannelOrderHoldView(orderRepository, maps, reservations, reservationRooms, rooms), timeView);
        var settings = new ChannelLinkSettingsReader(new HotelRepository(db, _cache), hotel, new ChannelConnectionRepository(db, _cache, hotel), NullLogger<ChannelLinkSettingsReader>.Instance);
        var states = new ChannelConnectionStateStore(new ChannelConnectionStateRepository(db, _cache, hotel));
        var logs = new ChannelSyncLogRepository(db, _cache, hotel);
        var writer = new ChannelSyncLogWriter(logs, user, NullLogger<ChannelSyncLogWriter>.Instance);
        var inventory = new ChannelInventoryReader(Link);
        var push = new ChannelPushRunner(numbers, inventory, Link, settings, states, writer, logs, Clock);
        var changes = new ChannelChangeRepository(db, _cache, hotel);
        var auto = new ChannelAutoPush(settings, states, changes, maps, timeView, Pull ?? orders.Runner, push, Clock, App);
        var users = new Mock<IUserRepository>();
        users.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync([new ApplicationUser { Id = ReservationRig.ActorId, DisplayName = "Lan" }]);
        var service = new ChannelSyncService(NullLogger<ChannelSyncService>.Instance, numbers, settings, states, inventory, push, changes, logs, timeView, users.Object, user, Base.Rig.Base.Users, Clock, App, Throttle);
        return new SyncSide(orders, db, numbers, push, auto, service, new ChannelSyncCleaner(changes, logs), changes, settings, states, availability,
            (holds, stock) => new ChannelRoomNumbers(maps, roomTypes, rooms, zones, blocks, reservationRooms, reservations, orderRepository, stock, holds, timeView));
    }

    public void Sql(string sql) => Base.Rig.Base.Execute(sql);

    public long Count(string sql) => Base.Rig.Base.Count(sql);

    public List<string> Rows(string sql) => Base.Rig.Base.Rows(sql);

    /// <summary>Thêm một loại phòng (đã ghép mã <paramref name="code"/>) kèm phòng.</summary>
    public int AddType(string code, int rooms, bool mapped = true, bool active = true)
    {
        var type = Base.Rig.Base.SeedRaw("RoomType", ("HotelId", 1), ("Code", code), ("Name", code), ("GuestNumber", 2), ("Order", 5), ("Status", active ? 1 : 0),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        for (var i = 0; i < rooms; i++)
            AddRoom(type, code + i);
        if (mapped)
            Map(type, code);
        return type;
    }

    public int AddRoom(int typeId, string code) => Base.Rig.Base.SeedRoom(1, Base.Rig.Zone, Base.Rig.Floor, typeId, code);

    public void Map(int typeId, string code)
        => Base.Rig.Base.SeedRaw("ChannelRoomMap", ("HotelId", 1), ("RoomTypeId", typeId), ("ChannelRoomCode", code), ("ChannelRoomName", code + " web"), ("ReserveRooms", 0),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    public void Block(int roomId, int fromOffset, int toOffset, string reason = "Sửa điều hoà", int type = 0)
        => Base.Rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", roomId), ("Type", type), ("Reason", reason), ("StartDate", ReservationRig.Text(Day(fromOffset))),
            ("PlannedEndDate", ReservationRig.Text(Day(toOffset))), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    public void Enqueue(int typeId, int fromOffset, int toOffset, int hotelId = 1)
        => Base.Rig.Base.SeedRaw("ChannelChange", ("HotelId", hotelId), ("RoomTypeId", typeId), ("DateFrom", Night(fromOffset).ToString("yyyy-MM-dd")), ("DateTo", Night(toOffset).ToString("yyyy-MM-dd")),
            ("SourceEventCode", "EV-01"), ("Status", 0), ("Attempts", 0), ("NextAttemptAt", "2026-01-01 00:00:00"), ("CreatedDate", "2026-01-01 00:00:00"));

    /// <summary>Cho Hotel Link giả giữ đúng <paramref name="quantity"/> ở các đêm.</summary>
    public void Hold(string room, int quantity, params int[] offsets)
    {
        foreach (var offset in offsets)
            Link.Inventory[(room, Night(offset))] = quantity;
    }

    public long Queue(string where = "1 = 1") => Count($"SELECT COUNT(*) FROM \"ChannelChange\" WHERE {where}");

    public long Logs(string where = "1 = 1") => Count($"SELECT COUNT(*) FROM \"ChannelSyncLog\" WHERE {where}");

    /// <summary>Đặt lại mốc đẩy gần nhất để nhịp kế tới hạn ngay.</summary>
    public void DueAgain() => Sql("UPDATE \"ChannelConnectionState\" SET LastPushAt = NULL");

    public static ChannelSyncPushCommand Cells(int typeId, params (int Offset, int Quantity)[] cells)
        => new() { Cells = cells.Select(x => new ChannelSyncPushCellCommand { RoomTypeId = typeId, Date = Day(x.Offset), Quantity = x.Quantity }).ToList() };

    public static List<(string Room, int From, int To, int Quantity)> Lines(IEnumerable<App.Modules.PMS.Application.HotelLink.HotelLinkInventoryLine> lines)
        => lines.Select(x => (x.RoomId, x.From.DayNumber - Night(0).DayNumber, x.To.DayNumber - Night(0).DayNumber, x.Quantity)).ToList();

    public void Dispose()
    {
        _cache.Dispose();
        Base.Dispose();
    }
}
