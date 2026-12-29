using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.Shift;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Giàn thử module Folio (MOD-08, #31): dùng lại giàn của Ca làm việc (<see cref="ShiftRig"/> — SQLite trong bộ nhớ, hai khách sạn, <c>ShiftService</c> THẬT để mở / đóng ca) rồi gieo thêm ngày hệ thống, loại dịch vụ, dịch vụ, đơn và phòng-đơn;
/// <see cref="FolioService"/> dựng bằng repository THẬT có phạm vi H1 trên cùng kết nối; chỉ khoá hàng TX-05 / TX-07 là bản giả ghi lại thứ tự.
/// </summary>
public sealed class FolioRig : IDisposable
{
    public const int Owner = ShiftRig.Owner;

    public const int Manager = ShiftRig.Manager;

    public static readonly DateTime Today = new(2026, 11, 21);

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public FolioRig()
    {
        Shift = new ShiftRig();
        Base.SeedRaw("TimeSystem", ("HotelId", 1), ("Date", Text(Today)));
        var group = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "LE"), ("Name", "Khách lẻ"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        Partner = Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", "KL"), ("Name", "Khách lẻ"), ("IsDefault", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PayType = Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "TT"), ("Name", "Thanh toán"), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        RevenueType = Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "DV"), ("Name", "Dịch vụ"), ("Nature", 0), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        CashService = SeedService(PayType, "TM", "Tiền mặt", isCash: true);
        CardService = SeedService(PayType, "CK", "Chuyển khoản", isCash: false);
        WaterService = SeedService(RevenueType, "NUOC", "Nước suối", isCash: false, price: 20_000m);
        (Reservation, Room) = SeedBooking();
    }

    public ShiftRig Shift { get; }

    public RoomServiceRig Base => Shift.Base;

    public int Partner { get; }

    public int PayType { get; }

    public int RevenueType { get; }

    public int CashService { get; }

    public int CardService { get; }

    public int WaterService { get; }

    public int Reservation { get; }

    public int Room { get; }

    /// <summary>Dựng một «yêu cầu» của người dùng <paramref name="userId"/> ở khách sạn của đơn vị <paramref name="departmentId"/>.</summary>
    /// <param name="hourPrices">ĐỢT 3: VW-08 giá giờ (bản giả của test); null ⇒ biến thể ROOM_HOUR báo «chưa cấu hình».</param>
    /// <param name="earlyLatePrices">ĐỢT 3: VW-08 phụ phí (bản giả của test).</param>
    /// <param name="allocationCheck">ĐỢT 3: kiểm phân bổ phiếu thu #32 (bản giả của test).</param>
    /// <param name="invoiceGate">GATE-09 phần hoá đơn (bản giả của test); null ⇒ không kiểm.</param>
    /// <param name="realPrices">true ⇒ VW-08 giá giờ và phụ phí là bản THẬT trên cùng CSDL (bỏ qua hai bản giả).</param>
    /// <param name="interceptor">Chen vào câu SQL của yêu cầu này (đếm truy vấn).</param>
    public FolioRequest Request(int userId = Owner, int departmentId = RoomServiceRig.Dept1, DateTime? systemDate = null, IHourPriceLookup? hourPrices = null, IEarlyLatePriceLookup? earlyLatePrices = null,
        IPartnerReceiptAllocationCheck? allocationCheck = null, IFolioStockSink? stockSink = null, Func<ICommandRequestRepository, ICommandRequestRepository>? wrapCommandRequests = null, IFolioInvoiceLockGate? invoiceGate = null,
        bool realPrices = false, IInterceptor? interceptor = null)
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection);
        if (interceptor is not null)
            options.AddInterceptors(interceptor);
        var db = new ProbeOperationalContext(options.Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        IUserMappingService users = new NoOpUserMappingService();
        var response = new ResponseService(mapper, users);
        var serviceLog = new ListLogger<FolioService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var locks = new FakeFolioRowLock(journal, InTransaction, systemDate ?? Today);

        if (realPrices)
        {
            var settings = new TicketPriceHourSettingRepository(db, _cache, hotel);
            var types = new RoomTypeRepository(db, _cache, hotel);
            var groups = new PartnerGroupRepository(db, _cache, hotel);
            hourPrices = new HourPriceLookup(new TicketPriceForHourRepository(db, _cache, hotel), new TicketPriceForHourItemRepository(db, _cache), settings, new TicketPriceForDayRepository(db, _cache, hotel), types, groups, new HotelRepository(db, _cache), hotel);
            earlyLatePrices = new EarlyLatePriceLookup(new TicketPriceEALCheckInRepository(db, _cache, hotel), new TicketPriceEALCheckInItemRepository(db, _cache), settings, types, groups, new HotelRepository(db, _cache));
        }

        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservationRepo = new ReservationRepository(db, _cache, hotel);
        var roomRepo = new ReservationRoomRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var balanceView = new FolioBalanceView(transactions, reservationRepo, roomRepo, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var gate = new FolioCheckoutGate(transactions, roomRepo, balanceView, new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel));
        var service = new FolioService(
            serviceLog, transactions, new TransactionItemRepository(db, _cache, hotel), new FolioPageInfoRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), locks,
            new ReservationRepository(db, _cache, hotel), new ReservationRoomRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel),
            new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new ProductsServiceRepository(db, _cache),
            new WarehouseRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel), new HotelRepository(db, _cache), (wrapCommandRequests ?? (x => x))(new CommandRequestRepository(db, _cache, hotel)), hotel,
            timeView, logService, response, user, transaction, users, balanceView, gate,
            stockSink: stockSink, allocationCheck: allocationCheck, batches: new BatchOperationRepository(db, _cache, hotel), batchItems: new BatchOperationItemRepository(db, _cache),
            hourPrices: hourPrices, earlyLatePrices: earlyLatePrices, roomPrices: new ReservationRoomPriceRepository(db, _cache, hotel), floors: new FloorRepository(db, _cache, hotel), stockMovements: new StockMovementRepository(db, _cache, hotel), units: new UnitRepository(db, _cache, hotel), invoiceLockGate: invoiceGate);
        return new FolioRequest(db, hotel, service, new TransactionCashReader(transactions), locks, transaction, journal, serviceLog, balanceView, gate);
    }

    /// <summary>Lệnh ghi thanh toán với <c>ExpectedDate</c> = ngày hệ thống của giàn.</summary>
    public PostFolioPaymentCommand Payment(int serviceId, decimal amount, byte kind = 0, string requestId = "pay-1", int? folioRoom = -1, int page = 1, string? paymentRef = null) => new()
    {
        ReservationId = Reservation, Kind = kind, ServiceId = serviceId, FolioReservationRoomId = folioRoom == -1 ? Room : folioRoom, Page = page, Amount = amount, PaymentRef = paymentRef,
        ExpectedDate = Today, RequestId = requestId,
    };

    /// <summary>Lệnh huỷ các giao dịch <paramref name="ids"/> với <c>ExpectedDate</c> = ngày hệ thống của giàn.</summary>
    public CancelFolioTransactionCommand Cancel(string requestId, string reason, params int[] ids) => new()
    {
        ReservationId = Reservation, TransactionIds = [.. ids], Reason = reason, ExpectedDate = Today, RequestId = requestId,
    };

    public long Transactions() => Base.Count("SELECT COUNT(*) FROM \"Transaction\"");

    public long Requests() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>Gieo một dịch vụ của khách sạn <paramref name="hotelId"/>; mã gán đặc biệt (nếu có) gieo kèm <c>HotelServiceBinding</c>.</summary>
    public int SeedService(int typeId, string code, string name, bool isCash = false, decimal price = 0, decimal tax = 0, decimal charge = 0, bool net = false, bool discount = false, bool editPrice = false,
        bool billItems = false, bool requireRef = false, string? binding = null, int hotelId = 1, string? validTo = null)
    {
        var id = Base.SeedRaw("Service", ("HotelId", hotelId), ("ServiceTypeId", typeId), ("Code", code), ("Name", name), ("Price", Num(price)), ("TaxRate", Num(tax)),
            ("ServiceCharge", Num(charge)), ("IsNET", net ? 1 : 0), ("BillType", billItems ? 1 : 0), ("IsAllowEditPrice", editPrice ? 1 : 0), ("IsDiscountTrans", discount ? 1 : 0), ("IsCash", isCash ? 1 : 0),
            ("RequirePaymentRef", requireRef ? 1 : 0), ("Status", 1), ("ValidTo", validTo), ("CreatedDate", Stamp), ("CreatedUser", 0));
        if (binding is not null)
            Base.SeedRaw("HotelServiceBinding", ("HotelId", hotelId), ("BindingCode", binding), ("ServiceId", id), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return id;
    }

    /// <summary>Gieo một sản phẩm (và liên kết với <paramref name="serviceId"/> nếu có).</summary>
    public int SeedProduct(string code, string name, decimal price, int? serviceId = null, int hotelId = 1)
    {
        var id = Base.SeedRaw("Product", ("HotelId", hotelId), ("Code", code), ("Name", name), ("UnitId", 0), ("Price", Num(price)), ("ImportPrice", "0.0"), ("UseWarehouse", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        if (serviceId is { } service)
            Base.SeedRaw("ProductsService", ("ProductId", id), ("ServiceId", service));
        return id;
    }

    /// <summary>Gieo thêm một phòng-đơn của đơn <paramref name="reservationId"/> (mặc định Checkin).</summary>
    public int SeedRoom(int reservationId, int status = 3, int hotelId = 1)
        => Base.SeedRaw("ReservationRoom", ("ReservationId", reservationId), ("HotelId", hotelId), ("RoomTypeId", 0), ("Status", status), ("RentalType", 0), ("CheckInTime", Text(Today.AddHours(14))),
            ("CheckOutTime", Text(Today.AddDays(2).AddHours(12))), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo một đơn + một phòng-đơn của khách sạn <paramref name="hotelId"/>.</summary>
    public (int Reservation, int Room) SeedOtherBooking(int hotelId, string reference)
    {
        var reservation = Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", 3), ("PartnerId", 0), ("PartnerGroupId", 0), ("OrdererFullName", "Khách"), ("RentalType", 0), ("IsHold", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return (reservation, SeedRoom(reservation, 3, hotelId));
    }

    /// <summary>Gieo thẳng một giao dịch Revenue (đồng thời <paramref name="dateSystem"/> tuỳ ý) để dựng ca cạnh biên.</summary>
    public int SeedTransaction(int reservationId, int? folioRoom, int serviceId, decimal total, int hotelId = 1, int page = 1, string dateSystem = "2026-11-21 00:00:00", byte nature = 0, byte? paymentKind = null, int? useRoom = null,
        string? bindingCode = null, byte? postMode = null, int? referentId = null, byte? referentType = null, string createdDate = Stamp, bool isDiscount = false, int? shiftId = null, bool isCash = false)
        => Base.SeedRaw("Transaction", ("HotelId", hotelId), ("ReservationId", reservationId), ("FolioReservationRoomId", folioRoom), ("UseReservationRoomId", useRoom), ("ServiceId", serviceId), ("ServiceName", "Dịch vụ gieo"), ("BindingCode", bindingCode),
            ("IsDiscountTrans", isDiscount ? 1 : 0), ("Nature", nature), ("PaymentKind", paymentKind), ("ReferentId", referentId), ("ReferentType", referentType), ("ShiftId", shiftId),
            ("IsCash", isCash ? 1 : 0), ("BillType", 0), ("Page", page), ("Price", Num(total)), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", Num(total)), ("TotalService", "0.0"),
            ("TotalTax", "0.0"), ("Total", Num(total)), ("IsNET", 0), ("DateSystem", dateSystem), ("PostMode", postMode ?? 0), ("HasRealCash", 1), ("CreatedDate", createdDate), ("CreatedUser", 0));

    /// <summary>Lệnh ghi dịch vụ doanh thu (mặc định Folio của phòng-đơn chính, trang 1).</summary>
    public PostFolioServiceCommand Service(int serviceId, decimal quantity, string requestId, DateTime? expected = null, int? folioRoom = -1, int page = 1, decimal? discountRate = null, List<FolioProductLine>? products = null) => new()
    {
        ReservationId = Reservation, ServiceId = serviceId, FolioReservationRoomId = folioRoom == -1 ? Room : folioRoom, Page = page, Quantity = products is null ? quantity : null, Products = products,
        DiscountRate = discountRate, ExpectedDate = expected ?? Today, RequestId = requestId,
    };

    /// <summary>Gieo một dịch vụ thanh toán thuộc loại dịch vụ riêng (<c>PaymentKind</c> = <paramref name="kind"/>) và trả Id dịch vụ.</summary>
    public int SeedPaymentService(string code, byte kind, bool cash = false, bool requireRef = false)
    {
        var type = Base.SeedRaw("ServiceType", ("HotelId", 1), ("Code", "K" + code), ("Name", "Loại " + code), ("Nature", 1), ("RequireRoom", 0), ("PaymentKind", kind), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return SeedService(type, code, "Phương thức " + code, isCash: cash, requireRef: requireRef);
    }

    /// <summary>Lệnh chuyển trang (<paramref name="targetPage"/>) hoặc chuyển Folio (<paramref name="targetFolio"/>: 0 = MAIN); <c>ExpectedDate</c> = ngày hệ thống của giàn.</summary>
    public MoveFolioTransactionCommand Move(string requestId, string mode, int? targetPage, int? targetFolio, params int[] ids) => new()
    {
        ReservationId = Reservation, TransactionIds = [.. ids], Mode = mode, TargetPage = targetPage, TargetFolioKey = targetFolio, ExpectedDate = Today, RequestId = requestId,
    };

    /// <summary>Lệnh thanh toán thay khách bỏ đi vào bill (Folio của phòng-đơn chính, trang <paramref name="page"/>).</summary>
    public PostFolioPaymentOnBehalfCommand OnBehalf(int serviceId, decimal amount, string requestId, string? reason = "Khách bỏ đi", int page = 1, int? folioRoom = -1, string? paymentRef = null) => new()
    {
        ReservationId = Reservation, ServiceId = serviceId, FolioReservationRoomId = folioRoom == -1 ? Room : folioRoom, Page = page, Amount = amount, PaymentRef = paymentRef, Reason = reason, ExpectedDate = Today, RequestId = requestId,
    };

    /// <summary>Lệnh thanh toán các bill còn số dư; mỗi cặp là (Folio, trang, số dư kỳ vọng).</summary>
    public PostFolioPaymentAllBillsCommand PayAll(string requestId, int? paymentService, int? refundService, params (int? Folio, int Page, decimal Balance)[] bills) => new()
    {
        ReservationId = Reservation, PaymentServiceId = paymentService, RefundServiceId = refundService, ExpectedDate = Today, RequestId = requestId,
        ExpectedBillBalances = [.. bills.Select(x => new FolioExpectedBill { FolioReservationRoomId = x.Folio, Page = x.Page, Balance = x.Balance })],
    };

    public static string Num(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private (int Reservation, int Room) SeedBooking()
    {
        var reservation = Base.SeedRaw("Reservation", ("HotelId", 1), ("BookingReference", "BK-1"), ("Status", 3), ("PartnerId", Partner), ("PartnerGroupId", 0), ("OrdererFullName", "Khách"),
            ("RentalType", 0), ("IsHold", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var room = Base.SeedRaw("ReservationRoom", ("ReservationId", reservation), ("HotelId", 1), ("RoomTypeId", 0), ("Status", 3), ("RentalType", 0), ("CheckInTime", Text(Today.AddHours(14))),
            ("CheckOutTime", Text(Today.AddDays(2).AddHours(12))), ("Adults", 1), ("IsDefaultPrice", 1), ("Price", "0.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));
        return (reservation, room);
    }

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Shift.Dispose();
    }
}
