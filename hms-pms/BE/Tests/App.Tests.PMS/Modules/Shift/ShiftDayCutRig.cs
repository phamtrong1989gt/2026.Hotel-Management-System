using System.Globalization;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// Giàn thử F-10-07 (#26 đợt 2, A-126) dựng trên <see cref="ShiftRig"/>: bộ ghi mốc <see cref="ShiftDayCutRecorder"/> và năm kiểm cổng MOD-10 với repository THẬT có phạm vi H1 (SQLite trong bộ nhớ);
/// gieo ca / giao dịch / khoản / mốc bằng SQL thô để điều khiển giờ mở / đóng. Tên người dùng = mã (NoOpUserMappingService) ⇒ thông điệp tất định.
/// </summary>
public sealed class ShiftDayCutRig : IDisposable
{
    public const int Owner = ShiftRig.Owner;

    public const int Manager = ShiftRig.Manager;

    public const int OtherOwner = ShiftRig.OtherOwner;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public ShiftDayCutRig() => Shift = new ShiftRig();

    public ShiftRig Shift { get; }

    /// <summary>Bộ ghi mốc trong ngữ cảnh khách sạn của <paramref name="departmentId"/>; <paramref name="dayCuts"/> thay repository (giả lập tranh chấp).</summary>
    public (ShiftDayCutRecorder Recorder, ListLogger<ShiftDayCutRecorder> Log, ProbeOperationalContext Db) Recorder(int departmentId = ShiftRig.Dept1, Func<ProbeOperationalContext, HotelContext, IShiftDayCutRepository>? dayCuts = null)
    {
        var request = Shift.Request(Manager, departmentId);
        var log = new ListLogger<ShiftDayCutRecorder>();
        var repository = dayCuts?.Invoke(request.Db, request.Hotel) ?? new ShiftDayCutRepository(request.Db, _cache, request.Hotel);
        var recorder = new ShiftDayCutRecorder(repository, request.Hotel, new TransactionExecutor(request.Db), log) { Clock = () => Received };
        return (recorder, log, request.Db);
    }

    /// <summary>Giờ nhận cố định ghi vào <c>CreatedDate</c>.</summary>
    public static DateTime Received => new(2026, 1, 5, 9, 30, 0);

    /// <summary>Năm kiểm cổng MOD-10 của F-10-07 dựng trên MỘT ngữ cảnh khách sạn 1.</summary>
    public ShiftGateChecks GateChecks()
    {
        var r = Shift.Request(Manager);
        var users = new NoOpUserMappingService();
        var shifts = new ShiftRepository(r.Db, _cache, r.Hotel);
        var transactions = new TransactionRepository(r.Db, _cache, r.Hotel);
        var settings = new ShiftSettingRepository(r.Db, _cache, r.Hotel);
        return new ShiftGateChecks(
            new ShiftCashNoShiftNightAuditCheck(transactions, users),
            new ShiftTransactionLinkNightAuditCheck(shifts, users),   // ShiftRepository cài IShiftAuditQueries (cùng thể hiện — như đăng ký DI)
            new ShiftClosedAuditNightAuditCheck(shifts, shifts, settings, users),
            new ShiftOwnOpenNightAuditCheck(shifts),
            new ShiftDayCutReopenCheck(new ShiftDayCutRepository(r.Db, _cache, r.Hotel), shifts, users));
    }

    /// <summary>Gieo một ca (giờ dạng «yyyy-MM-dd HH:mm:ss»).</summary>
    public int SeedShift(int userId, EShiftStatus status, string openedAt, string? closedAt = null, decimal opening = 0m, decimal? expected = null, decimal? counted = null,
        decimal? difference = null, string? reason = null, EShiftCloseKind kind = EShiftCloseKind.Normal, int? approvedBy = null, decimal? firstCounted = null, string? firstCountedAt = null,
        decimal? threshold = null, bool thresholdSet = false, int hotelId = 1, string? businessDate = null, string? closedBusinessDate = null)
        => Shift.Base.SeedRaw("Shift",
            ("HotelId", hotelId), ("UserId", userId), ("Status", (int)status), ("OpenedAt", openedAt), ("OpeningCash", Number(opening)), ("ClosedAt", closedAt),
            ("CloseKind", closedAt is null ? null : (int)kind), ("ClosedByUserId", closedAt is null ? null : userId), ("ApprovedByUserId", approvedBy),
            ("ExpectedCash", Money(expected)), ("CountedCash", Money(counted)), ("Difference", Money(difference)), ("DifferenceReason", reason),
            ("FirstCountedCash", Money(firstCounted)), ("FirstCountedAt", firstCountedAt), ("RecountCount", 0), ("ThresholdAtClose", Money(threshold)), ("ThresholdAtCloseSet", thresholdSet ? 1 : 0),
            ("BusinessDate", businessDate), ("ClosedBusinessDate", closedBusinessDate), ("CreatedDate", openedAt), ("CreatedUser", userId));

    /// <summary>Gieo một giao dịch (Total âm = thu, dương = chi).</summary>
    public int SeedTransaction(int? shiftId, decimal total, string dateSystem, string createdDate, int createdUser, bool isCash = true, bool hasRealCash = true, int reservationId = 1, int hotelId = 1)
        => Shift.Base.SeedRaw("Transaction",
            ("HotelId", hotelId), ("ReservationId", reservationId), ("ServiceId", 1), ("ServiceName", "Tiền mặt"), ("IsDiscountTrans", 0), ("Nature", 2), ("IsCash", isCash ? 1 : 0), ("BillType", 0),
            ("Page", 1), ("Price", "0.0"), ("Quantity", "1.0"), ("TaxRate", "0.0"), ("ServiceRate", "0.0"), ("TotalDiscount", "0.0"), ("TotalFirstTax", "0.0"), ("TotalService", "0.0"),
            ("TotalTax", "0.0"), ("Total", Number(total)), ("IsNET", 0), ("DateSystem", dateSystem), ("ShiftId", shiftId), ("HasRealCash", hasRealCash ? 1 : 0),
            ("CreatedDate", createdDate), ("CreatedUser", createdUser));

    /// <summary>Gieo một khoản Nộp két (type 0) / Chi (type 1).</summary>
    public int SeedMovement(int shiftId, int type, decimal amount, string createdDate, bool voided = false, int? approval = null, string? updatedDate = null)
        => Shift.Base.SeedRaw("ShiftCashMovement",
            ("HotelId", 1), ("ShiftId", shiftId), ("Type", type), ("Amount", Number(amount)), ("Reason", "lý do"), ("IsVoided", voided ? 1 : 0), ("ApprovalStatus", approval),
            ("CreatedDate", createdDate), ("CreatedUser", Owner), ("UpdatedDate", updatedDate), ("UpdatedUser", updatedDate is null ? null : Owner));

    /// <summary>Gieo một lần Sửa tiền đầu ca.</summary>
    public int SeedOpeningEdit(int shiftId, string createdDate)
        => Shift.Base.SeedRaw("ShiftOpeningEdit",
            ("HotelId", 1), ("ShiftId", shiftId), ("OldOpeningCash", "0.0"), ("NewOpeningCash", "1.0"), ("EditReason", "sửa"), ("CreatedDate", createdDate), ("CreatedUser", Owner));

    /// <summary>Gieo một mốc đóng ngày (action 0 Close · 1 Reopen).</summary>
    public int SeedCut(int logId, ENightAuditAction action, string cutAt, string? businessDate = null, int hotelId = 1)
        => Shift.Base.SeedRaw("ShiftDayCut",
            ("HotelId", hotelId), ("NightAuditLogId", logId), ("Action", (int)action), ("BusinessDate", businessDate), ("CutAt", cutAt), ("CutByUserId", Manager),
            ("EventId", ShiftDayCutRules.EventId(action, hotelId, logId)), ("CreatedDate", cutAt));

    public long Cuts() => Shift.Base.Count("SELECT COUNT(*) FROM \"ShiftDayCut\"");

    /// <summary>Ngữ cảnh GATE-05 / GATE-06 ngày D = 2026-01-02, khoảng (01-02 00:00, 01-03 00:00], giờ chạy 01-03 00:00.</summary>
    public static NightAuditCheckContext Context(NightAuditGate gate = NightAuditGate.Close, int actingUser = Manager, ENightAuditAction? operation = null, DateTime? now = null, DateTime? businessDate = null)
        => new()
        {
            HotelId = 1, Gate = gate, Mode = NightAuditCheckMode.Preview,
            Operation = operation ?? (gate == NightAuditGate.Close ? ENightAuditAction.Close : ENightAuditAction.Reopen),
            BusinessDate = businessDate ?? new DateTime(2026, 1, 2), Now = now ?? new DateTime(2026, 1, 3), DayStartAt = new DateTime(2026, 1, 2), DayEndAt = new DateTime(2026, 1, 3),
            ActingUserId = actingUser,
        };

    private static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private static string? Money(decimal? value) => value is { } v ? Number(v) : null;

    public void Dispose() => Shift.Dispose();
}
