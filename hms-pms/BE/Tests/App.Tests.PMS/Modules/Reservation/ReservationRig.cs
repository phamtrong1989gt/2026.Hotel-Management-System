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

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Giàn test HÀNH VI của module Đặt phòng (#28, đợt 1): SQLite in-memory dựng bằng đúng model EF thật; khoá hàng, bộ cấp số, VW-08, VW-09, CMD-04 / 09 là bản GIẢ ghi lại lời gọi.
/// Khách sạn 1 (Dept1) có ngày hệ thống <see cref="Today"/>, một khu / tầng / loại phòng, hai phòng 101 và 102, một đối tác + nhóm, một hình thức thanh toán và dịch vụ ROOM_DAY; khách sạn 2 có bộ riêng.
/// </summary>
public sealed class ReservationRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;
    public const int Dept2 = RoomServiceRig.Dept2;
    public const int ActorId = RoomServiceRig.ActorId;
    public static readonly DateTime Today = new(2026, 11, 21);
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public ReservationRig()
    {
        Base = new RoomServiceRig();
        Base.Connection.CreateCollation(AccentInsensitiveFilter.Collation, (a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));   // SQLite không có collation SQL Server
        SeedHotel(1, Dept1);
        SeedHotel(2, Dept2);
        Base.SeedRaw("TimeSystem", ("HotelId", 1), ("Date", Text(Today)));
        (Zone, Floor, Type) = Base.SeedBasics(1, "1");
        Room101 = Base.SeedRoom(1, Zone, Floor, Type, "101");
        Room102 = Base.SeedRoom(1, Zone, Floor, Type, "102");
        (Zone2, Floor2, Type2) = Base.SeedBasics(2, "2");
        OtherRoom = Base.SeedRoom(2, Zone2, Floor2, Type2, "201");
        Group = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "LE"), ("Name", "Khách lẻ"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Partner = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", Group), ("Code", "KL"), ("Name", "Khách lẻ"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        OtherGroup = Base.SeedRaw("PartnerGroup", ("HotelId", 2), ("Code", "LE"), ("Name", "Khách lẻ 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        OtherPartner = Base.SeedRaw("Partner", ("HotelId", 2), ("PartnerGroupId", OtherGroup), ("Code", "KL"), ("Name", "Khách lẻ 2"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Payment = Base.SeedRaw("Payment", ("HotelId", 1), ("Code", "TM"), ("Name", "Tiền mặt"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", "ROOM_DAY"), ("ServiceId", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
    }

    public RoomServiceRig Base { get; }
    public int Zone { get; }
    public int Floor { get; }
    public int Type { get; }
    public int Zone2 { get; }
    public int Floor2 { get; }
    public int Type2 { get; }
    public int Room101 { get; }
    public int Room102 { get; }
    public int OtherRoom { get; }
    public int Group { get; }
    public int Partner { get; }
    public int OtherGroup { get; }
    public int OtherPartner { get; }
    public int Payment { get; }

    /// <summary>Dựng một request. <paramref name="wrapBalance"/> (đợt 3): bọc VW-06 mà ReservationService dùng (vd giả lập Folio không trả kết quả); Folio thật vẫn dùng bản gốc.
    /// <paramref name="clock"/> (decisions #107): đồng hồ của VW-02 ⇒ GIỜ NGHIỆP VỤ HIỆN TẠI (ngày hệ thống + giờ của đồng hồ) quyết định «quá hạn»; null ⇒ giờ thật (ngày đồng hồ đã qua <see cref="Today"/> ⇒ cuối ngày 21/11).</summary>
    public ReservationRequest Request(int departmentId = Dept1, Func<IFolioBalanceView, IFolioBalanceView>? wrapBalance = null, Func<IReservationInvoiceGate, IReservationInvoiceGate>? wrapInvoiceGate = null, bool withoutDeposit = false,
        Func<DateTime>? clock = null,
        Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? spy = null,   // đếm lệnh SQL (test «không N+1» của hộp chi tiết đơn 2026-12-03)
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? join = null)   // (decisions #95) chạy TRONG giao dịch đang mở của request khác (test đua lấy phòng cuối dưới khoá tồn)
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection);
        if (spy is not null)
            options.AddInterceptors(spy);
        var db = new ProbeOperationalContext(options.Options);
        _owned.Add(db);
        if (join is not null)
            db.Database.UseTransaction(Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(join));
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = ActorId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var serviceLog = new ListLogger<ReservationService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;

        var timeSystem = new TimeSystemRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(timeSystem, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var roomTypes = new RoomTypeRepository(db, _cache, hotel);
        var zones = new ZoneRepository(db, _cache, hotel);
        var locks = new FakeReservationRowLock(timeSystem, journal, InTransaction);
        var sequence = new FakeBookingReferenceSequence(year => (int)Base.Count($"SELECT COUNT(*) FROM \"Reservation\" WHERE BookingReference LIKE 'BK-{year}-%'"));
        var dayPrices = new FakeDayPriceLookup();
        var hourPrices = new FakeHourPriceLookup();
        var customers = new FakeCustomerDirectory();
        var commands = new FakeCustomerCommands();
        var events = new RecordingReservationPublisher(InTransaction);
        var availability = new RecordingReservationAvailability(new ReservationAvailability(rooms, roomTypes, zones, new RoomBlockRepository(db, _cache, hotel), reservationRooms, timeView, clock), journal);
        var export = new Mock<IExportService>();
        export.Setup(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<ReservationRoomExportRowDTO>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.xlsx", Content = [1] }));
        // ĐỢT 2 (A-113): VW-06 / VW-22, GATE-03 / GATE-04 và điểm nối phí huỷ là bản THẬT của Folio trên cùng CSDL (test hành vi tiền — lessons #29); khoá Folio giả.
        var transactions = new TransactionRepository(db, _cache, hotel);
        var balanceView = new FolioBalanceView(transactions, new ReservationRepository(db, _cache, hotel), reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var gate = new RecordingFolioCheckoutGate(new FolioCheckoutGate(transactions, reservationRooms, balanceView, new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel), rooms), journal, InTransaction);
        var folio = new FolioService(
            new ListLogger<FolioService>(), transactions, new TransactionItemRepository(db, _cache, hotel), new FolioPageInfoRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel),
            new FakeFolioRowLock(journal, InTransaction, Today), new ReservationRepository(db, _cache, hotel), reservationRooms, rooms, new ServiceRepository(db, _cache, hotel),
            new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new ProductsServiceRepository(db, _cache),
            new WarehouseRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel), new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel,
            timeView, logService, new ResponseService(PTCoreMapping.CreateMapper(new PmsMappingProfile()), new NoOpUserMappingService()), user, transaction, new NoOpUserMappingService(), balanceView, gate);
        // A-146: GATE-12 (4) — bên kiểm THẬT của MOD-09 trên cùng CSDL (dòng EInvoiceReservation + trạng thái hoá đơn); <paramref name="wrapInvoiceGate"/> giả lập kiểm lỗi.
        var invoiceGate = new EInvoiceReservationUndoGateCheck(new EInvoiceReservationRepository(db, _cache, hotel), new EInvoiceRepository(db, _cache, hotel));
        var service = new ReservationService(
            serviceLog, new ReservationRepository(db, _cache, hotel), reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new ReservationRoomCustomerRepository(db, _cache, hotel),
            new PartnerRepository(db, _cache, hotel), new PartnerGroupRepository(db, _cache, hotel), rooms, roomTypes, new FloorRepository(db, _cache, hotel), zones,
            new RoomConnectionRepository(db, _cache), new PaymentRepository(db, _cache, hotel), new BookingStatusRepository(db, _cache, hotel), new GuestClassRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel), hotel, timeView, new CommandRequestRepository(db, _cache, hotel),
            locks, sequence, availability, dayPrices, hourPrices, customers, commands, events, logService, export.Object, user, transaction, new NoOpUserMappingService(),
            new RoomMoveHistoryRepository(db, _cache, hotel), wrapBalance?.Invoke(balanceView) ?? balanceView, gate, folio, wrapInvoiceGate?.Invoke(invoiceGate) ?? invoiceGate,
            withoutDeposit ? null : folio);   // đặt cọc lúc tạo đơn (R-06-02-36): Folio THẬT trên cùng CSDL / giao dịch
        return new ReservationRequest(db, hotel, service, locks, sequence, dayPrices, hourPrices, customers, commands, events, journal, serviceLog, export, gate, user, balanceView) { Availability = availability };
    }

    public CreateReservationCommand Create(int rooms = 1, int nights = 2, string requestId = "req-1") => new()
    {
        PartnerId = Partner, PaymentId = Payment, RentalType = ERentalType.Day, OrdererFullName = "Nguyễn Văn A", OrdererPhone = "0903111222",
        CheckInTime = Today.AddHours(14), CheckOutTime = Today.AddDays(nights).AddHours(12), RequestId = requestId,
        Lines = [new CreateReservationRoomLine { RoomTypeId = Type, Count = rooms }],
    };

    /// <summary>Gieo một đơn + một phòng-đơn của khách sạn 1 (Booked, nhận hôm nay). Trả về (Id đơn, Id phòng-đơn).</summary>
    public (int Reservation, int Room) SeedBooking(string reference, int? roomId = null, bool hold = false, int hotelId = 1, int partnerId = 0, int typeId = 0, DateTime? checkIn = null, int days = 2)
    {
        var reservation = Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", 1), ("PartnerId", partnerId == 0 ? Partner : partnerId), ("PartnerGroupId", Group),
            ("OrdererFullName", "Khách"), ("RentalType", 0), ("IsHold", hold ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var start = checkIn ?? Today.AddHours(14);
        var room = Base.SeedRaw("ReservationRoom", ("ReservationId", reservation), ("HotelId", hotelId), ("RoomTypeId", typeId == 0 ? Type : typeId), ("RoomId", roomId), ("Status", 1), ("RentalType", 0),
            ("CheckInTime", Text(start)), ("CheckOutTime", Text(start.Date.AddDays(days).AddHours(12))), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return (reservation, room);
    }

    public int SeedGuest(int roomId, int customerId, bool noIdDocument = false, DateTime? left = null, int hotelId = 1)
        => Base.SeedRaw("ReservationRoomCustomer", ("ReservationRoomId", roomId), ("HotelId", hotelId), ("CustomerId", customerId), ("CheckInTime", Text(Today.AddHours(14))),
            ("CheckOutTime", left is { } l ? Text(l) : null), ("NoIdDocument", noIdDocument ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    public long Reservations() => Base.Count("SELECT COUNT(*) FROM \"Reservation\"");
    public long ReservationRooms() => Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\"");
    public long Prices() => Base.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\"");
    public long Requests() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");
    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");
    public long Transactions() => Base.Count("SELECT COUNT(*) FROM \"Transaction\"");
    public long Moves() => Base.Count("SELECT COUNT(*) FROM \"RoomMoveHistory\"");
    public static string Dec(decimal value) => value.ToString("0.0###", CultureInfo.InvariantCulture);

    /// <summary>Gieo dòng giá một đêm của phòng-đơn (mặc định hiệu lực; giá 0 = đêm miễn tiền phòng ở VW-06).</summary>
    public int SeedPrice(int roomId, DateTime night, decimal price = 0, bool effective = true, int? physicalRoom = null, int status = 1, int hotelId = 1)
        => Base.SeedRaw("ReservationRoomPrice", ("ReservationRoomId", roomId), ("HotelId", hotelId), ("RoomId", physicalRoom), ("Date", Text(night.Date)), ("Price", Dec(price)),
            ("IsEffective", effective ? 1 : 0), ("IsNET", 1), ("Status", status), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo một giao dịch của Folio (vd <c>ROOM_DAY</c> một đêm, hoặc số dư bill) — chỉ để DỰNG tình huống; Reservation KHÔNG ghi bảng này.</summary>
    public int SeedTransaction(int reservationId, int? folioRoom, int? useRoom, decimal total, string? binding = null, DateTime? dateSystem = null, int page = 1, byte nature = 0, byte? paymentKind = null, int hotelId = 1)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", reservationId), ("FolioReservationRoomId", folioRoom), ("UseReservationRoomId", useRoom), ("ServiceId", 1), ("ServiceName", "Dịch vụ gieo"), ("BindingCode", binding),
            ("IsDiscountTrans", 0), ("Nature", nature), ("PaymentKind", paymentKind), ("IsCash", 0), ("BillType", 0), ("Page", page), ("Price", Dec(total)), ("Quantity", "1.0"), ("TaxRate", "0.0"),
            ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", Dec(total)), ("TotalService", "0.0"), ("TotalTax", "0.0"), ("Total", Dec(total)), ("IsNET", 0),
            ("DateSystem", Text((dateSystem ?? Today).Date)), ("PostMode", 0), ("HasRealCash", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo thêm một phòng-đơn vào đơn có sẵn (mặc định Booked, nhận hôm nay, 2 đêm).</summary>
    public int SeedRoom(int reservationId, int status = 1, int? roomId = null, DateTime? checkIn = null, int days = 2, int typeId = 0, int hotelId = 1, int rental = 0, int undo = 0)
    {
        var start = checkIn ?? Today.AddHours(14);
        return Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", typeId == 0 ? Type : typeId), ("RoomId", roomId), ("Status", status), ("RentalType", rental),
            ("CheckInTime", Text(start)), ("CheckOutTime", Text(start.Date.AddDays(days).AddHours(12))), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CheckInUndoCount", undo),
            ("ActualCheckInTime", status == 3 ? Text(start) : null), ("CreatedDate", Stamp), ("CreatedUser", 0));
    }

    /// <summary>Gieo một dịch vụ THANH TOÁN (loại Nature 1, <c>PaymentKind</c> = <paramref name="kind"/>) của khách sạn <paramref name="hotelId"/>; <paramref name="binding"/> ⇒ gán mã HSB đó. Trả Id dịch vụ.</summary>
    public int SeedPaymentService(string code, byte kind = 1, bool cash = false, bool requireRef = false, string? binding = null, bool active = true, int hotelId = 1)
    {
        var type = Base.SeedRaw("ServiceType", ("HotelId", hotelId), ("Code", "K" + code), ("Name", "Loại " + code), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", kind), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var id = Base.SeedRaw("Service", ("HotelId", hotelId), ("ServiceTypeId", type), ("Code", code), ("Name", "Phương thức " + code), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 0), ("BillType", 0),
            ("IsAllowEditPrice", 0), ("IsDiscountTrans", 0), ("IsCash", cash ? 1 : 0), ("RequirePaymentRef", requireRef ? 1 : 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));
        if (binding is not null)
            Base.SeedRaw("HotelServiceBinding", ("HotelId", hotelId), ("BindingCode", binding), ("ServiceId", id), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return id;
    }

    /// <summary>Gieo ca của người thao tác (<see cref="ActorId"/>) ở khách sạn 1: 0 = Mở, 1 = Đóng, 2 = Chờ duyệt đóng.</summary>
    public int SeedShift(int status = 0)
        => Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", ActorId), ("Status", status), ("OpenedAt", Text(Today.AddHours(8))), ("OpeningCash", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", ActorId));

    /// <summary>Gieo một dịch vụ doanh thu (mặc định IsNET) và gán mã <paramref name="binding"/> cho khách sạn 1.</summary>
    public int SeedBoundService(string code, string binding)
    {
        var type = Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "DV" + code), ("Name", "Dịch vụ " + code), ("Nature", 0), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var id = Base.SeedRaw("Service", ("Id", 9001), ("HotelId", 1), ("ServiceTypeId", type), ("Code", code), ("Name", "Phí " + code), ("Price", "0.0"), ("TaxRate", "0.0"), ("ServiceCharge", "0.0"), ("IsNET", 1), ("BillType", 0),
            ("IsAllowEditPrice", 1), ("IsDiscountTrans", 0), ("IsCash", 0), ("RequirePaymentRef", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Base.SeedRaw("HotelServiceBinding", ("HotelId", 1), ("BindingCode", binding), ("ServiceId", id), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return id;
    }
    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private void SeedHotel(int id, int departmentId)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        db.Set<HotelEntity>().Add(new HotelEntity
        {
            Id = id, Code = "H" + id, Name = "Khách sạn " + id, DepartmentMappingId = departmentId, SettingCheckInTime = "14:00", SettingCheckOutTime = "12:00", CreatedDate = Today,
        });
        db.SaveChanges();
    }

    public void Dispose()
    {
        foreach (var owned in _owned) owned.Dispose();
        _cache.Dispose();
        Base.Dispose();
    }
}
