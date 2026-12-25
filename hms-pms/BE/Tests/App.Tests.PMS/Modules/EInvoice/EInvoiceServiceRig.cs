using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PTCore.Application;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;
using System.Linq.Expressions;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Giàn test HÀNH VI của hoá đơn điện tử (lập / sửa / kiểm / ký): dữ liệu gieo bằng <see cref="FolioRig"/> (SQLite in-memory dựng bằng model EF thật), khoá hàng và
/// «đơn đã kết thúc» là bản giả (SQLite không chạy gợi ý khoá của SQL Server).
/// </summary>
public sealed class EInvoiceServiceRig : IDisposable
{
    public const int Nation = 1;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];
    private int _requests;

    public EInvoiceServiceRig()
    {
        Folio = new FolioRig();
        RoomDayService = Folio.SeedService(Folio.RevenueType, "TIENPHONG", "Tiền phòng", price: 500_000m, binding: "ROOM_DAY");
        PhysicalRoom = Base.SeedRaw("Room", ("HotelId", 1), ("ZoneId", 0), ("FloorId", 0), ("RoomTypeId", 0), ("Code", "101"), ("HousekeepingStatus", 0), ("Order", 1), ("Status", 1),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        Base.SeedRaw("EInvoiceTaxRateMap", ("HotelId", 1), ("TaxRate", "0.0"), ("TaxRateType", (int)ETaxRateType.Percent0), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
    }

    public FolioRig Folio { get; }

    public RoomServiceRig Base => Folio.Base;

    public int RoomDayService { get; }

    public int PhysicalRoom { get; }

    /// <summary>Đơn coi như đã kết thúc (mọi đơn khi chưa đặt).</summary>
    public HashSet<int>? CompletedOrders { get; set; }

    /// <summary>Khoá hàng giả của dịch vụ vừa dựng bằng <see cref="Service"/> — để test kiểm khoá nào đã được xin.</summary>
    public Mock<IEInvoiceRowLock> LastRowLock { get; private set; } = new();

    /// <summary>
    /// Thứ tự sự kiện của các dịch vụ dựng bằng <see cref="Service"/>: <c>LOCK:invoices</c> khi xin khoá hàng hoá đơn, <c>READ: …</c> (câu SQL) mỗi lần đọc CSDL. Test xoá danh sách
    /// trước lệnh cần quan sát rồi so thứ tự (khoá phải đứng trước lần đọc dòng hoá đơn đầu tiên).
    /// </summary>
    public List<string> Events { get; } = [];

    /// <summary>Tên sự kiện khi xin khoá hàng hoá đơn (xem <see cref="Events"/>).</summary>
    public const string LockEvent = "LOCK:invoices";

    /// <summary>Gieo một đêm tiền phòng (giao dịch gốc ROOM_DAY) của phòng-đơn.</summary>
    public int Night(DateTime night, decimal amount = 500_000m)
    {
        var id = Folio.SeedTransaction(Folio.Reservation, Folio.Room, RoomDayService, amount, dateSystem: FolioRig.Text(night), useRoom: Folio.Room, bindingCode: "ROOM_DAY");
        Base.Execute($"UPDATE \"Transaction\" SET RoomId = {PhysicalRoom} WHERE Id = {id}");   // như ghi thật: tiền phòng mang phòng vật lý
        return id;
    }

    public EInvoiceBillInput Bill(int? reservationId = null, int? room = null, int page = 1)
        => new() { ReservationId = reservationId ?? Folio.Reservation, FolioReservationRoomId = room ?? Folio.Room, Page = page };

    public static EInvoiceBuyerInput Company() => new()
    {
        SourceType = EInvoiceBuyerSourceType.Manual, Kind = EInvoiceBuyerKind.Organization, Name = "Công ty A", TaxCode = "0101234567", Address = "1 Đường B, Hà Nội",
    };

    public string NextRequestId() => $"ei-{Interlocked.Increment(ref _requests)}";

    public List<string> LogLines() => Base.Rows("SELECT Action FROM \"Log\" ORDER BY Id");

    /// <summary>Một yêu cầu của vai trò khách sạn 1: dịch vụ mới trên DbContext mới. <paramref name="adapter"/>: bộ chuyển đổi nhà cung cấp thay cho bộ giả lập (test luồng phát hành); null ⇒ bộ giả lập.</summary>
    public EInvoiceService Service(IEInvoiceAdapter? adapter = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).AddInterceptors(new EInvoiceQueryRecorder(Events)).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(RoomServiceRig.Dept1), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(RoomServiceRig.Dept1) { UserId = FolioRig.Owner };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new TransactionExecutor(db);

        var rowLock = new Mock<IEInvoiceRowLock>();
        rowLock.Setup(x => x.LockSystemDateAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync(FolioRig.Today);
        rowLock.Setup(x => x.LockReservationsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, TimeSpan _, CancellationToken _) => ids.Count);
        rowLock.Setup(x => x.LockInvoicesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<int> ids, TimeSpan _, CancellationToken _) =>
            {
                lock (Events)
                    Events.Add(LockEvent);
                return Task.FromResult(ids.Count);
            });
        LastRowLock = rowLock;

        var balances = new Mock<IFolioBalanceView>();
        balances.Setup(x => x.IsOrderCompletedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => CompletedOrders is null || CompletedOrders.Contains(id));

        var nationalities = new Mock<INationalityRepository>();
        nationalities.Setup(x => x.GetByIdAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((int id, bool _, CancellationToken _, bool _) => id == Nation ? new Nationality { Id = Nation, Code = "US", Name = "Mỹ", Status = true } : null);
        nationalities.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<Nationality, bool>> p, CancellationToken _, bool _)
                => new[] { new Nationality { Id = Nation, Code = "US", Name = "Mỹ", Status = true } }.Where(p.Compile()).ToList());

        var invoices = new EInvoiceRepository(db, _cache, hotel);
        var invoiceBills = new EInvoiceReservationRepository(db, _cache, hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var partners = new PartnerRepository(db, _cache, hotel);
        var taxMaps = new EInvoiceTaxRateMapRepository(db, _cache, hotel);
        var reader = new EInvoiceBillReader(
            transactions, new TransactionItemRepository(db, _cache, hotel), new FolioPageInfoRepository(db, _cache, hotel), reservations, reservationRooms,
            new RoomRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel), new UnitRepository(db, _cache, hotel), partners, invoices, invoiceBills, taxMaps, balances.Object);

        return new EInvoiceService(
            NullLogger<EInvoiceService>.Instance, invoices, rowLock.Object, new EInvoiceItemRepository(db, _cache, hotel), new EInvoiceItemSourceRepository(db, _cache, hotel),
            invoiceBills, new EInvoiceTaxSummaryRepository(db, _cache, hotel), new EInvoiceProviderLogRepository(db, _cache, hotel), new EInvoiceProviderRefRepository(db, _cache, hotel),
            new EInvoiceSettingRepository(db, _cache, hotel), new EInvoiceProviderConfigRepository(db, _cache, hotel), new EInvoiceProviderConfigValueRepository(db, _cache, hotel),
            transactions, reservations, new ReservationRoomCustomerRepository(db, _cache, hotel), reservationRooms, new CustomerRepository(db, _cache, hotel), partners,
            new PartnerGroupRepository(db, _cache, hotel), new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel,
            new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel), reader, nationalities.Object,
            new EInvoiceAdapterRegistry([adapter ?? new EInvoiceSimulatorAdapter()]), new NoOpEInvoiceIssuedPublisher(), new NoOpUserMappingService(), logService, user, transaction);
    }

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Folio.Dispose();
    }
}
