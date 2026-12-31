using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using HotelEntity = App.Modules.PMS.Domain.Hotel;
using App.Tests.PMS.Modules.EInvoiceProvider;
using ChannelOrderEntity = App.Modules.PMS.Domain.ChannelOrder;
using App.Modules.PMS.Application.HotelLink;
using App.Modules.PMS.Persistence.HotelScope;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.Extensions.Logging;
using App.Tests.PMS.Modules.Folio;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Identity.Persistence;
using PTCore.Modules.Category.Persistence;
using System.Linq.Expressions;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>
/// Dựng đường đơn kênh THẬT (kéo → hộp thư → cổng → <see cref="ReservationService"/> thật) trên SQLite của <see cref="ReservationRig"/>; chỉ Hotel Link và danh mục quốc tịch là giả.
/// Hai khách sạn; khách sạn 1 đang Chạy thật, ghép loại phòng «DLX» với loại phòng của rig (hai phòng).
/// </summary>
public sealed class ChannelOrderRig : IDisposable
{
    public const string Key = "Khoa-Webhook_abc123";
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public ChannelOrderRig(bool defaults = true, bool mapped = true)
    {
        EInvoiceRig.RestoreKey();   // khoá xác thực Hotel Link là cột mã hoá
        Rig = new ReservationRig();
        Rig.Base.Execute("UPDATE \"Hotel\" SET ChannelSyncEnabled = 1");
        var setup = Rig.Request();
        var status = new App.Modules.PMS.Domain.BookingStatus { HotelId = 1, Code = "OTA", Name = "Kênh", CreatedDate = ReservationRig.Today };
        setup.Db.Add(status);
        setup.Db.SaveChanges();
        BookingStatusId = status.Id;
        setup.Db.Add(new ChannelConnection
        {
            HotelId = 1, PropertyCode = "P1", AuthKey = "khoa-gia", Mode = EChannelMode.Live, WebhookKey = Key, CreatedDate = ReservationRig.Today,
            BookingStatusId = defaults ? BookingStatusId : null, PartnerId = defaults ? Rig.Partner : null, PaymentId = defaults ? Rig.Payment : null,
        });
        setup.Db.Add(new ChannelConnectionState { HotelId = 1, LastAuthOk = true, FirstLivePullDone = true, CreatedDate = ReservationRig.Today });
        if (mapped)
            setup.Db.Add(new ChannelRoomMap { HotelId = 1, ChannelRoomCode = "DLX", RoomTypeId = Rig.Type, CreatedDate = ReservationRig.Today });
        setup.Db.SaveChanges();
    }

    public ReservationRig Rig { get; }

    public int BookingStatusId { get; }

    public FakeOrderHotelLink Link { get; } = new();

    public List<Nationality> Nationalities { get; } = [];

    public ChannelSide Side(int departmentId = ReservationRig.Dept1, Func<IChannelReservationGateway, IChannelReservationGateway>? wrap = null)
    {
        var request = Rig.Request(departmentId);
        var db = request.Db;
        var hotel = request.Hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = ReservationRig.ActorId };
        var orders = new ChannelOrderRepository(db, _cache, hotel);
        var events = new ChannelOrderEventRepository(db, _cache, hotel);
        var connections = new ChannelConnectionRepository(db, _cache, hotel);
        var maps = new ChannelRoomMapRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var states = new ChannelConnectionStateStore(new ChannelConnectionStateRepository(db, _cache, hotel));
        var nationalities = new Mock<INationalityRepository>();
        nationalities.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> where, CancellationToken _, bool _) => Nationalities.AsQueryable().Where(where).ToList());
        var gateway = new ChannelReservationGateway(NullLogger<ChannelReservationGateway>.Instance, request.Service, reservations,
            new ReservationRoomRepository(db, _cache, hotel), new ReservationRoomPriceRepository(db, _cache, hotel), orders, timeView,
            new RoomRepository(db, _cache, hotel), new RoomTypeRepository(db, _cache, hotel));
        var stockQueue = new ChannelStockQueue(NullLogger<ChannelStockQueue>.Instance, new ChannelChangeRepository(db, _cache, hotel), connections, maps, orders,
            new HotelRepository(db, _cache), hotel, timeView);
        var applier = new ChannelOrderApplier(NullLogger<ChannelOrderApplier>.Instance, orders, events, connections, maps, nationalities.Object, wrap?.Invoke(gateway) ?? gateway, new HotelRepository(db, _cache), hotel, stockQueue);
        var runner = new ChannelPullRunner(NullLogger<ChannelPullRunner>.Instance, new HotelRepository(db, _cache), hotel, connections, states,
            new ChannelSyncLogWriter(new ChannelSyncLogRepository(db, _cache, hotel), user, NullLogger<ChannelSyncLogWriter>.Instance), Link, timeView, orders, events, applier, new TransactionExecutor(db), stockQueue);
        var service = new ChannelOrderService(NullLogger<ChannelOrderService>.Instance, orders, events, connections, states, maps, new RoomTypeRepository(db, _cache, hotel),
            reservations, new HotelRepository(db, _cache), hotel, Mock.Of<IUserRepository>(), user, runner, applier, wrap?.Invoke(gateway) ?? gateway, stockQueue);
        return new ChannelSide(request, orders, gateway, applier, runner, service, new ChannelOrderCleaner(orders, timeView), new ChannelOrderHoldView(orders, maps, reservations, new ReservationRoomRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel)), states);
    }

    /// <summary>Folio THẬT trên cùng DbContext — để đi tới số tiền phòng sẽ lên bill.</summary>
    public FolioService Folio(ChannelSide side)
    {
        var db = side.Reservation.Db;
        var hotel = side.Reservation.Hotel;
        var user = side.Reservation.User;
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new TransactionExecutor(db);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var balanceView = new FolioBalanceView(transactions, new ReservationRepository(db, _cache, hotel), reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var gate = new FolioCheckoutGate(transactions, reservationRooms, balanceView, new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel), rooms);
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        return new FolioService(
            new ListLogger<FolioService>(), transactions, new TransactionItemRepository(db, _cache, hotel), new FolioPageInfoRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel),
            new FakeFolioRowLock(journal, InTransaction, ReservationRig.Today), new ReservationRepository(db, _cache, hotel), reservationRooms, rooms, new ServiceRepository(db, _cache, hotel),
            new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new ProductsServiceRepository(db, _cache),
            new WarehouseRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel), new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel,
            timeView, logService, new ResponseService(PTCoreMapping.CreateMapper(new PmsMappingProfile()), new NoOpUserMappingService()), user, transaction, new NoOpUserMappingService(), balanceView, gate, roomPrices: new ReservationRoomPriceRepository(db, _cache, hotel));
    }

    public ChannelConnectionRepository Connections(ChannelSide side) => new(side.Reservation.Db, _cache, side.Reservation.Hotel);

    public HotelRepository Hotels(int departmentId) => new(Rig.Request(departmentId).Db, _cache);

    public Task<ChannelPullResult> Pull(params HotelLinkBooking[] bookings)
    {
        Link.Bookings = [.. bookings];
        return Side().Runner.RunAsync(EChannelReceivedVia.Schedule);
    }

    /// <summary>Một đơn kênh: <paramref name="nights"/> đêm từ ngày hệ thống + <paramref name="arrivalOffset"/>, mỗi đêm mỗi phòng <paramref name="rate"/>.</summary>
    public static HotelLinkBooking Booking(string code = "HL-1", string type = "New", int quantity = 1, int nights = 2, decimal rate = 1_000_000m, int arrivalOffset = 1,
        string room = "DLX", string currency = "VND", string guest = "An")
    {
        var arrival = DateOnly.FromDateTime(ReservationRig.Today).AddDays(arrivalOffset);
        return new HotelLinkBooking
        {
            NotificationType = type, BookingId = code, ExtBookingRef = "OTA-" + code, BookingSource = new HotelLinkBookingSource { Name = "Agoda" },
            CheckIn = arrival, CheckOut = arrival.AddDays(nights), CurrencyISO = currency, Amount = rate * nights * quantity,
            Guests = new HotelLinkGuest { FirstName = guest, LastName = "Trần", Phone = "0903111222", Email = "khach@example.com" },
            Rooms =
            [
                new HotelLinkBookingRoom
                {
                    RoomId = room, RoomType = "Deluxe", Quantity = quantity, Adults = 2, Amount = rate * nights * quantity,
                    RoomRate = new HotelLinkRoomRate { RatePerNights = [.. Enumerable.Range(0, nights).Select(i => new HotelLinkRatePerNight { Date = arrival.AddDays(i), Rate = rate })] },
                },
            ],
        };
    }

    public long Count(string sql) => Rig.Base.Count(sql);

    public long Orders(EChannelOrderStatus? status = null)
        => Count("SELECT COUNT(*) FROM \"ChannelOrder\"" + (status is { } s ? $" WHERE Status = {(int)s}" : string.Empty));

    public ChannelOrderEntity Order(string code = "HL-1", bool latest = true)
    {
        var rows = Side().Reservation.Db.Set<ChannelOrderEntity>().AsNoTracking().Where(x => x.ChannelOrderCode == code);
        return latest ? rows.OrderByDescending(x => x.Id).First() : rows.OrderBy(x => x.Id).First();
    }

    public long BookedRooms() => Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Status = 1");

    public void Dispose()
    {
        _cache.Dispose();
        Rig.Dispose();
    }
}
