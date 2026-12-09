using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationLogService"/> (module NotificationLog #45). THEO KHÁCH SẠN (H1): mọi repository có phạm vi; dịch vụ KHÔNG tiêm DbContext. Gửi lại K74: RequestId + CommandRequest (lessons #22), khoá phiên theo dòng nguồn,
/// lời gọi lõi NGOÀI giao dịch, MỘT giao dịch ghi dòng mới + adm.Log + CommandRequest (mọi kiểm làm TRƯỚC lần ghi đầu — lessons #30).
/// </summary>
public partial class NotificationLogService : INotificationLogService
{
    private readonly ILogger<NotificationLogService> _logger;
    private readonly INotificationLogRepository _logs;
    private readonly IReservationRepository _reservations;
    private readonly INotificationHotelSettingRepository _settings;
    private readonly INotificationRuleRepository _rules;
    private readonly INotificationScheduleStateRepository _states;
    private readonly INotificationAlertSeenRepository _seen;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITimeSystemView _timeSystem;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;
    private readonly INotificationComposer _composer;
    private readonly INotificationDispatchGateway _gateway;
    private readonly INotificationTargetReader _reader;
    private readonly INotificationScheduleRunner _runner;
    private readonly NotificationSchedulerOptions _scheduler;
    private readonly IAuthorizedUserResolver _users;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Tham số: log, các repository, ngữ cảnh khách sạn, người dùng, VW-01, nhật ký lõi, giao dịch, CommandRequest, khung gửi (kiểm + dựng, lõi), bộ đọc đối tượng, bộ quét. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log máy chủ.</param>
    /// <param name="logs">Nhật ký gửi.</param>
    /// <param name="reservations">Đơn (mã đặt phòng).</param>
    /// <param name="settings">Tham số gửi thông báo.</param>
    /// <param name="rules">Quy tắc.</param>
    /// <param name="states">Trạng thái quét.</param>
    /// <param name="seen">Mốc đã xem.</param>
    /// <param name="hotels">Khách sạn.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="commandRequests">Repository CommandRequest.</param>
    /// <param name="composer">Bộ kiểm + dựng.</param>
    /// <param name="gateway">Cầu nối lõi gửi tin.</param>
    /// <param name="reader">Bộ đọc đối tượng.</param>
    /// <param name="runner">Bộ quét theo lịch.</param>
    /// <param name="scheduler">Cấu hình job quét (đã cấu hình tài khoản chạy chưa).</param>
    /// <param name="users">Bộ kiểm vai trò của lõi (tài khoản job có vai trò ở đơn vị khách sạn không).</param>
    public NotificationLogService(ILogger<NotificationLogService> logger, INotificationLogRepository logs, IReservationRepository reservations, INotificationHotelSettingRepository settings,
        INotificationRuleRepository rules, INotificationScheduleStateRepository states, INotificationAlertSeenRepository seen, IHotelRepository hotels, IHotelContext hotelContext,
        ICurrentUserService currentUser, ITimeSystemView timeSystem, ILogService logService, ITransactionExecutor transaction, ICommandRequestRepository commandRequests,
        INotificationComposer composer, INotificationDispatchGateway gateway, INotificationTargetReader reader, INotificationScheduleRunner runner, IOptions<NotificationSchedulerOptions> scheduler, IAuthorizedUserResolver users)
    {
        _logger = logger;
        _logs = logs;
        _reservations = reservations;
        _settings = settings;
        _rules = rules;
        _states = states;
        _seen = seen;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _currentUser = currentUser;
        _timeSystem = timeSystem;
        _logService = logService;
        _transaction = transaction;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _composer = composer;
        _gateway = gateway;
        _reader = reader;
        _runner = runner;
        _scheduler = scheduler?.Value ?? new NotificationSchedulerOptions();
        _users = users;
    }

    /// <summary>Hàm làm gì: tham số gửi thông báo của khách sạn đang mở; chưa có hàng ⇒ mặc định (CR-07). Tác dụng phụ: một lần đọc.</summary>
    private async Task<NotificationSettingValues> SettingsAsync(CancellationToken ct)
    {
        var row = (await _settings.SearchAsync(cancellationToken: ct)).FirstOrDefault();
        return row is null ? NotificationSettingDefaults.Values : NotificationSettingValues.From(row);   // CR-07
    }

    /// <summary>Hàm làm gì: phản hồi từ chối kèm câu và ô lỗi. Tác dụng phụ: không.</summary>
    private static APIResponse<T> Reject<T>(string message, string? field = null) => APIResponseWith<T>.WithMessage(false, message, field);

    /// <summary>Hàm làm gì: tên hiển thị của mã loại thông báo; mã lạ ⇒ trả lại mã. Tác dụng phụ: không.</summary>
    private static string? TriggerName(string code)
    {
        try
        {
            return NotificationTriggerCodes.FromCode(code).ToDisplayName();
        }
        catch (ArgumentException)
        {
            return code;
        }
    }
}
