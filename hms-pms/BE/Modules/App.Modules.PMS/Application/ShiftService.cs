using System.Data;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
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
/// Dịch vụ CA LÀM VIỆC (<see cref="Shift"/>; MOD-10 · F-10-01…06, module #26) — THEO KHÁCH SẠN (H1, A-83 / A-84): repository có phạm vi nên ca / yêu cầu của khách sạn khác không thấy (đọc theo điều kiện) hoặc 403 (theo Id). Chia theo tệp:
/// <c>.Open</c> (Mở ca + Sửa tiền đầu ca) · <c>.Close</c> (Xem chênh lệch · Đóng ca · Rút) · <c>.Decide</c> (Duyệt · Từ chối) · <c>.Force</c> (Đóng cưỡng bức) · <c>.Setting</c> (F-10-06) · <c>.Read</c> (đọc) · <c>.Report</c> (báo cáo bàn giao) · <c>.Helpers</c> · <c>.Execute</c> (khung TX-14).
/// Ca ĐỘC LẬP ngày kinh doanh (R-10-01-4): không so ngày hệ thống, không <c>ERR-DAY</c>. Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / <c>Database()</c> (A-84 mục 5).
/// </summary>
public partial class ShiftService : IShiftService
{
    private readonly ILogger _logger;
    private readonly IShiftRepository _shifts;
    private readonly IShiftRowLock _rowLock;
    private readonly IShiftOpeningEditRepository _openingEdits;
    private readonly IShiftCloseRequestRepository _closeRequests;
    private readonly IShiftSettingRepository _settings;
    private readonly IShiftCashMovementRepository _cashMovements;
    private readonly IShiftDayCutRepository _dayCuts;
    private readonly IShiftDefinitionRepository _definitions;
    private readonly ICommandRequestRepository _commandRequests;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITransactionCashReader _cash;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly ITimeSystemView _timeSystem;
    private readonly CommandRequestGuard _guard;

    /// <summary>Khởi tạo dịch vụ; <c>CommandRequestGuard</c> dựng từ repository <c>CommandRequest</c> + bộ thực thi giao dịch (lớp dùng chung, không đăng ký DI).</summary>
    /// <param name="logger">Nhật ký kỹ thuật.</param>
    /// <param name="shifts">Repository ca.</param>
    /// <param name="rowLock">Khoá hàng TX-14 (cùng thể hiện <c>ShiftRepository</c>).</param>
    /// <param name="openingEdits">Repository lịch sử sửa tiền đầu ca.</param>
    /// <param name="closeRequests">Repository yêu cầu đóng ca.</param>
    /// <param name="settings">Repository tham số ca.</param>
    /// <param name="cashMovements">Repository khoản nộp két / chi (chỉ đọc).</param>
    /// <param name="dayCuts">Repository mốc đóng ngày (chỉ đọc).</param>
    /// <param name="definitions">Repository ca định nghĩa.</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotels">Repository khách sạn (CF-31, tên khách sạn).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="cash">Cổng đọc số tiền mặt của ca.</param>
    /// <param name="events">Cổng phát sự kiện trong tiến trình (EV-14).</param>
    /// <param name="logService">Nhật ký đổi giá trị của lõi.</param>
    /// <param name="response">Dịch vụ phản hồi phân trang.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ thực thi giao dịch.</param>
    /// <param name="userMapping">Dịch vụ ánh xạ người dùng.</param>
    public ShiftService(
        ILogger<ShiftService> logger,
        IShiftRepository shifts,
        IShiftRowLock rowLock,
        IShiftOpeningEditRepository openingEdits,
        IShiftCloseRequestRepository closeRequests,
        IShiftSettingRepository settings,
        IShiftCashMovementRepository cashMovements,
        IShiftDayCutRepository dayCuts,
        IShiftDefinitionRepository definitions,
        ICommandRequestRepository commandRequests,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITransactionCashReader cash,
        IEventPublisher events,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        ITimeSystemView timeSystem)
    {
        _logger = logger;
        _shifts = shifts;
        _rowLock = rowLock;
        _openingEdits = openingEdits;
        _closeRequests = closeRequests;
        _settings = settings;
        _cashMovements = cashMovements;
        _dayCuts = dayCuts;
        _definitions = definitions;
        _commandRequests = commandRequests;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _cash = cash;
        _events = events;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _timeSystem = timeSystem;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Success = false</c> + <c>Data.ResultCode</c> = mã.</summary>
    private static APIResponse<TResult> Reject<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<TResult> RejectField<TResult>(string field, string message) where TResult : class, ICommandRequestResult, new()
        => APIResponseWith<TResult>.WithMessage(false, message, field);

    private async Task<ShiftSetting?> GetSettingRowAsync(bool tracked, CancellationToken ct)
        => await _settings.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: !tracked, cancellationToken: ct);

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var refs = userIds.Distinct().Select(id => new ShiftUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return [];
        await _userMapping.MapUserObjectsAsync<ShiftUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString());
    }

    private static string NameOf(Dictionary<int, string> names, int? userId)
        => userId is { } id ? names.GetValueOrDefault(id, id.ToString()) : string.Empty;

    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + ShiftRules.LockGraceSeconds);
    }
}
