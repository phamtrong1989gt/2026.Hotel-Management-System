using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Room;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Application.Mapping;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Platform.Application;
using PTCore.Persistence.Base;
using HotelEntity = App.Modules.PMS.Domain.Hotel;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// Giàn thử module Ca làm việc (MOD-10, #26): CSDL SQLite trong bộ nhớ của <see cref="RoomServiceRig"/> + hai khách sạn + dịch vụ dựng bằng repository THẬT có phạm vi H1; khoá TX-14 và bộ phát EV-14 là bản giả ghi lại thứ tự.
/// Ba người dùng: <see cref="Owner"/> (thu ngân), <see cref="Manager"/> (người thứ hai), <see cref="OtherOwner"/> (chủ ca thứ hai, dùng cho két chung).
/// </summary>
public sealed class ShiftRig : IDisposable
{
    public const int Dept1 = RoomServiceRig.Dept1;

    public const int Dept2 = RoomServiceRig.Dept2;

    public const int Owner = 501;

    public const int Manager = 502;

    public const int OtherOwner = 503;

    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public ShiftRig()
    {
        Base = new RoomServiceRig();
        Base.Connection.CreateCollation(AccentInsensitiveFilter.Collation, (a, b) => string.Compare(a, b, StringComparison.OrdinalIgnoreCase));   // SQLite không có collation SQL Server (ô lọc «Chi tiết tiền mặt»)
        SeedHotel(1, Dept1);
        SeedHotel(2, Dept2);
    }

    public RoomServiceRig Base { get; }

    /// <summary>Dựng một «yêu cầu» của người dùng <paramref name="userId"/> ở khách sạn của đơn vị <paramref name="departmentId"/>.</summary>
    public ShiftRequest Request(int userId = Owner, int departmentId = Dept1, bool namedUsers = false, Action<string>? sql = null)
    {
        var options = new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection);
        if (sql is not null)
            options.LogTo(sql, [DbLoggerCategory.Database.Command.Name]);
        var db = new ProbeOperationalContext(options.Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Base.Users, Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var mapper = PTCoreMapping.CreateMapper(new PmsMappingProfile());
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        IUserMappingService users = namedUsers ? new NamingUserMappingService() : new NoOpUserMappingService();
        var response = new ResponseService(mapper, users);
        var serviceLog = new ListLogger<ShiftService>();
        var journal = new List<string>();
        bool InTransaction() => db.Database.CurrentTransaction is not null;
        var locks = new FakeShiftRowLock(journal, InTransaction);
        var events = new RecordingShiftPublisher(InTransaction);

        var service = new ShiftService(
            serviceLog, new ShiftRepository(db, _cache, hotel), locks, new ShiftOpeningEditRepository(db, _cache, hotel), new ShiftCloseRequestRepository(db, _cache, hotel),
            new ShiftSettingRepository(db, _cache, hotel), new ShiftCashMovementRepository(db, _cache, hotel), new ShiftDayCutRepository(db, _cache, hotel),
            new ShiftDefinitionRepository(db, _cache, hotel), new CommandRequestRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel,
            new TransactionCashReader(new TransactionRepository(db, _cache, hotel)), events, logService, response, user, transaction, users, new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel));
        return new ShiftRequest(db, hotel, service, locks, events, transaction, journal, serviceLog);
    }

    public OpenShiftCommand OpenCommand(decimal? opening = 1_000_000m, string requestId = "open-1", string? reason = null, int? definitionId = null) => new()
    {
        OpeningCash = opening, OpeningReason = reason, ShiftDefinitionId = definitionId, RequestId = requestId,
    };

    /// <summary>Mở ca cho <paramref name="userId"/> bằng dịch vụ và trả mã ca.</summary>
    public async Task<int> OpenAsync(int userId = Owner, decimal opening = 1_000_000m, int departmentId = Dept1)
    {
        var result = await Request(userId, departmentId).Service.Open(OpenCommand(opening, "seed-open-" + userId + "-" + departmentId));
        return result.Data.ShiftId;
    }

    /// <summary>Thêm một giao dịch của ca (Total âm = thu, dương = chi).</summary>
    public int Transaction(int shiftId, decimal total, bool isCash = true, bool hasRealCash = true, int serviceId = 1, string serviceName = "Tiền mặt", int hotelId = 1, string? dateSystem = null,
        int reservationId = 1, int? roomId = null, string? paymentRef = null, string? createdDate = null)
        => Base.SeedRaw("Transaction",
            ("HotelId", hotelId), ("ReservationId", reservationId), ("RoomId", roomId), ("PaymentRef", paymentRef), ("ServiceId", serviceId), ("ServiceName", serviceName), ("IsDiscountTrans", 0), ("Nature", 2), ("IsCash", isCash ? 1 : 0), ("BillType", 0),
            ("Page", 1), ("Price", "0.0"), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", "0.0"), ("TotalService", "0.0"),
            ("TotalTax", "0.0"), ("Total", Number(total)), ("IsNET", 0), ("DateSystem", dateSystem ?? Stamp), ("ShiftId", shiftId), ("HasRealCash", hasRealCash ? 1 : 0), ("CreatedDate", createdDate ?? Stamp), ("CreatedUser", 0));

    /// <summary>Thêm một đơn đặt phòng (mã đơn + tên người đặt) và trả Id — nguồn của cột «Đơn · Khách» trong «Chi tiết tiền mặt».</summary>
    public int Reservation(string bookingReference, string guest, int hotelId = 1)
        => Base.SeedRaw("Reservation",
            ("HotelId", hotelId), ("BookingReference", bookingReference), ("Status", 3), ("PartnerId", 0), ("PartnerGroupId", 0), ("OrdererFullName", guest), ("RentalType", 0), ("IsHold", 0), ("CreatedDate", Stamp), ("CreatedUser", 0));

    /// <summary>Thêm một phòng (số phòng <paramref name="code"/>) và trả Id.</summary>
    public int Room(string code, int hotelId = 1)
        => Base.SeedRaw("Room",
            ("HotelId", hotelId), ("ZoneId", 0), ("FloorId", 0), ("RoomTypeId", 0), ("Code", code), ("HousekeepingStatus", 0), ("Order", 1), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));

    public int ShiftDefinition(int hotelId, string name, string start, string end, bool active = true, int order = 1)
        => Base.SeedRaw("ShiftDefinition",
            ("HotelId", hotelId), ("Name", name), ("StartTime", start), ("EndTime", end), ("IsActive", active ? 1 : 0), ("Order", order), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", Stamp), ("UpdatedUser", null));

    public void SetSetting(int hotelId, decimal? threshold = null, int? maxRecount = null, bool shared = false)
        => Base.SeedRaw("ShiftSetting",
            ("HotelId", hotelId), ("DifferenceThreshold", threshold is null ? null : Number(threshold.Value)), ("PayoutApprovalLimit", null), ("MaxRecountCount", maxRecount), ("AllowOtherShiftCarryOver", 1),
            ("SharedCashDrawer", shared ? 1 : 0), ("MaxShiftHours", null), ("CreatedDate", Stamp), ("CreatedUser", 0), ("UpdatedDate", Stamp), ("UpdatedUser", null));

    public void SetSettingThreshold(int hotelId, decimal threshold)
        => Base.Execute($"UPDATE \"ShiftSetting\" SET DifferenceThreshold = {Number(threshold)} WHERE HotelId = {hotelId}");

    /// <summary>Thêm một khoản nộp két (type 0) / chi (type 1) của ca; <paramref name="approval"/>: null · 0 chờ · 1 đã xác nhận · 2 bị từ chối.</summary>
    public int Movement(int shiftId, int type, decimal amount, string reason, bool voided = false, int? approval = null, string? recipient = null, string? businessDate = null, string? createdDate = null)
        => Base.SeedRaw("ShiftCashMovement",
            ("HotelId", 1), ("ShiftId", shiftId), ("Type", type), ("Amount", Number(amount)), ("Reason", reason), ("Recipient", recipient), ("IsVoided", voided ? 1 : 0), ("ApprovalStatus", approval), ("CreatedDate", createdDate ?? Stamp), ("BusinessDate", businessDate), ("CreatedUser", Owner));

    public void PendingPayout(int shiftId, decimal amount)
        => Base.SeedRaw("ShiftCashMovement",
            ("HotelId", 1), ("ShiftId", shiftId), ("Type", 1), ("Amount", Number(amount)), ("Reason", "chi"), ("IsVoided", 0), ("ApprovalStatus", 0), ("CreatedDate", Stamp), ("CreatedUser", Owner));

    /// <summary>Đặt ngày hệ thống (<c>TimeSystem</c>) của khách sạn: Mở ca / Đóng ca / ghi khoản chép ngày này vào cột <c>BusinessDate</c> (decisions #43).</summary>
    public void SetSystemDate(string date, int hotelId = 1)
    {
        if (Base.Count($"SELECT COUNT(*) FROM \"TimeSystem\" WHERE HotelId = {hotelId}") == 0)
            Base.SeedRaw("TimeSystem", ("HotelId", hotelId), ("Date", date));
        else
            Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{date}' WHERE HotelId = {hotelId}");
    }

    /// <summary>Đếm ca có <c>column</c> (BusinessDate / ClosedBusinessDate) khớp ngày <paramref name="date"/> (<c>yyyy-MM-dd</c>); null = đếm ca có cột trống.</summary>
    public long ShiftsWithDate(string column, string? date)
        => Base.Count(date is null ? $"SELECT COUNT(*) FROM \"Shift\" WHERE {column} IS NULL" : $"SELECT COUNT(*) FROM \"Shift\" WHERE {column} LIKE '{date}%'");

    public long Shifts() => Base.Count("SELECT COUNT(*) FROM \"Shift\"");

    public long ShiftsWithStatus(int status) => Base.Count($"SELECT COUNT(*) FROM \"Shift\" WHERE Status = {status}");

    public long Edits() => Base.Count("SELECT COUNT(*) FROM \"ShiftOpeningEdit\"");

    public long CloseRequests() => Base.Count("SELECT COUNT(*) FROM \"ShiftCloseRequest\"");

    public long Requests() => Base.Count("SELECT COUNT(*) FROM \"CommandRequest\"");

    public long Logs() => Base.Count("SELECT COUNT(*) FROM \"Log\"");

    public long Settings() => Base.Count("SELECT COUNT(*) FROM \"ShiftSetting\"");

    private static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private void SeedHotel(int id, int departmentId)
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Base.Connection).Options);
        db.Set<HotelEntity>().Add(new HotelEntity { Id = id, Code = "H" + id, Name = "Khách sạn " + id, DepartmentMappingId = departmentId, CreatedDate = new DateTime(2026, 11, 21) });
        db.SaveChanges();
    }

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Base.Dispose();
    }
}
