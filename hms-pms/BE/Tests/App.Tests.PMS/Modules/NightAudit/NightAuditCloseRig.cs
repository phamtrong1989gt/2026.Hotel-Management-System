using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Folio;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.Shift;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// Giàn thử Đóng ngày / Mở lại ngày / Nhật ký (MOD-11 đợt 2): dùng lại <see cref="FolioRig"/> (SQLite trong bộ nhớ, hai khách sạn, <c>TimeSystem</c> khách sạn 1 = <see cref="Today"/>, một đơn + phòng-đơn) và dựng
/// <see cref="NightAuditService"/> bằng repository THẬT có phạm vi H1 + các kiểm THẬT của MOD-06 / MOD-08 / MOD-10 (cùng lớp đăng ký ở <c>PmsModule</c>). Chỉ giả: khoá TX-08 (SQLite không có gợi ý khoá),
/// bộ phát sự kiện (ghi lại), đồng hồ UTC+7. Kiểm của module CHƯA sinh được thay bằng <see cref="StubNightAuditCheck"/> đạt khi <c>fullCoverage</c> (để NA-32 không chặn).
/// Mặc định phòng-đơn của <see cref="FolioRig"/> được đưa về <c>Checkout</c> từ ngày trước (không vướng NA-02 / NA-06 / NA-07) — test nào cần vướng thì tự gieo.
/// </summary>
public sealed class NightAuditCloseRig : IDisposable
{
    /// <summary>Ngày hệ thống khởi đầu của khách sạn 1.</summary>
    public static readonly DateTime Today = FolioRig.Today;

    /// <summary>Người dùng mặc định (lễ tân ca đêm).</summary>
    public const int Owner = FolioRig.Owner;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly IDistributedCache _distributed = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly List<IDisposable> _owned = [];

    /// <summary>Dựng giàn.</summary>
    public NightAuditCloseRig()
    {
        Folio = new FolioRig();
        Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4, StatusDateSystem = '{Today.AddDays(-1):yyyy-MM-dd}' WHERE Id = {Folio.Room}");
        Base.Execute($"UPDATE \"Reservation\" SET Status = 4 WHERE Id = {Folio.Reservation}");
    }

    /// <summary>Giàn Folio bên dưới.</summary>
    public FolioRig Folio { get; }

    /// <summary>Giàn gốc (kết nối, gieo dữ liệu).</summary>
    public RoomServiceRig Base => Folio.Base;

    /// <summary>
    /// Một «yêu cầu»: dịch vụ MOD-11 của người dùng <paramref name="userId"/> ở đơn vị <paramref name="departmentId"/>; giờ UTC+7 = <paramref name="now"/> (mặc định 02:00 ngày D + 1 ⇒ không vướng NA-01 / NA-37).
    /// </summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="fullCoverage">Thêm kiểm giả đạt cho mọi cặp bắt buộc chưa có kiểm thật.</param>
    /// <param name="extra">Kiểm thêm (giả).</param>
    /// <param name="now">Giờ UTC+7.</param>
    /// <param name="declaration">Đăng ký thêm kiểm THẬT KHAI_BAO_CO_DU_LIEU của MOD-07 (GATE-06 Sửa ngày — A-138 (1)).</param>
    /// <param name="cancelAfterCommit">Nguồn token sẽ bị huỷ NGAY SAU commit TX-08 (giả client đóng tab sau khi ngày đã đóng); null = không huỷ.</param>
    /// <returns>Yêu cầu.</returns>
    public NightAuditCloseRequest Request(int userId = Owner, int departmentId = RoomServiceRig.Dept1, bool fullCoverage = true, IEnumerable<INightAuditCheck>? extra = null, DateTime? now = null, bool declaration = false,
        CancellationTokenSource? cancelAfterCommit = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        IUserMappingService users = new NoOpUserMappingService();
        ITransactionExecutor transaction = new TransactionExecutor(db);
        if (cancelAfterCommit is not null)
            transaction = new CancelAfterCommitTransactionExecutor(transaction, cancelAfterCommit);
        bool InTransaction() => db.Database.CurrentTransaction is not null;

        var timeSystems = new TimeSystemRepository(db, _cache, hotel);
        var timeView = new TimeSystemView(timeSystems, hotel);
        var transactions = new TransactionRepository(db, _cache, hotel);
        var reservations = new ReservationRepository(db, _cache, hotel);
        var reservationRooms = new ReservationRoomRepository(db, _cache, hotel);
        var rooms = new RoomRepository(db, _cache, hotel);
        var balanceView = new FolioBalanceView(transactions, reservations, reservationRooms, new ReservationRoomPriceRepository(db, _cache, hotel), new FolioSettingRepository(db, _cache, hotel), timeView);

        var checks = new List<INightAuditCheck>
        {
            new ReservationDueCheckoutNightAuditCheck(reservationRooms, reservations, rooms),
            new ReservationNotArrivedNightAuditCheck(reservationRooms, reservations, rooms),
            new ReservationHoldExpiredNightAuditCheck(reservationRooms, reservations),
            new ReservationNewDayReopenCheck(reservationRooms, reservations, rooms),
            new FolioRoomChargeNightAuditCheck(reservationRooms, transactions, new ReservationRoomPriceRepository(db, _cache, hotel), rooms, reservations),
            new FolioClosedOrderBalanceNightAuditCheck(reservationRooms, reservations, balanceView, rooms, transactions),
            new FolioSealNightAuditCheck(transactions),
            new FolioNewDayReopenCheck(transactions, new PartnerReceiptRepository(db, _cache, hotel)),
            new ShiftOpenNightAuditCheck(new ShiftRepository(db, _cache, hotel), users),
        };
        // 12 kiểm MOD-06 / MOD-08 bổ sung — bản thật, đúng tổ hợp đăng ký của PmsModule.
        var prices = new ReservationRoomPriceRepository(db, _cache, hotel);
        var services = new ServiceRepository(db, _cache, hotel);
        var receipts = new PartnerReceiptRepository(db, _cache, hotel);
        var bindings = new HotelServiceBindingRepository(db, _cache, hotel);
        checks.AddRange(
        [
            new FolioDuplicateRoomChargeNightAuditCheck(transactions, reservationRooms, reservations, rooms),
            new FolioWrongAmountNightAuditCheck(transactions, reservations),
            new FolioCancelPairNightAuditCheck(transactions, reservations, reservationRooms, rooms),
            new FolioCrossReferenceNightAuditCheck(transactions, new TransactionItemRepository(db, _cache, hotel), reservations, reservationRooms, services,
                new ProductRepository(db, _cache, hotel), new ShiftRepository(db, _cache, hotel)),
            new FolioFinalRoomNightAuditCheck(transactions, reservationRooms, prices, reservations, rooms, balanceView),
            new FolioClosedOrderTransactionNightAuditCheck(transactions, reservationRooms, reservations, balanceView, rooms),
            new FolioWrongDateNightAuditCheck(transactions, receipts, reservations),
            new FolioRoomPriceMismatchNightAuditCheck(transactions, prices, reservations),
            new FolioPartnerDebtMismatchNightAuditCheck(transactions, receipts, new PartnerReceiptAllocationRepository(db, _cache, hotel), new PartnerRepository(db, _cache, hotel), reservations),
            new FolioRoomDayBindingNightAuditCheck(bindings, services, reservationRooms, transactions, prices),
            new ReservationRoomConflictNightAuditCheck(reservationRooms, reservations, rooms, new RoomBlockRepository(db, _cache, hotel), new HotelRepository(db, _cache)),
            new ReservationStatusMismatchNightAuditCheck(reservations, reservationRooms),
        ]);
        if (declaration)
            checks.Add(new DeclarationSetDateCheck(new StayDeclarationRepository(db, _cache, hotel), reservations));

        if (fullCoverage)
        {
            var present = checks.Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).ToHashSet();
            checks.AddRange(NightAuditRules.RequiredClosePairs.Where(x => !present.Contains(x)).Select(x => new StubNightAuditCheck(x.CheckCode, x.Module)));
        }

        if (extra is not null)
            checks.AddRange(extra);

        var rowLock = new FakeTimeSystemRowLock(InTransaction, () => timeSystems.GetBusinessDateAsync().GetAwaiter().GetResult() is not null);
        var events = new RecordingNightAuditPublisher(InTransaction);
        var service = new NightAuditService(
            NullLogger<NightAuditService>.Instance, timeView, new HotelRepository(db, _cache), hotel, timeSystems, rowLock, new NightAuditLogRepository(db, _cache, hotel),
            new NightAuditAvailabilityRepository(db, _cache), rooms, new ZoneRepository(db, _cache, hotel), new RoomBlockRepository(db, _cache, hotel),
            new NightAuditGateRunner(checks, NullLogger<NightAuditGateRunner>.Instance), new NightAuditPreviewStore(_distributed), events, logService, user, transaction, users,
            new CommandRequestRepository(db, _cache, hotel))
        {
            Clock = () => now ?? Today.AddDays(1).AddHours(2),
        };
        return new NightAuditCloseRequest(db, hotel, service, rowLock, events, checks);
    }

    /// <summary>
    /// Một «yêu cầu» Rà soát dữ liệu (F-11-06, đợt 3): <see cref="NightAuditScanService"/> trên CÙNG kết nối / bộ nhớ đệm phân tán của giàn (bản tạm sống qua các yêu cầu như thật), chủ cổng gồm kiểm THẬT của giàn
    /// (trừ khi <paramref name="onlyExtra"/>) + <paramref name="extra"/>; xuất Excel giả (ghi số dòng nhật ký lõi lúc được gọi).
    /// </summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="departmentId">Đơn vị.</param>
    /// <param name="extra">Kiểm thêm.</param>
    /// <param name="now">Giờ UTC+7.</param>
    /// <param name="onlyExtra">Chỉ đăng ký <paramref name="extra"/>.</param>
    /// <param name="clock">Đồng hồ giả của dịch vụ Rà soát (vd tăng dần để vượt tuổi tối đa).</param>
    /// <returns>Yêu cầu.</returns>
    public NightAuditScanRequest Scan(int userId = Owner, int departmentId = RoomServiceRig.Dept1, IEnumerable<INightAuditCheck>? extra = null, DateTime? now = null, bool onlyExtra = false, Func<DateTime>? clock = null)
    {
        var close = Request(userId, departmentId, fullCoverage: false, extra: extra, now: now);
        var db = close.Db;
        var hotel = close.Hotel;
        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var checks = onlyExtra ? (extra?.ToList() ?? []) : close.Checks.ToList();
        var store = new NightAuditScanStore(_distributed);
        var export = new FakeScanExport(() => Base.Count("SELECT COUNT(*) FROM \"Log\""));
        var service = new NightAuditScanService(
            NullLogger<NightAuditScanService>.Instance, new HotelRepository(db, _cache), hotel, new TimeSystemRepository(db, _cache, hotel), new NightAuditLogRepository(db, _cache, hotel),
            new NightAuditGateRunner(checks, NullLogger<NightAuditGateRunner>.Instance), store, new LogService(new LogRepository(db, _cache), user), user, new NoOpUserMappingService(), export)
        {
            Clock = clock ?? (() => now ?? Today.AddDays(1).AddHours(2)),
        };
        return new NightAuditScanRequest(service, store, export, checks, close.Service);
    }

    /// <summary>Gieo một hồ sơ khai báo lưu trú (khách sạn, đơn, giờ đến giờ Việt Nam, lỗi thời).</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="arrivedAt">Giờ đến.</param>
    /// <param name="obsolete">Lỗi thời.</param>
    /// <returns>Id hồ sơ.</returns>
    public int SeedDeclaration(int hotelId, int reservationId, DateTime arrivedAt, bool obsolete = false)
        => Base.SeedRaw("StayDeclaration", ("HotelId", hotelId), ("ReservationId", reservationId), ("ReservationRoomId", Folio.Room), ("Status", 1), ("NoIdDocument", 0),
            ("ArrivedAt", arrivedAt.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)), ("IsObsolete", obsolete ? 1 : 0), ("IsPersonalDataCleared", 0), ("ContentVersion", 1),
            ("CreatedDate", "2026-11-21 08:00:00"), ("CreatedUser", 0));

    /// <summary>Đặt CF-32 (<c>Hotel.DataScanMaxDays</c>) của khách sạn 1.</summary>
    /// <param name="days">Số ngày (null = trống).</param>
    public void ScanMaxDays(int? days) => Base.Execute($"UPDATE \"Hotel\" SET DataScanMaxDays = {(days is null ? "NULL" : days.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))} WHERE Id = 1");

    /// <summary>Lệnh Đóng ngày với <c>ExpectedDate</c> = <paramref name="expected"/> (mặc định ngày hệ thống hiện tại trong CSDL).</summary>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="expected">Ngày mong đợi.</param>
    /// <param name="reasons">Lý do theo mã kiểm.</param>
    /// <param name="note">Ghi chú.</param>
    /// <returns>Lệnh.</returns>
    public CloseDayCommand Close(string requestId = "close-1", DateTime? expected = null, Dictionary<string, string>? reasons = null, string? note = null) => new()
    {
        ExpectedDate = expected ?? BusinessDate(), RequestId = requestId, Note = note,
        CheckReasons = reasons?.Select(x => new NightAuditCheckReasonItem { CheckCode = x.Key, Reason = x.Value }).ToList(),
    };

    /// <summary>Ngày hệ thống hiện tại của khách sạn <paramref name="hotelId"/> (đọc thẳng CSDL).</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <returns>Ngày.</returns>
    public DateTime BusinessDate(int hotelId = 1)
    {
        using var command = Base.Connection.CreateCommand();
        command.CommandText = $"SELECT Date FROM \"TimeSystem\" WHERE HotelId = {hotelId}";
        return DateTime.Parse((string)command.ExecuteScalar()!, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Đặt CF-30 (<c>Hotel.ReopenDayWithinHours</c>) của khách sạn 1 (null = không giới hạn).</summary>
    /// <param name="hours">Số giờ.</param>
    public void ReopenHours(int? hours) => Base.Execute($"UPDATE \"Hotel\" SET ReopenDayWithinHours = {(hours is null ? "NULL" : hours.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))} WHERE Id = 1");

    /// <summary>Đếm bằng SQL thô.</summary>
    /// <param name="sql">Câu đếm.</param>
    /// <returns>Số.</returns>
    public long Count(string sql) => Base.Count(sql);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Folio.Dispose();
    }
}
