using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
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
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.PartnerReceipt;

/// <summary>
/// Giàn thử Thu công nợ đối tác (#32): dùng lại giàn Folio (<see cref="FolioRig"/> — SQLite trong bộ nhớ, hai khách sạn, ngày hệ thống, loại / dịch vụ thanh toán) rồi gieo đối tác, đơn của đối tác và giao dịch Receivable.
/// <see cref="PartnerReceiptService"/> dựng bằng repository THẬT có phạm vi H1 và <see cref="FolioReceivableView"/> THẬT (điểm nối Folio); chỉ khoá hàng là bản giả ghi thứ tự.
/// </summary>
public sealed class PartnerReceiptRig : IDisposable
{
    public static readonly DateTime Today = FolioRig.Today;

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public PartnerReceiptRig()
    {
        Folio = new FolioRig();
        Group = Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "DN"), ("Name", "Doanh nghiệp"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var group2 = Base.SeedRaw("PartnerGroup", ("HotelId", 2), ("Code", "DN2"), ("Name", "Doanh nghiệp 2"), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        PartnerA = SeedPartner("C0123", "Công ty ABC");
        PartnerB = SeedPartner("C0099", "Công ty XYZ");
        PartnerOther = Base.SeedRaw("Partner", ("HotelId", 2), ("PartnerGroupId", group2), ("Code", "H2"), ("Name", "Đối tác KS2"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        ReceivableService = Folio.SeedPaymentService("CN", 3);
        TransferService = Folio.CardService;
        RefService = Folio.SeedPaymentService("TT2", 0, requireRef: true);
        DepositService = Folio.SeedPaymentService("DC", 1);
    }

    public FolioRig Folio { get; }

    public RoomServiceRig Base => Folio.Base;

    public int Group { get; }

    /// <summary>Đối tác mặc định Khách lẻ (do giàn Folio gieo).</summary>
    public int DefaultPartner => Folio.Partner;

    public int PartnerA { get; }

    public int PartnerB { get; }

    /// <summary>Đối tác của khách sạn 2.</summary>
    public int PartnerOther { get; }

    public int ReceivableService { get; }

    /// <summary>Chuyển khoản — Payment không tiền mặt, không bắt buộc mã.</summary>
    public int TransferService { get; }

    /// <summary>Payment không tiền mặt, BẮT BUỘC mã tham chiếu.</summary>
    public int RefService { get; }

    /// <summary>Dịch vụ Đặt cọc (không chọn được).</summary>
    public int DepositService { get; }

    /// <summary>Dựng một «yêu cầu» của người dùng ở khách sạn của đơn vị <paramref name="departmentId"/>.</summary>
    public PartnerReceiptRequest Request(int userId = FolioRig.Owner, int departmentId = RoomServiceRig.Dept1, DateTime? systemDate = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        var serviceLog = new ListLogger<PartnerReceiptService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var locks = new FakePartnerReceiptRowLock(journal, InTransaction, systemDate ?? Today);
        var folioLocks = new FakeFolioRowLock(journal, InTransaction, systemDate ?? Today);

        var receipts = new PartnerReceiptRepository(db, _cache, hotel);
        var allocations = new PartnerReceiptAllocationRepository(db, _cache, hotel);
        var partners = new PartnerRepository(db, _cache, hotel);
        var receivables = new FolioReceivableView(new TransactionRepository(db, _cache, hotel), new ReservationRepository(db, _cache, hotel), folioLocks);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var export = new Mock<IExportService>();
        export.Setup(x => x.ExportRowsAsync(It.IsAny<IReadOnlyList<It.IsAnyType>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(APIResponseWith<ExportFileDto>.StatusOk(new ExportFileDto { FileName = "x.xlsx", Content = [1] }));
        var service = new PartnerReceiptService(
            serviceLog, receipts, allocations, locks, receivables, partners, new ServiceRepository(db, _cache, hotel), new ServiceTypeRepository(db, _cache, hotel), timeView,
            new CommandRequestRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, logService, user, transaction, new NoOpUserMappingService(), export.Object);
        var view = new PartnerDebtView(receivables, partners, receipts, allocations, timeView);
        return new PartnerReceiptRequest(db, hotel, service, locks, folioLocks, journal, serviceLog, view, new PartnerReceiptAllocationCheck(receipts, allocations), export);
    }

    /// <summary>
    /// <see cref="FolioService"/> THẬT (cùng cách dựng của <see cref="FolioRig.Request"/>) để thử R-08-11-39 qua lệnh Huỷ giao dịch của Folio; <paramref name="withCheck"/> = false ⇒ không tiêm
    /// <see cref="IPartnerReceiptAllocationCheck"/> (đối chứng đột biến «bỏ kiểm»); <paramref name="withDebtCheck"/> = false ⇒ không tiêm <see cref="IPartnerDebtCancelCheck"/> (R-08-11-54, cùng cách đối chứng).
    /// </summary>
    public FolioService FolioCancelService(bool withCheck = true, bool withDebtCheck = true)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(RoomServiceRig.Dept1), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var user = new FakeCurrentUserService(RoomServiceRig.Dept1) { UserId = FolioRig.Owner };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        IUserMappingService users = new NoOpUserMappingService();
        var response = new ResponseService(PTCoreMapping.CreateMapper(new PmsMappingProfile()), users);
        var locks = new FakeFolioRowLock([], () => db.Database.CurrentTransaction is not null, Today);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservationRepo = new ReservationRepository(db, _cache, hotel);
        var roomRepo = new ReservationRoomRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel);
        var balanceView = new FolioBalanceView(transactions, reservationRepo, roomRepo, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);
        var gate = new FolioCheckoutGate(transactions, roomRepo, balanceView, new HotelRepository(db, _cache), new HotelServiceBindingRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel));
        var check = withCheck ? new PartnerReceiptAllocationCheck(new PartnerReceiptRepository(db, _cache, hotel), new PartnerReceiptAllocationRepository(db, _cache, hotel)) : null;
        var debtCheck = withDebtCheck
            ? new PartnerDebtCancelCheck(new FolioReceivableView(transactions, reservationRepo, locks), new PartnerReceiptRepository(db, _cache, hotel), new PartnerReceiptAllocationRepository(db, _cache, hotel))
            : null;
        return new FolioService(
            new ListLogger<FolioService>(), transactions, new TransactionItemRepository(db, _cache, hotel), new FolioPageInfoRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), locks,
            reservationRepo, roomRepo, new RoomRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel),
            new ServiceTypeRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new ProductRepository(db, _cache, hotel), new ProductsServiceRepository(db, _cache),
            new WarehouseRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel), new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel,
            timeView, logService, response, user, transaction, users, balanceView, gate, stockSink: null, allocationCheck: check, partnerDebtCheck: debtCheck);
    }

    /// <summary><see cref="PartnerDebtCancelCheck"/> THẬT (R-08-11-54) trên CÙNG CSDL của giàn — gọi thẳng để thử hợp đồng của kiểm (đầu vào có dòng đã huỷ, nhiều đối tác) ngoài đường lệnh Huỷ của Folio.</summary>
    public PartnerDebtCancelCheck DebtCancelCheck()
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(RoomServiceRig.Dept1), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;
        var locks = new FakeFolioRowLock([], () => db.Database.CurrentTransaction is not null, Today);
        var transactions = new TransactionRepository(db, _cache, hotel);
        return new PartnerDebtCancelCheck(new FolioReceivableView(transactions, new ReservationRepository(db, _cache, hotel), locks), new PartnerReceiptRepository(db, _cache, hotel), new PartnerReceiptAllocationRepository(db, _cache, hotel));
    }

    /// <summary>Gieo một đối tác của khách sạn 1.</summary>
    public int SeedPartner(string code, string name, bool active = true, bool isDefault = false)
        => Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", Group), ("Code", code), ("Name", name), ("IsDefault", isDefault ? 1 : 0), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo một đơn của đối tác <paramref name="partnerId"/>.</summary>
    public int SeedOrder(int partnerId, string reference, int hotelId = 1)
        => Base.SeedRaw("Reservation", ("HotelId", hotelId), ("BookingReference", reference), ("Status", 4), ("PartnerId", partnerId), ("PartnerGroupId", Group), ("OrdererFullName", "Khách"), ("RentalType", 0), ("IsHold", 0),
            ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Gieo một giao dịch Receivable GỐC số tiền <paramref name="amount"/> (Total âm) ngày <paramref name="date"/>.</summary>
    public int SeedReceivable(int reservationId, decimal amount, DateTime date, int hotelId = 1, int page = 1)
        => Folio.SeedTransaction(reservationId, null, ReceivableService, -amount, hotelId, page, FolioRig.Text(date), nature: 1, paymentKind: 3);

    /// <summary>Gieo dòng đối ứng đảo dấu (F-08-08) của Receivable <paramref name="rootId"/> ngày <paramref name="date"/>.</summary>
    public int SeedCounter(int reservationId, int rootId, decimal amount, DateTime date)
        => Folio.SeedTransaction(reservationId, null, ReceivableService, amount, 1, 1, FolioRig.Text(date), nature: 1, paymentKind: 3, referentId: rootId, referentType: 2);

    /// <summary>Lệnh lập phiếu với <c>ExpectedDate</c> = ngày hệ thống của giàn.</summary>
    public CreatePartnerReceiptCommand Create(int partnerId, decimal? amount, string requestId, int? serviceId = null, string? paymentRef = null, params (int Tx, decimal Amount)[] allocations) => new()
    {
        PartnerId = partnerId, ServiceId = serviceId ?? TransferService, Amount = amount, PaymentRef = paymentRef, Note = "Thu công nợ",
        Allocations = allocations.Select(x => new PartnerReceiptAllocationInput { TransactionId = x.Tx, Amount = x.Amount }).ToList(), ExpectedDate = Today, RequestId = requestId,
    };

    /// <summary>Lệnh đảo phiếu.</summary>
    public static ReversePartnerReceiptCommand Reverse(int receiptId, string requestId, string? reason = "Ghi nhầm số tiền") => new()
    {
        ReceiptId = receiptId, Reason = reason, ExpectedDate = Today, RequestId = requestId,
    };

    public long Receipts() => Base.Count("SELECT COUNT(*) FROM \"PartnerReceipt\"");

    public long Allocations() => Base.Count("SELECT COUNT(*) FROM \"PartnerReceiptAllocation\"");

    public long Transactions() => Base.Count("SELECT COUNT(*) FROM \"Transaction\"");

    public long Requests(string requestId) => Base.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = '{requestId}'");

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Folio.Dispose();
    }
}
