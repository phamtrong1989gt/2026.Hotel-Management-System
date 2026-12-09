using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần VẬN HÀNH của <see cref="NotificationLogService"/>: M5 / M6 trạng thái quét + Chạy ngay (F-14-05 R-14-05-1, 5, 20, 24 — không adm.Log, R-14-05-30) và M7 / M8 cảnh báo + huy hiệu + Đánh dấu đã xem
/// (F-14-06 R-14-06-18…27 — không adm.Log, R-14-06-26).
/// </summary>
public partial class NotificationLogService
{
    /// <inheritdoc />
    public async Task<APIResponse<NotificationScheduleDTO>> GetSchedule(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.GetHotelIdAsync(ct);
            var hotel = hotelId is { } hid ? await _hotels.GetByIdAsync(hid, cancellationToken: ct) : null;
            if (hotel is null)
                return Reject<NotificationScheduleDTO>(NotificationLogRules.MsgNotFound);   // R-14-05-1
            var businessDate = (await _timeSystem.GetAsync(ct))?.Date;
            var settings = await SettingsAsync(ct);
            var jobMessage = JobAccountMessage(hotel.DepartmentMappingId);
            var triggers = NotificationLogRules.MilestoneTriggers.ToList();
            var activeRules = await _rules.SearchAsync(predicate: x => x.IsActive && triggers.Contains(x.TriggerCode), select: x => x.TriggerCode, cancellationToken: ct);
            var states = await _states.SearchAsync(cancellationToken: ct);
            var dto = new NotificationScheduleDTO
            {
                HotelId = hotel.Id,
                HotelName = hotel.Name,
                BusinessDate = businessDate,
                ClockNow = AppClock.Now,
                ScanIntervalMinutes = settings.ScanIntervalMinutes,
                CanRunNow = businessDate is not null,
                Message = businessDate is null ? NotificationLogRules.MsgNoSystemDate : null,   // R-14-05-5
                AutoScanConfigured = jobMessage is null,
                AutoScanMessage = jobMessage,   // vòng sửa 3 — GAP G1: cấu hình + vai trò của tài khoản job ở đơn vị khách sạn này
                Rows = triggers.Select(t =>
                {
                    var state = states.FirstOrDefault(x => x.TriggerCode == t);
                    return new NotificationScheduleRowDTO
                    {
                        TriggerCode = t,
                        TriggerName = TriggerName(t),
                        ActiveRuleCount = activeRules.Count(x => x == t),
                        LastScanAt = state?.LastScanAt,
                        LastCandidateCount = state?.LastCandidateCount,
                        LastEmittedCount = state?.LastEmittedCount,
                        LastError = state?.LastError,
                        DaySkipSince = state?.DaySkipSince,
                    };
                }).ToList(),
            };
            return APIResponseWith<NotificationScheduleDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationScheduleDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: job quét tự động có chạy được cho khách sạn này không — cấu hình có mặt VÀ tài khoản RunAs giữ vai trò RunAsRoleCode ở đơn vị của khách sạn (CÙNG đường kiểm vai trò với HotelContext mà job dùng).
    /// Tham số: đơn vị của khách sạn. Trả về: null khi chạy được, ngược lại câu cảnh báo. Tác dụng phụ: đọc bộ nhớ đệm quyền của lõi.
    /// </summary>
    /// <param name="departmentId">Hotel.DepartmentMappingId.</param>
    /// <returns>Câu cảnh báo hoặc null.</returns>
    private string? JobAccountMessage(int departmentId)
    {
        if (!_scheduler.IsRunnable)
            return NotificationLogRules.MsgJobNotConfigured;
        return departmentId > 0 && _users.GetRoleActionHashes(_scheduler.RunAsUserId, _scheduler.RunAsRoleCode!.Trim(), departmentId) is not null
            ? null
            : NotificationLogRules.MsgJobNoRoleAtHotel;
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationRunNowResultDTO>> RunNow(CancellationToken ct = default)
    {
        try
        {
            if ((await _timeSystem.GetAsync(ct)) is null)
                return Reject<NotificationRunNowResultDTO>(NotificationLogRules.MsgNoSystemDate);   // R-14-05-24: NO_SYSTEM_DATE, không quét
            var result = await _runner.RunAsync(maintenance: false, ct);   // bước 2…6 của lượt quét, cùng cổng giờ
            var dto = new NotificationRunNowResultDTO { CandidateCount = result.CandidateCount, EmittedCount = result.EmittedCount, Errors = result.Errors.ToList() };
            return APIResponseWith<NotificationRunNowResultDTO>.StatusOk(dto,
                string.Format(CultureInfo.InvariantCulture, "Đã quét: {0} ứng viên, {1} nhắc đã phát", result.CandidateCount, result.EmittedCount));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRunNowResultDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<NotificationAlertDTO>>> SearchAlerts(NotificationAlertSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            if (command.PageSize > NotificationLogRules.MaxPageSize)
                return Reject<List<NotificationAlertDTO>>(NotificationLogRules.MsgPageSizeInvalid, "PageSize");   // R-14-06-19
            var rangeError = NotificationLogRules.ValidateRange(command.FromDate, command.ToDate, out var from, out var to);
            if (rangeError is not null)
                return Reject<List<NotificationAlertDTO>>(rangeError.Value.Message, rangeError.Value.Field);
            var trigger = string.IsNullOrWhiteSpace(command.TriggerCode) ? null : command.TriggerCode.Trim();
            if (trigger is not null && !NotificationLogRules.AlertTriggers.Contains(trigger))
                return Reject<List<NotificationAlertDTO>>(NotificationLogRules.MsgTypeInvalid, "TriggerCode");   // TYPE_INVALID
            var onlyHigh = command.OnlyHighAlert == true;
            Expression<Func<NotificationLog, bool>> predicate = x => x.Channel == (byte)ENotificationChannel.Internal
                && (x.Status == (byte)ENotificationLogStatus.Sent || (x.Status == (byte)ENotificationLogStatus.Failed && x.ReasonCode == NotificationReasonCodes.DataUnreadable))
                && x.CreatedDate >= from && x.CreatedDate < to && (trigger == null || x.TriggerCode == trigger) && (!onlyHigh || x.IsHighAlert);
            var page = await _logs.SearchPagedAsync(Math.Max(1, command.PageIndex), ListStandard.ClampPageSize(command.PageSize, NotificationLogRules.DefaultPageSize, NotificationLogRules.MaxPageSize),
                predicate, q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct);
            var items = (page.Data ?? []).Select(ToAlert).ToList();
            return APIResponse<List<NotificationAlertDTO>>.CreatePaged(items, page.Total, page.PageSize, page.PageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<NotificationAlertDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationAlertDTO>> GetAlert(int id, CancellationToken ct = default)
    {
        try
        {
            var scope = AlertScope();
            var row = (await _logs.SearchAsync(predicate: x => x.Id == id, cancellationToken: ct)).FirstOrDefault();
            if (row is null || !scope.Compile()(row))
                return Reject<NotificationAlertDTO>(NotificationLogRules.MsgNotFound);   // R-14-06-1
            return APIResponseWith<NotificationAlertDTO>.StatusOk(ToAlert(row));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationAlertDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationAlertSummaryDTO>> AlertSummary(CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<NotificationAlertSummaryDTO>.StatusOk(await SummaryAsync(ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationAlertSummaryDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NotificationAlertSummaryDTO>> MarkSeen(CancellationToken ct = default)
    {
        try
        {
            var userId = _currentUser.UserId;
            if (userId <= 0)
                return Reject<NotificationAlertSummaryDTO>(NotificationLogRules.MsgNotFound);
            var now = AppClock.Now;
            var row = (await _seen.SearchAsync(false, x => x.UserId == userId, cancellationToken: ct)).FirstOrDefault();
            if (row is null)
                await _seen.AddAsync(new NotificationAlertSeen { UserId = userId, LastSeenAt = now }, ct);
            else
            {
                row.LastSeenAt = now;
                _seen.Update(row);
            }

            try
            {
                await _seen.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                _logger.LogInformation("Đánh dấu đã xem: dòng mốc vừa được tạo song song — bỏ qua (mốc đã gần bằng bây giờ)");
            }

            return APIResponseWith<NotificationAlertSummaryDTO>.StatusOk(await SummaryAsync(ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationAlertSummaryDTO>(ex); }
    }

    /// <summary>[Rule] R-14-06-24, 27: số cảnh báo sau mốc của người dùng (chưa có mốc ⇒ 7 ngày); dải «chưa đóng ngày» khi DaySkipSince cách bây giờ ≥ 2 chu kỳ quét.</summary>
    private async Task<NotificationAlertSummaryDTO> SummaryAsync(CancellationToken ct)
    {
        var now = AppClock.Now;
        var userId = _currentUser.UserId;
        var lastSeen = (await _seen.SearchAsync(predicate: x => x.UserId == userId, select: x => (DateTime?)x.LastSeenAt, cancellationToken: ct)).FirstOrDefault();
        var since = lastSeen ?? now.Date.AddDays(-(NotificationLogRules.DefaultRangeDays - 1));
        var count = await _logs.CountAsync(x => x.Channel == (byte)ENotificationChannel.Internal && x.CreatedDate > since
            && (x.Status == (byte)ENotificationLogStatus.Sent || (x.Status == (byte)ENotificationLogStatus.Failed && x.ReasonCode == NotificationReasonCodes.DataUnreadable)), ct);

        string? banner = null;
        var dayTriggers = NotificationLogRules.DayBasedTriggers.ToList();
        var skips = await _states.SearchAsync(predicate: x => dayTriggers.Contains(x.TriggerCode) && x.DaySkipSince != null, select: x => x.DaySkipSince, cancellationToken: ct);
        if (skips.Count > 0)
        {
            var settings = await SettingsAsync(ct);
            var first = skips.Min()!.Value;
            if (now - first >= TimeSpan.FromMinutes(2 * settings.ScanIntervalMinutes))
            {
                var day = (await _timeSystem.GetAsync(ct))?.Date;
                banner = string.Format(CultureInfo.InvariantCulture, "Khách sạn chưa đóng ngày {0}: nhắc Check-in, nhắc Check-out và chúc mừng sinh nhật chưa được gửi",
                    day?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty);
            }
        }

        return new NotificationAlertSummaryDTO { NewAlertCount = count, LastSeenAt = lastSeen, DayNotClosedBanner = banner };
    }

    /// <summary>[Rule] R-14-06-18: tập cảnh báo = Internal Sent + Internal Failed KHONG_DOC_DUOC_DU_LIEU.</summary>
    private static Expression<Func<NotificationLog, bool>> AlertScope()
        => x => x.Channel == (byte)ENotificationChannel.Internal
            && (x.Status == (byte)ENotificationLogStatus.Sent || (x.Status == (byte)ENotificationLogStatus.Failed && x.ReasonCode == NotificationReasonCodes.DataUnreadable));


    /// <summary>Hàm làm gì: dựng dòng cảnh báo (M7 / M8) từ dòng nhật ký; dòng Failed ⇒ «Lỗi dựng nội dung» (R-14-06-15). Tác dụng phụ: không.</summary>
    private static NotificationAlertDTO ToAlert(NotificationLog row) => new()
    {
        Id = row.Id,
        CreatedDate = row.CreatedDate,
        TriggerCode = row.TriggerCode,
        TriggerName = TriggerName(row.TriggerCode),
        Status = (ENotificationLogStatus)row.Status,
        ReasonCode = row.ReasonCode,
        IsHighAlert = row.IsHighAlert,
        RenderedSubject = row.RenderedSubject,
        RenderedBody = row.RenderedBody,
        IsRenderError = row.Status == (byte)ENotificationLogStatus.Failed,
    };
}
