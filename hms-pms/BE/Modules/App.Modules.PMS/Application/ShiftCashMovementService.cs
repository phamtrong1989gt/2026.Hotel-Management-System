using System.Data;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ NỘP KÉT VÀ CHI TIỀN MẶT TRONG CA (<see cref="ShiftCashMovement"/>; MOD-10 · F-10-08, module #27) — THEO KHÁCH SẠN (H1, A-83 / A-84). Chia tệp: <c>.Read</c> (đọc) · <c>.Write</c> (K32–K35) · tệp này (khung TX-14 + tiện ích).
/// Khung TX-14 cùng cách làm ĐÃ REVIEW của <c>ShiftService.Execute</c> (#26) nhưng tự dựng — dùng lại <see cref="IShiftRowLock"/>, <see cref="CommandRequestGuard"/>, <see cref="ShiftAttempt{TResult}"/>, <see cref="ShiftRules"/>; KHÔNG gọi hàm riêng của <c>ShiftService</c>.
/// Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / <c>Database()</c> (A-84 mục 5); KHÔNG tính tiền kỳ vọng (đếm mù — việc của Shift).
/// </summary>
public partial class ShiftCashMovementService : IShiftCashMovementService
{
    private readonly ILogger _logger;
    private readonly IShiftCashMovementRepository _movements;
    private readonly IShiftRepository _shifts;
    private readonly IShiftRowLock _rowLock;
    private readonly IShiftSettingRepository _settings;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly ITimeSystemView _timeSystem;
    private readonly CommandRequestGuard _guard;

    /// <summary>Khởi tạo dịch vụ; <c>CommandRequestGuard</c> dựng từ repository <c>CommandRequest</c> + bộ thực thi giao dịch (lớp dùng chung, không đăng ký DI).</summary>
    /// <param name="logger">Nhật ký kỹ thuật.</param>
    /// <param name="movements">Repository khoản nộp két / chi.</param>
    /// <param name="shifts">Repository ca (chỉ đọc).</param>
    /// <param name="rowLock">Khoá hàng TX-14 (#26).</param>
    /// <param name="settings">Repository tham số ca (CF-19).</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotels">Repository khách sạn (CF-31).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký đổi giá trị của lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ thực thi giao dịch.</param>
    /// <param name="userMapping">Dịch vụ ánh xạ người dùng.</param>
    public ShiftCashMovementService(
        ILogger<ShiftCashMovementService> logger,
        IShiftCashMovementRepository movements,
        IShiftRepository shifts,
        IShiftRowLock rowLock,
        IShiftSettingRepository settings,
        ICommandRequestRepository commandRequests,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        ITimeSystemView timeSystem)
    {
        _logger = logger;
        _movements = movements;
        _shifts = shifts;
        _rowLock = rowLock;
        _settings = settings;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _timeSystem = timeSystem;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>
    /// Khung CHUNG của bốn lệnh ghi TX-14 (R-10-08-20 / 22 / 23): kiểm hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (đã Thành công / ERR-STATE thì trả kết quả cũ, không ghi lần hai) → kiểm đầu vào độc lập giao diện (TRƯỚC khoá)
    /// → giao dịch <c>ReadCommitted</c> chạy <paramref name="body"/> (khoá chia sẻ <c>TimeSystem</c> rồi khoá độc quyền <c>Shift</c> nằm TRONG body). ERR-STATE lưu ở giao dịch RIÊNG; ERR-BUSY, khách sạn khác và mọi từ chối khác KHÔNG lưu.
    /// </summary>
    private async Task<APIResponse<TResult>> ExecuteAsync<TResult>(string? rawRequestId, Func<APIResponse<TResult>?> validate, Func<string, TimeSpan, Task<ShiftAttempt<TResult>>> body, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<TResult>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<TResult>(requestId, ShiftRules.MsgStateFallback, null, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct);
            if (attempt.Response is not null)
                return attempt.Response;

            return await _guard.RejectStateAsync<TResult>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
        }
        catch (ShiftLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Nộp két / chi tiền mặt: chờ khoá TX-14 quá hạn");
            return Reject<TResult>(ShiftRules.CodeErrBusy, ShiftRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-10-08-28: khoản thuộc khách sạn khác (vi phạm đã ghi vào ngữ cảnh ⇒ bộ lọc toàn cục trả 403) hoặc không còn ⇒ từ chối, không ghi, không tiết lộ.
            return Reject<TResult>(ex is HotelAccessDeniedException ? ShiftCashMovementRules.CodeHotelMismatch : ShiftCashMovementRules.CodeNotFound, ShiftCashMovementRules.MsgNotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                // Hai lần gửi song song cùng RequestId: bên thua vỡ khoá chính CommandRequest ⇒ trả kết quả của bên thắng.
                var replay = await _guard.ReplayAsync<TResult>(requestId, ShiftRules.MsgStateFallback, null, ct);
                return replay ?? _logger.LogErrorAndReturn<TResult>(ex);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TResult>(ex); }
    }

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Success = false</c> + <c>Data.ResultCode</c> = mã.</summary>
    private static APIResponse<TResult> Reject<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) kèm mã của bảng «Ngoại lệ &amp; mã lỗi» F-10-08 ở <c>Data.ResultCode</c> (khi có) — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<TResult> RejectField<TResult>(string field, string message, string? code = null) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message, field);
        if (code is not null)
            response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Thời hạn chờ khoá = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>) + 5 giây (R-10-08-23).</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + ShiftRules.LockGraceSeconds);
    }

    /// <summary>Ca chưa đóng của người đang đăng nhập (không theo dõi).</summary>
    private async Task<Shift?> FindMyUnclosedAsync(CancellationToken ct)
    {
        var me = _currentUser.UserId;
        return await _shifts.FirstOrDefaultAsync(x => x.UserId == me && x.Status != EShiftStatus.Closed, cancellationToken: ct);
    }

    /// <summary>Khoá độc quyền hàng ca rồi NẠP LẠI bản ghi (thấy bản đã commit mới nhất) — null khi ca không còn ở khách sạn này.</summary>
    private async Task<Shift?> LockAndLoadShiftAsync(int shiftId, TimeSpan timeout, CancellationToken ct)
    {
        if (!await _rowLock.LockShiftAsync(shiftId, timeout, ct))
            return null;
        return await _shifts.FirstOrDefaultAsync(x => x.Id == shiftId, cancellationToken: ct);
    }

    /// <summary>Nhật ký của lõi (A-67, R-10-08-30 / 31): một dòng thao tác + một dòng mỗi trường đổi, <c>ObjectType</c> = chức năng, <c>ObjectId</c> = khoản.</summary>
    private async Task WriteLogAsync(int movementId, string action, IEnumerable<string> fieldLines)
    {
        var id = movementId.ToString();
        var lines = new List<LogLine> { new(ShiftCashMovementRules.LogObject, id, action) };
        lines.AddRange(fieldLines.Select(x => new LogLine(ShiftCashMovementRules.LogObject, id, x)));
        await _logService.AddLogsAsync(lines);
    }

    /// <summary>Tên hiển thị theo lõi của các người dùng (người quyết định / người huỷ); thiếu tên ⇒ mã người dùng.</summary>
    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var refs = userIds.Distinct().Select(id => new ShiftUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return [];
        await _userMapping.MapUserObjectsAsync<ShiftUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString());
    }
}
