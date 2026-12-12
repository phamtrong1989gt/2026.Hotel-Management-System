using System.Globalization;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using App.Tests.PMS.Modules.Shift;
using App.Tests.PMS.Modules.StockTransfer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.AuditLog.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.ShiftCashMovement;

/// <summary>
/// Giàn thử module Nộp két và chi tiền mặt (#27): dựng trên <see cref="ShiftRig"/> (cùng CSDL SQLite, hai khách sạn, repository THẬT có phạm vi H1, khoá TX-14 giả ghi thứ tự).
/// Ca mở bằng CHÍNH <c>ShiftService</c>; tiền kỳ vọng đọc lại bằng CHÍNH hàm của Shift (báo cáo bàn giao <c>GetById</c> của người thứ hai và <c>ForceViewDifference</c>) — test hợp đồng đi qua đúng đường của #26.
/// </summary>
public sealed class CashRig : IDisposable
{
    private const string Stamp = "2026-01-01 00:00:00";

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());
    private readonly List<IDisposable> _owned = [];

    public ShiftRig Shift { get; } = new();

    /// <summary>Dựng một «yêu cầu» của <paramref name="userId"/> ở khách sạn của đơn vị <paramref name="departmentId"/>.</summary>
    /// <param name="userId">Người dùng.</param>
    /// <param name="departmentId">Đơn vị của vai trò (= khách sạn).</param>
    /// <param name="namedUsers">Ánh xạ tên người dùng giả.</param>
    /// <param name="beforeShiftLock">Câu SQL chạy TRONG giao dịch ngay trước khoá hàng ca (giả ca đổi lúc chờ khoá); null = không móc.</param>
    public CashRequest Request(int userId = ShiftRig.Owner, int departmentId = ShiftRig.Dept1, bool namedUsers = false, string? beforeShiftLock = null)
    {
        var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(Shift.Base.Connection).Options);
        _owned.Add(db);
        var hotel = new HotelContext(new FakeCurrentUserService(departmentId), Shift.Base.Users, Shift.Base.Resolver, NullLogger<HotelContext>.Instance);
        hotel.PrefetchAsync().GetAwaiter().GetResult();
        db.Ambient = hotel;

        var user = new FakeCurrentUserService(departmentId) { UserId = userId };
        var logService = new LogService(new LogRepository(db, _cache), user);
        var transaction = new RecordingTransactionExecutor(new TransactionExecutor(db));
        IUserMappingService users = namedUsers ? new NamingUserMappingService() : new NoOpUserMappingService();
        var serviceLog = new ListLogger<ShiftCashMovementService>();
        var journal = new List<string>();
        var locks = new FakeShiftRowLock(journal, () => db.Database.CurrentTransaction is not null);
        var shifts = new ShiftRepository(db, _cache, hotel);
        IShiftRowLock rowLock = beforeShiftLock is null ? locks : new HookedShiftRowLock(locks, () => db.Database.ExecuteSqlRawAsync(beforeShiftLock));
        var service = new ShiftCashMovementService(
            serviceLog, new ShiftCashMovementRepository(db, _cache, hotel), shifts, rowLock, new ShiftSettingRepository(db, _cache, hotel),
            new CommandRequestRepository(db, _cache, hotel), new HotelRepository(db, _cache), hotel, logService, user, transaction, users, new TimeSystemView(new TimeSystemRepository(db, _cache, hotel), hotel));
        return new CashRequest(db, hotel, service, locks, transaction, journal, serviceLog);
    }

    /// <summary>Mở ca bằng <c>ShiftService</c> và trả mã ca.</summary>
    public Task<int> OpenAsync(int userId = ShiftRig.Owner, decimal opening = 1_000_000m, int departmentId = ShiftRig.Dept1) => Shift.OpenAsync(userId, opening, departmentId);

    /// <summary>Đặt hạn mức CF-19 (dòng ShiftSetting của khách sạn; null = chưa đặt).</summary>
    public void SetLimit(int hotelId, decimal? limit)
    {
        if (Shift.Base.Count($"SELECT COUNT(*) FROM \"ShiftSetting\" WHERE HotelId = {hotelId}") == 0)
            Shift.SetSetting(hotelId);
        Shift.Base.Execute($"UPDATE \"ShiftSetting\" SET PayoutApprovalLimit = {(limit is null ? "NULL" : Number(limit.Value))} WHERE HotelId = {hotelId}");
    }

    public static AddShiftCashMovementCommand Add(EShiftCashMovementType? type, decimal? amount, string? reason = "Nộp về két sắt", string? recipient = null, string requestId = "add-1") => new()
    {
        Type = type, Amount = amount, Reason = reason, Recipient = recipient, RequestId = requestId,
    };

    public static AddShiftCashMovementCommand Drop(decimal amount, string requestId) => Add(EShiftCashMovementType.NopKet, amount, "Nộp két", null, requestId);

    public static AddShiftCashMovementCommand Payout(decimal amount, string requestId) => Add(EShiftCashMovementType.ChiTienMat, amount, "Mua văn phòng phẩm", null, requestId);

    public static VoidShiftCashMovementCommand Void(int id, string? reason = "Ghi nhầm", string requestId = "void-1") => new() { MovementId = id, VoidReason = reason, RequestId = requestId };

    public static DecideShiftCashMovementCommand Decide(int id, string? note = "Đã kiểm hoá đơn", string requestId = "decide-1") => new() { MovementId = id, DecisionNote = note, RequestId = requestId };

    /// <summary>Ghi một khoản bằng dịch vụ (chủ ca mặc định) và trả mã khoản; đỏ ngay nếu không ghi được.</summary>
    public async Task<int> AddAsync(AddShiftCashMovementCommand command, int userId = ShiftRig.Owner, int departmentId = ShiftRig.Dept1)
    {
        var request = Request(userId, departmentId);
        var response = await request.Service.Add(command);
        if (!response.Status)
            throw new InvalidOperationException("Ghi khoản thất bại: " + response.Message + " " + request.Errors);
        return response.Data.MovementId;
    }

    /// <summary>
    /// Tiền mặt kỳ vọng / tổng nộp / tổng chi của ca do SHIFT tính — báo cáo bàn giao (<c>ShiftService.GetById</c>) đọc bởi người thứ hai (chủ ca của ca chưa đóng bị ẩn số — A-108).
    /// </summary>
    public async Task<(decimal? Expected, decimal? Drop, decimal? Payout, ShiftReportDTO Report)> ShiftNumbersAsync(int shiftId)
    {
        var report = await Shift.Request(ShiftRig.Manager).Service.GetById(shiftId);
        if (!report.Status)
            throw new InvalidOperationException("Báo cáo bàn giao lỗi: " + report.Message);
        return (report.Data.ExpectedCash, report.Data.TotalDrop, report.Data.TotalPayout, report.Data);
    }

    /// <summary>Tiền kỳ vọng qua <c>ShiftService.ComputeCashAsync</c> (đường Xem chênh lệch của quản lý — chỉ tính, không ghi dấu đếm).</summary>
    public async Task<decimal> ForceExpectedAsync(int shiftId, string requestId)
    {
        var response = await Shift.Request(ShiftRig.Manager).Service.ForceViewDifference(new ShiftViewDifferenceCommand { ShiftId = shiftId, CountedCash = 0m, RequestId = requestId });
        if (!response.Status)
            throw new InvalidOperationException("ForceViewDifference lỗi: " + response.Message);
        return response.Data.ExpectedCash;
    }

    public long Movements() => Shift.Base.Count("SELECT COUNT(*) FROM \"ShiftCashMovement\"");

    public long Requests(string requestId) => Shift.Base.Count($"SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = '{requestId}'");

    public List<string> Row(int id, string columns) => Shift.Base.Rows($"SELECT {columns} FROM \"ShiftCashMovement\" WHERE Id = {id}");

    private static string Number(decimal value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        foreach (var item in _owned)
            item.Dispose();
        Shift.Dispose();
    }
}
