using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Room;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Persistence;
using ApplicationUser = PTCore.Modules.Identity.Domain.ApplicationUser;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Giàn thử module Khiếu nại (MOD-13, #41): dùng lại giàn Folio (<see cref="FolioRig"/> — SQLite trong bộ nhớ, hai khách sạn, <c>FolioService</c> THẬT) rồi gieo loại khiếu nại, dịch vụ gán <c>COMPENSATION</c>, một khoản doanh thu 500.000 (bill của phòng-đơn chính, trang 1)
/// và số phòng 305. <see cref="ComplaintService"/> dựng bằng repository THẬT có phạm vi H1 trên CÙNG DbContext / giao dịch với <c>FolioService</c> (điểm nối <see cref="IFolioCompensationPoster"/> chạy trong giao dịch của khiếu nại);
/// chỉ khoá hàng là bản giả ghi lại thứ tự.
/// </summary>
public sealed class ComplaintRig : IDisposable
{
    /// <summary>Người dùng chủ (lễ tân).</summary>
    public const int Owner = FolioRig.Owner;

    /// <summary>Người dùng thứ hai.</summary>
    public const int Manager = FolioRig.Manager;

    /// <summary>Người dùng đã khoá ở lõi.</summary>
    public const int Locked = 99;

    /// <summary>Số khách còn nợ của bill chính lúc đầu.</summary>
    public const decimal Owed = 500_000m;

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public ComplaintRig()
    {
        Folio = new FolioRig();
        Category = SeedCategory(1, "ON", "Ồn ào", active: true);
        Category2 = SeedCategory(1, "VS", "Vệ sinh", active: true);
        InactiveCategory = SeedCategory(1, "CU", "Loại cũ", active: false);
        OtherHotelCategory = SeedCategory(2, "ON", "Ồn ào", active: true);
        CompensationService = Folio.SeedService(Folio.RevenueType, "DB", "Đền bù", net: true, binding: "COMPENSATION");
        Folio.SeedTransaction(Folio.Reservation, Folio.Room, Folio.WaterService, Owed);
        var (zone, floor, type) = Base.SeedBasics(1, "K");
        RoomId = Base.SeedRoom(1, zone, floor, type, "305");
        Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {RoomId} WHERE Id = {Folio.Room}");
        (OtherReservation, OtherRoom) = Folio.SeedOtherBooking(2, "BK-OTHER");
    }

    public FolioRig Folio { get; }

    public RoomServiceRig Base => Folio.Base;

    public int Reservation => Folio.Reservation;

    /// <summary>Phòng-đơn chính (Checkin) của đơn.</summary>
    public int ReservationRoom => Folio.Room;

    /// <summary>Phòng 305 gán cho phòng-đơn chính.</summary>
    public int RoomId { get; }

    public int Category { get; }

    public int Category2 { get; }

    public int InactiveCategory { get; }

    public int OtherHotelCategory { get; }

    public int CompensationService { get; }

    public int OtherReservation { get; }

    public int OtherRoom { get; }

    /// <summary>Người dùng của lõi (giả).</summary>
    public List<ApplicationUser> Users { get; } =
    [
        new() { Id = Owner, UserName = "letan", DisplayName = "Lễ tân 1" },
        new() { Id = Manager, UserName = "quanly", DisplayName = "Quản lý" },
        new() { Id = Locked, UserName = "nghi", DisplayName = "Đã nghỉ", IsLock = true },
    ];

    /// <summary>Dựng một «yêu cầu» của người dùng <paramref name="userId"/> ở khách sạn của đơn vị <paramref name="departmentId"/> — khiếu nại + Folio CÙNG DbContext.</summary>
    public ComplaintRequest Request(int userId = Owner, int departmentId = RoomServiceRig.Dept1, DateTime? systemDate = null)
    {
        var folio = Folio.Request(userId, departmentId, systemDate);
        var db = folio.Db;
        var hotel = folio.Hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var log = new ListLogger<ComplaintService>();
        var rowLock = new FakeComplaintRowLock(folio.Journal, () => db.Database.CurrentTransaction is not null,
            (id, ct) => db.Set<App.Modules.PMS.Domain.ComplaintCategory>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct));   // bộ lọc khách sạn trung tâm của DbContext giàn
        var transactions = new TransactionRepository(db, _cache, hotel);
        var service = new ComplaintService(
            log, new ComplaintRepository(db, _cache, hotel), rowLock, new ComplaintCategoryRepository(db, _cache, hotel), new ReservationRepository(db, _cache, hotel),
            new ReservationRoomRepository(db, _cache, hotel), new RoomRepository(db, _cache, hotel), new HotelServiceBindingRepository(db, _cache, hotel), new ServiceRepository(db, _cache, hotel),
            new HotelRepository(db, _cache), new CommandRequestRepository(db, _cache, hotel), hotel, new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel),
            folio.Service, new FolioTransactionView(transactions), folio.BalanceView, UserRepository(), new LogService(new LogRepository(db, _cache), user), user, folio.Transaction);
        return new ComplaintRequest(service, folio, rowLock, log);
    }

    /// <summary>Lệnh ghi khiếu nại mặc định (đơn chính, loại «Ồn ào», mức Trung bình).</summary>
    public CreateComplaintCommand Create(string requestId, int? category = null, int? reservation = null, int? reservationRoom = null, string? description = "Phòng ồn", EComplaintSeverity? severity = EComplaintSeverity.Medium, bool? confirm = null) => new()
    {
        ReservationId = reservation ?? Reservation, ComplaintCategoryId = category ?? Category, ReservationRoomId = reservationRoom, Severity = severity, Description = description, ConfirmDuplicate = confirm, RequestId = requestId,
    };

    /// <summary>Ghi một khiếu nại bằng dịch vụ thật; trả (mã, mốc).</summary>
    public async Task<(int Id, DateTime Stamp)> CreateAsync(string requestId, int? category = null, int? reservationRoom = null)
    {
        var response = await Request().Service.Create(Create(requestId, category, reservationRoom: reservationRoom, confirm: true));
        response.Status.Should().BeTrue(response.Message);
        return (response.Data.ComplaintId, response.Data.UpdatedDate!.Value);
    }

    /// <summary>Đọc trạng thái hiện tại (mã trạng thái, mốc, TransactionId, RefundTransactionId) qua dịch vụ chi tiết.</summary>
    public async Task<(EComplaintStatus Status, DateTime Stamp, int? Transaction, int? Refund)> StateAsync(int id)
    {
        var detail = await Request().Service.GetById(id);
        detail.Status.Should().BeTrue(detail.Message);
        return (detail.Data.Status, detail.Data.ExpectedUpdatedDate, detail.Data.TransactionId, detail.Data.RefundTransactionId);
    }

    /// <summary>Lệnh ghi đền bù (bill phòng-đơn chính trang 1, ngày hệ thống của giàn).</summary>
    public CompensateComplaintCommand Compensate(int id, EComplaintStatus status, DateTime stamp, decimal amount, string requestId, int? expectedTransaction = null, DateTime? expectedDate = null, int? folioRoom = -1) => new()
    {
        Id = id, ExpectedStatus = status, ExpectedUpdatedDate = stamp, ExpectedTransactionId = expectedTransaction, UseReservationRoomId = ReservationRoom,
        FolioReservationRoomId = folioRoom == -1 ? ReservationRoom : folioRoom, Page = 1, Amount = amount, Reason = "Phòng ồn, giảm giá", ExpectedDate = expectedDate ?? FolioRig.Today, RequestId = requestId,
    };

    /// <summary>Số giao dịch đền bù đã ghi.</summary>
    public long CompensationRows() => Base.Count("SELECT COUNT(*) FROM \"Transaction\" WHERE BindingCode = 'COMPENSATION'");

    /// <summary>Số dòng CommandRequest theo mã kết quả.</summary>
    public long Requests(string code) => Base.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultCode = '{code}'");

    /// <summary>Gieo thẳng một khiếu nại (cho khách sạn khác / dữ liệu cạnh biên).</summary>
    public int SeedComplaint(int hotelId, int reservationId, int categoryId, byte status = 0, int? transactionId = null, int? assigned = null, string description = "Mô tả", byte severity = 1, string created = Stamp)
        => Base.SeedRaw("Complaint", ("HotelId", hotelId), ("ReservationId", reservationId), ("ComplaintCategoryId", categoryId), ("Severity", severity), ("Description", description), ("Status", status),
            ("TransactionId", transactionId), ("AssignedUserId", assigned), ("ResolvedNote", status == 1 ? "Đã xử lý" : null), ("ResolvedDate", status == 1 ? Stamp : null), ("CreatedDate", created), ("CreatedUser", Owner));

    private int SeedCategory(int hotelId, string code, string name, bool active)
        => Base.SeedRaw("ComplaintCategory", ("HotelId", hotelId), ("Code", code), ("Name", name), ("Status", active ? 1 : 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    private IUserRepository UserRepository()
    {
        var mock = new Mock<IUserRepository>();
        mock.Setup(x => x.AnyAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _) => Users.Any(p.Compile()));
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<ApplicationUser, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((Expression<Func<ApplicationUser, bool>> p, CancellationToken _, bool _) => Users.Where(p.Compile()).ToList());
        mock.Setup(x => x.SearchTopAsync(It.IsAny<int>(), It.IsAny<Expression<Func<ApplicationUser, bool>>?>(), It.IsAny<Func<IQueryable<ApplicationUser>, IOrderedQueryable<ApplicationUser>>?>(),
                It.IsAny<Expression<Func<ApplicationUser, ApplicationUser>>?>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync((int top, Expression<Func<ApplicationUser, bool>>? p, Func<IQueryable<ApplicationUser>, IOrderedQueryable<ApplicationUser>>? _, Expression<Func<ApplicationUser, ApplicationUser>>? _, CancellationToken _, bool _)
                => Users.Where(p is null ? _ => true : p.Compile()).Take(top).ToList());
        return mock.Object;
    }

    public void Dispose() => Folio.Dispose();
}
