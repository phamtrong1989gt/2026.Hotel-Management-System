using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ của MOD-11. Đợt 1 (F-11-01): xem ngày hệ thống — CHỈ ĐỌC (R-11-01-24). Đợt 2 (A-114): xem trước / Đóng ngày (F-11-02), xem trước / Mở lại ngày (F-11-03), nhật ký (F-11-04) — các tệp
/// <c>NightAuditService.Preview.cs</c> · <c>.Close.cs</c> · <c>.Reopen.cs</c> · <c>.Log.cs</c>. Đợt 3 (A-135): xem trước / Sửa ngày hệ thống (F-11-05, TX-18) — <c>.SetDate.cs</c>; Rà soát dữ liệu (F-11-06) ở
/// <see cref="NightAuditScanService"/>. Khách sạn suy từ vai trò (H1; client không gửi <c>HotelId</c>).
/// <para>Lệnh ghi theo TX-08: tra <c>RequestId</c> (<see cref="CommandRequestGuard"/>) → kiểm đầu vào → giao dịch { khoá ĐỘC QUYỀN <c>TimeSystem</c> (<see cref="ITimeSystemRowLock"/>) → ERR-DAY → cổng
/// (<see cref="INightAuditGateRunner"/>) → ghi + nhật ký lõi + sự kiện + lưu OK }.</para>
/// </summary>
public sealed partial class NightAuditService : INightAuditService
{
    /// <summary>Câu khi khách sạn chưa có dòng ngày hệ thống (R-11-01-17, mã gợi ý <c>NO_SYSTEM_DATE</c>).</summary>
    public const string NoSystemDateMessage = NightAuditRules.MsgNoSystemDate;

    private const string LogObjectName = "NightAudit";

    private readonly ILogger<NightAuditService> _logger;
    private readonly ITimeSystemView _timeSystemView;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemRepository _timeSystems;
    private readonly ITimeSystemRowLock _rowLock;
    private readonly INightAuditLogRepository _logs;
    private readonly INightAuditAvailabilityRepository _availability;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IRoomBlockRepository _blocks;
    private readonly INightAuditGateRunner _runner;
    private readonly NightAuditPreviewStore _previews;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ. Tham số: log, VW-01, khách sạn (chỉ đọc), ngữ cảnh khách sạn, ngày hệ thống + khoá TX-08, nhật ký đóng ngày, số phòng khả dụng, phòng / khu vực / khoá phòng (chỉ đọc),
    /// chủ cổng, bản lưu tạm, bộ phát sự kiện, nhật ký lõi, người dùng, giao dịch, ánh xạ tên người dùng, <c>CommandRequest</c>. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="timeSystemView">VW-01.</param>
    /// <param name="hotelRepository">Repository khách sạn (chỉ đọc).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystems">Repository ngày hệ thống.</param>
    /// <param name="rowLock">Khoá hàng TX-08.</param>
    /// <param name="logs">Repository nhật ký đóng ngày.</param>
    /// <param name="availability">Repository số phòng khả dụng.</param>
    /// <param name="rooms">Repository phòng (chỉ đọc).</param>
    /// <param name="zones">Repository khu vực (chỉ đọc).</param>
    /// <param name="blocks">Repository khoá phòng (chỉ đọc).</param>
    /// <param name="runner">Chủ cổng GATE-05 / GATE-06.</param>
    /// <param name="previews">Bản lưu tạm xem trước.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    /// <param name="commandRequests">Repository <c>CommandRequest</c>.</param>
    public NightAuditService(
        ILogger<NightAuditService> logger,
        ITimeSystemView timeSystemView,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        ITimeSystemRepository timeSystems,
        ITimeSystemRowLock rowLock,
        INightAuditLogRepository logs,
        INightAuditAvailabilityRepository availability,
        IRoomRepository rooms,
        IZoneRepository zones,
        IRoomBlockRepository blocks,
        INightAuditGateRunner runner,
        NightAuditPreviewStore previews,
        IEventPublisher events,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        ICommandRequestRepository commandRequests)
    {
        _logger = logger;
        _timeSystemView = timeSystemView;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _timeSystems = timeSystems;
        _rowLock = rowLock;
        _logs = logs;
        _availability = availability;
        _rooms = rooms;
        _zones = zones;
        _blocks = blocks;
        _runner = runner;
        _previews = previews;
        _events = events;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>Đồng hồ UTC+7 (R-11-02-5, R-11-04-7); test đặt được (InternalsVisibleTo).</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.SpecifyKind(AppClock.Now, DateTimeKind.Unspecified);   // [giờ-thật] ĐỒNG HỒ để so ngày đồng hồ với ngày hệ thống (R-11-01-14; A-233 — MỘT đồng hồ, máy chủ đặt UTC+7), không phải mốc nghiệp vụ

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chưa có dòng ⇒ THÀNH CÔNG với <c>HasBusinessDate = false</c> kèm câu «Khách sạn chưa có ngày hệ thống» — giao diện hiện trạng thái rỗng, không phải lỗi nạp (R-11-01-17) [AI-PROPOSED].
    /// <c>ClockDate</c> / <c>LagDays</c> tính ra khi đọc (R-11-01-14, 15). Đơn vị chưa gán khách sạn ⇒ bộ lọc phạm vi trả 400.
    /// </remarks>
    public async Task<APIResponse<NightAuditCurrentDateDTO>> GetCurrentDate(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct);
            // [Guard] Khách sạn của vai trò không còn đọc được ⇒ không bịa dữ liệu hiển thị.
            if (hotel is null)
                return APIResponseWith<NightAuditCurrentDateDTO>.WithMessage(false, ResponseMessages.NotFound);

            var row = await _timeSystemView.GetAsync(ct);
            var clockDate = NightAuditDateRules.ClockDate();
            var data = new NightAuditCurrentDateDTO
            {
                HotelId = hotel.Id,
                HotelCode = hotel.Code,
                HotelName = hotel.Name,
                HasBusinessDate = row is not null,
                BusinessDate = row?.Date,
                ClockDate = clockDate,
                LagDays = row is null ? null : NightAuditDateRules.LagDays(clockDate, row.Date),
            };
            var response = APIResponseWith<NightAuditCurrentDateDTO>.StatusOk(data);
            if (row is null) response.Message = NoSystemDateMessage;
            return response;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditCurrentDateDTO>(ex); }
    }

    private static APIResponse<NightAuditCommandResultDTO> Reject(string code, string message, string? field = null)
    {
        var response = APIResponseWith<NightAuditCommandResultDTO>.WithMessage(false, message, field);
        response.Data = new NightAuditCommandResultDTO { ResultCode = code };
        return response;
    }

    private async Task<Hotel> RequireHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct)
               ?? throw new InvalidOperationException("Khách sạn của vai trò không còn đọc được.");
    }

    private static NightAuditGateLimits Limits(Hotel hotel) => NightAuditGateLimits.From(hotel.GateCheckTimeoutSeconds, hotel.GateRunTimeoutSeconds);

    /// <summary>
    /// [Rule] Ngữ cảnh R-11-02-14 / R-11-03-14: <c>LastCloseAt</c> = Close mới nhất chưa bị Mở lại; <c>DayStartAt</c> = Close của D − 1 (hoặc 00:00 của D); <c>DayEndAt</c> = lúc chạy.
    /// Sửa ngày hệ thống (đợt 3): <paramref name="operation"/> = SetDate, <paramref name="businessDate"/> = FromDate, <paramref name="newDate"/> = N (R-11-05-10, A-135).
    /// </summary>
    private async Task<NightAuditCheckContext> BuildContextAsync(NightAuditGate gate, NightAuditCheckMode mode, DateTime businessDate, DateTime now, Hotel hotel, CancellationToken ct,
        ENightAuditAction? operation = null, DateTime? newDate = null)
    {
        var day = businessDate.Date;
        var latest = await _logs.GetLatestAsync(ct);
        var openClose = await _logs.GetLatestOpenCloseAsync(ct);
        var previous = await _logs.GetLatestCloseBeforeAsync(day, ct);
        return new NightAuditCheckContext
        {
            HotelId = hotel.Id,
            Gate = gate,
            Mode = mode,
            Operation = operation ?? (gate == NightAuditGate.Close ? ENightAuditAction.Close : ENightAuditAction.Reopen),
            BusinessDate = day,
            NewDate = newDate?.Date,
            Now = now,
            LastCloseAt = openClose?.CreatedDate,
            DayStartAt = previous is not null && previous.Date.Date == day.AddDays(-1) ? previous.CreatedDate : day,
            DayEndAt = now,
            LatestLog = latest,
            LatestOpenClose = openClose,
            ActingUserId = _currentUser.UserId,
            ReopenDayWithinHours = hotel.ReopenDayWithinHours,
        };
    }

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var refs = userIds.Where(x => x > 0).Distinct().Select(id => new NightAuditUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return [];
        await _userMapping.MapUserObjectsAsync<NightAuditUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        return refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private async Task WriteCoreLogAsync(NightAuditLog log, IEnumerable<string> lines)
    {
        var id = log.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await _logService.AddLogsAsync(lines.Select(x => new LogLine(LogObjectName, id, x)).ToList());
    }

    /// <summary>
    /// [Rule] A-123(1): phát EV-10 / EV-11 SAU commit; lỗi của bên nhận chỉ ghi log (không rollback, không đổi kết quả lệnh) — chống trùng / thử lại chờ outbox A-55.
    /// [Rule] Token của yêu cầu KHÔNG được dùng ở đây: ngày đã đóng / mở lại (commit rồi) mà người dùng đóng tab ⇒ token huỷ ⇒ bộ phát dừng trước bên nhận đầu tiên, lỗi bị nuốt ⇒ không ghi ShiftDayCut,
    /// buồng không về «Chưa dọn», không có thông báo trong khi màn vẫn thấy «Đã đóng» (R-11-02-45). Phát sau commit dùng <see cref="CancellationToken.None"/>.
    /// </summary>
    private async Task PublishAfterCommitAsync<TEvent>(TEvent @event) where TEvent : class
    {
        try
        {
            await _events.PublishAsync(@event, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Đóng ngày: bên nhận sự kiện {EventType} lỗi sau commit (đã đóng / mở lại ngày, chờ outbox A-55 để thử lại)", typeof(TEvent).Name);
        }
    }

    /// <summary>Hàm làm gì: lỗi có phải do ĐANG BẬN (chờ khoá quá hạn, hoặc bị SQL Server chọn làm nạn nhân bế tắc 1205) không; cả hai đã hoàn tác hết nên người dùng chỉ cần bấm lại (A-238). Tham số: ex — ngoại lệ. Trả về: có / không. Tác dụng phụ: không.</summary>
    private static bool IsBusy(Exception ex)
        => ex is TimeSystemLockTimeoutException || (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex));

    private async Task PublishCloseFailedAsync(int? hotelId, DateTime? date, string reasonCode)
    {
        if (hotelId is null || date is null)
            return;
        try
        {
            await _events.PublishAsync(new NightAuditCloseFailedEvent(hotelId.Value, date.Value.Date, reasonCode, Clock()), CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Đóng ngày: không phát được EV-23 {ReasonCode}", reasonCode);
        }
    }
}
