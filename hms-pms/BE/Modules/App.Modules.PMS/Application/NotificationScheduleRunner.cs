using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using System.Security.Claims;
using App.Modules.PMS.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationScheduleRunner"/> (F-14-05 R-14-05-2…14, 20…23; F-14-04 R-14-04-30, 47). Chỉ đọc dữ liệu module khác (R-14-05-25); ghi <see cref="NotificationScheduleState"/> + EV-17;
/// lỗi một loại mốc ghi <c>LastError</c> và KHÔNG dừng loại khác (SCAN_FAILED).
/// </summary>
public sealed class NotificationScheduleRunner : INotificationScheduleRunner
{
    private const int RetryBatch = 200;
    private readonly IHotelContext _hotelContext;
    private readonly IHotelRepository _hotels;
    private readonly INotificationHotelSettingRepository _settings;
    private readonly INotificationRuleRepository _rules;
    private readonly INotificationScheduleStateRepository _states;
    private readonly INotificationLogRepository _logs;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly ICustomerRepository _customers;
    private readonly ITimeSystemView _timeSystem;
    private readonly IEventPublisher _events;
    private readonly INotificationTargetReader _reader;
    private readonly INotificationSender _sender;
    private readonly IServiceScopeFactory _scopes;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<NotificationScheduleRunner> _logger;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: ngữ cảnh khách sạn, các repository, VW-01, bộ phát sự kiện, bộ đọc đối tượng, khung gửi, bộ che, log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="hotels">Khách sạn.</param>
    /// <param name="settings">Tham số gửi thông báo.</param>
    /// <param name="rules">Quy tắc.</param>
    /// <param name="states">Trạng thái quét.</param>
    /// <param name="logs">Nhật ký gửi.</param>
    /// <param name="reservations">Đơn.</param>
    /// <param name="rooms">Phòng-đơn.</param>
    /// <param name="roomCustomers">Khách ở phòng.</param>
    /// <param name="customers">Khách.</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    /// <param name="events">Bộ phát sự kiện.</param>
    /// <param name="reader">Bộ đọc đối tượng.</param>
    /// <param name="sender">Khung gửi.</param>
    /// <param name="scopes">Nhà máy scope DI (mỗi bước bảo trì một scope riêng).</param>
    /// <param name="http">HttpContext hiện tại (job: đổi người thực hiện của bước che hết hạn sang Hệ thống).</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationScheduleRunner(IHotelContext hotelContext, IHotelRepository hotels, INotificationHotelSettingRepository settings, INotificationRuleRepository rules,
        INotificationScheduleStateRepository states, INotificationLogRepository logs, IReservationRepository reservations,
        IReservationRoomRepository rooms, IReservationRoomCustomerRepository roomCustomers, ICustomerRepository customers, ITimeSystemView timeSystem, IEventPublisher events,
        INotificationTargetReader reader, INotificationSender sender, IServiceScopeFactory scopes, IHttpContextAccessor http, ILogger<NotificationScheduleRunner> logger)
    {
        _hotelContext = hotelContext;
        _hotels = hotels;
        _settings = settings;
        _rules = rules;
        _states = states;
        _logs = logs;
        _reservations = reservations;
        _rooms = rooms;
        _roomCustomers = roomCustomers;
        _customers = customers;
        _timeSystem = timeSystem;
        _events = events;
        _reader = reader;
        _sender = sender;
        _scopes = scopes;
        _http = http;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> IsDueAsync(DateTime now, CancellationToken ct = default)
    {
        var interval = (await SettingsAsync(ct)).ScanIntervalMinutes;
        var last = (await _states.SearchAsync(select: x => x.LastScanAt, cancellationToken: ct)).Where(x => x != null).Select(x => x!.Value).DefaultIfEmpty(DateTime.MinValue).Min();
        return last == DateTime.MinValue || now - last >= TimeSpan.FromMinutes(Math.Max(1, interval));
    }

    /// <inheritdoc />
    public async Task<NotificationScanResult> RunAsync(bool maintenance, CancellationToken ct = default)
    {
        var hotelId = await _hotelContext.GetHotelIdAsync(ct) ?? throw new InvalidOperationException("Quét theo lịch cần ngữ cảnh khách sạn (H1).");
        var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct) ?? throw new InvalidOperationException("Khách sạn không còn.");
        var settings = await SettingsAsync(ct);
        var now = AppClock.Now;
        var businessDate = (await _timeSystem.GetAsync(ct))?.Date.Date;
        var dayError = businessDate is null ? NotificationLogRules.MsgNoSystemDate : businessDate.Value < now.Date ? NotificationLogRules.MsgDayNotClosed : null;   // R-14-05-5, 6
        var triggers = NotificationLogRules.MilestoneTriggers.ToList();
        var rules = await _rules.SearchAsync(predicate: x => x.IsActive && triggers.Contains(x.TriggerCode), orderBy: q => q.OrderBy(x => x.Id), cancellationToken: ct);
        var states = await EnsureStatesAsync(ct);
        var candidates = 0;
        var emitted = 0;
        var errors = new List<string>();

        foreach (var trigger in NotificationLogRules.MilestoneTriggers)
        {
            var state = states.First(x => x.TriggerCode == trigger);

            var messages = new List<string>();
            if (state.LastScanAt is { } last && (now - last).TotalMinutes > 1.5 * settings.ScanIntervalMinutes)
                messages.Add(string.Format(CultureInfo.InvariantCulture, "Quét trễ: {0} phút kể từ lần quét trước", (int)(now - last).TotalMinutes));   // R-14-05-21
            var dayBased = NotificationLogRules.DayBasedTriggers.Contains(trigger);
            int found = 0, sent = 0;
            if (dayBased && dayError is not null)
            {
                messages.Insert(0, dayError);
                state.DaySkipSince ??= now;   // R-14-05-23
            }
            else
            {
                if (dayBased)
                    state.DaySkipSince = null;
                foreach (var rule in rules.Where(x => x.TriggerCode == trigger && x.Channel != null))
                {
                    try
                    {
                        var warn = IntervalWarning(rule, settings.ScanIntervalMinutes);
                        if (warn is not null)
                            messages.Add(warn);   // R-14-05-22: vẫn quét
                        var list = await CandidatesAsync(rule, hotel, businessDate, now, ct);
                        found += list.Count;
                        foreach (var (objectId, target) in list)
                        {
                            var prefix = NotificationLogRules.DedupPrefix(trigger, (trigger == NotificationTriggerCodes.BirthdayGreeting ? "C" : "R") + objectId.ToString(CultureInfo.InvariantCulture) + "@" + NotificationLogRules.Day(target), rule.Channel);
                            if (emitted + sent >= NotificationLogRules.EmitLimitPerRun)
                                break;   // trần mỗi lượt (vòng sửa 2): phần còn lại để lượt sau (khoá DedupKey chống trùng)
                            if (await _logs.AnyAsync(x => x.DedupKey.StartsWith(prefix), ct))
                                continue;   // R-14-05-14
                            await _events.PublishAsync(new NotificationMilestoneEvent(Guid.NewGuid().ToString("N"), hotelId, rule.Id, trigger, target, objectId, now), ct);   // R-14-05-13 (trong tiến trình)
                            sent++;
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Quét {Trigger} lỗi ở khách sạn #{HotelId}", trigger, hotelId);
                        messages.Add("Quét lỗi: " + ex.GetType().Name);   // SCAN_FAILED
                    }
                }
            }

            state.LastScanAt = now;
            state.LastCandidateCount = found;
            state.LastEmittedCount = sent;
            state.LastError = NotificationLogRules.Cut(messages.Count == 0 ? null : string.Join("; ", messages), 1000);
            candidates += found;
            emitted += sent;
            errors.AddRange(messages);
        }

        try
        {
            await _states.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Lưu trạng thái quét lỗi (lượt quét song song?) — nhắc đã phát vẫn giữ, lượt sau ghi lại");   // không trả lỗi sau khi đã gửi
            foreach (var state in states)
            {
                try
                {
                    await _states.ReloadEntityAsync(state, CancellationToken.None);   // vòng sửa 3: bỏ thay đổi hỏng TRƯỚC bước sau (RetryAsync lưu chung DbContext) — một lỗi không kéo bước sau
                }
                catch (Exception reloadError) when (reloadError is not OperationCanceledException)
                {
                    _logger.LogWarning(reloadError, "Không nạp lại được dòng trạng thái quét {Trigger}", state.TriggerCode);
                }
            }
        }

        if (maintenance)
        {
            await RunStepAsync("thử lại", () => RetryAsync(settings, businessDate, ct));
            await RunIsolatedAsync("dọn dòng đệm", asSystem: false, (sp) => PurgeBatchItemsAsync(sp.GetRequiredService<INotificationBatchItemRepository>(), now, ct), ct);
            await RunIsolatedAsync("che hết hạn lưu", asSystem: true, (sp) => sp.GetRequiredService<INotificationAddressMasker>().MaskExpiredAsync(settings.AddressRetentionDays, now, ct), ct);   // Ở CUỐI (R-14-04-47)
        }

        return new NotificationScanResult(candidates, emitted, errors);
    }

    /// <summary>Hàm làm gì: tham số gửi thông báo của khách sạn đang quét; chưa có hàng ⇒ mặc định (CR-07). Tác dụng phụ: một lần đọc.</summary>
    private async Task<NotificationSettingValues> SettingsAsync(CancellationToken ct)
    {
        var row = (await _settings.SearchAsync(cancellationToken: ct)).FirstOrDefault();
        return row is null ? NotificationSettingDefaults.Values : NotificationSettingValues.From(row);   // CR-07
    }

    /// <summary>[Rule] R-14-05-22: chu kỳ quét &gt; nửa số phút nhắc của quy tắc loại phút.</summary>
    private static string? IntervalWarning(NotificationRule rule, int interval)
    {
        if (rule.TriggerCode is not (NotificationTriggerCodes.CheckOutReminder or NotificationTriggerCodes.HoldUntilAlert) || rule.LeadOffset is not { } lead || interval * 2 <= lead)
            return null;
        return string.Format(CultureInfo.InvariantCulture, "Chu kỳ quét {0} phút quá lớn so với số phút nhắc {1} của quy tắc {2}", interval, lead, rule.TriggerCode);
    }

    /// <summary>[Rule] R-14-05-8…11: ứng viên (mã đối tượng, ngày mục tiêu) của một quy tắc; cổng giờ <c>SendAtTime</c> không bị bỏ qua (R-14-05-24).</summary>
    private async Task<List<(int ObjectId, DateTime Target)>> CandidatesAsync(NotificationRule rule, Hotel hotel, DateTime? businessDate, DateTime now, CancellationToken ct)
    {
        var lead = rule.LeadOffset ?? 0;
        var gateOpen = rule.SendAtTime is not { } at || TimeOnly.FromDateTime(now) >= at;
        switch (rule.TriggerCode)
        {
            case NotificationTriggerCodes.CheckInReminder when businessDate is { } d && gateOpen:
            {
                var target = d.AddDays(lead);
                var next = target.AddDays(1);
                var ids = await _rooms.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Booked && x.CheckInTime >= target && x.CheckInTime < next, select: x => x.ReservationId, cancellationToken: ct);
                return ids.Distinct().Select(x => (x, target)).ToList();
            }

            case NotificationTriggerCodes.CheckOutReminder when businessDate is { } d:
            {
                var next = d.AddDays(1);
                var rows = await _rooms.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Checkin && x.RentalType == ERentalType.Day && x.CheckOutTime >= d && x.CheckOutTime < next,
                    select: x => new ReservationRoom { Id = x.Id, ReservationId = x.ReservationId, StdCheckOutTime = x.StdCheckOutTime }, cancellationToken: ct);
                var hotelStd = TimeOnly.TryParse(hotel.SettingCheckOutTime, CultureInfo.InvariantCulture, out var hs) ? hs : new TimeOnly(12, 0);
                return rows.Where(x =>
                    {
                        var std = d.Add((x.StdCheckOutTime ?? hotelStd).ToTimeSpan());
                        return std.AddMinutes(-lead) <= now && now < std;
                    })
                    .Select(x => x.ReservationId).Distinct().Select(x => (x, d)).ToList();
            }

            case NotificationTriggerCodes.BirthdayGreeting when businessDate is { } d && gateOpen:
            {
                var target = d.AddDays(lead);
                var roomIds = await _rooms.SearchAsync(predicate: x => x.Status == EReservationRoomStatus.Checkin, select: x => x.Id, cancellationToken: ct);
                if (roomIds.Count == 0)
                    return [];
                var customerIds = (await _roomCustomers.SearchAsync(predicate: x => roomIds.Contains(x.ReservationRoomId) && x.CheckOutTime == null, select: x => x.CustomerId, cancellationToken: ct)).Distinct().ToList();
                if (customerIds.Count == 0)
                    return [];
                var people = await _customers.SearchAsync(predicate: x => customerIds.Contains(x.Id) && !x.IsAnonymized && x.Birthday != null,
                    select: x => new Customer { Id = x.Id, Birthday = x.Birthday }, cancellationToken: ct);
                return people.Where(x => IsBirthday(x.Birthday!.Value, target)).Select(x => (x.Id, target)).ToList();
            }

            case NotificationTriggerCodes.HoldUntilAlert:
            {
                var until = now.AddMinutes(lead);
                var held = await _reservations.SearchAsync(predicate: x => x.IsHold && x.HoldUntil != null && x.HoldUntil > now && x.HoldUntil <= until,
                    select: x => new Reservation { Id = x.Id, HoldUntil = x.HoldUntil }, cancellationToken: ct);
                if (held.Count == 0)
                    return [];
                var heldIds = held.Select(x => x.Id).ToList();
                var booked = (await _rooms.SearchAsync(predicate: x => heldIds.Contains(x.ReservationId) && x.Status == EReservationRoomStatus.Booked, select: x => x.ReservationId, cancellationToken: ct)).ToHashSet();
                return held.Where(x => booked.Contains(x.Id)).Select(x => (x.Id, x.HoldUntil!.Value.Date)).ToList();
            }

            default:
                return [];
        }
    }

    /// <summary>[Rule] R-14-05-10: cùng ngày và tháng; 29/02 tính là 28/02 ở năm không nhuận.</summary>
    private static bool IsBirthday(DateTime birthday, DateTime target)
    {
        if (birthday.Month == 2 && birthday.Day == 29 && !DateTime.IsLeapYear(target.Year))
            return target.Month == 2 && target.Day == 28;
        return birthday.Month == target.Month && birthday.Day == target.Day;
    }

    /// <summary>[Rule] R-14-04-30…33: tự thử lại dòng Failed còn lượt; đối tượng không còn hợp lệ ⇒ Skipped mang PreviousLogId (kết thúc chuỗi).</summary>
    private async Task RetryAsync(NotificationSettingValues settings, DateTime? businessDate, CancellationToken ct)
    {
        if (settings.RetryCount <= 0)
            return;   // R-14-04-31
        var now = AppClock.Now;
        var due = now.AddMinutes(-settings.RetryIntervalMinutes);
        var oldest = now.AddHours(-settings.RetryWindowHours - 1);
        var maxAttempt = 1 + settings.RetryCount;
        var failed = (byte)ENotificationLogStatus.Failed;
        var rows = await _logs.SearchTopAsync(RetryBatch, x => x.Status == failed && (x.Channel == (byte)ENotificationChannel.Email || x.Channel == (byte)ENotificationChannel.Sms)
                && !x.IsManualResend && !x.IsAddressMasked && x.AttemptNo < maxAttempt && x.CreatedDate <= due && x.CreatedDate > oldest && x.ReasonCode != NotificationReasonCodes.UnknownResult,
            q => q.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id), cancellationToken: ct);
        foreach (var row in rows)
        {
            try
            {
                var rowId = row.Id;
                if (await _logs.AnyAsync(x => x.PreviousLogId == rowId, ct))
                    continue;
                var baseKey = NotificationLogRules.BaseKey(row.DedupKey);
                var chainStart = (await _logs.SearchAsync(predicate: x => x.DedupKey == baseKey, select: x => (DateTime?)x.CreatedDate, cancellationToken: ct)).FirstOrDefault() ?? row.CreatedDate;
                if (!NotificationLogRules.IsRetryDue(row, settings.RetryCount, settings.RetryIntervalMinutes, settings.RetryWindowHours, chainStart, now))
                    continue;
                var request = new NotificationSendRequest
                {
                    HotelId = row.HotelId, TriggerCode = row.TriggerCode, Channel = (ENotificationChannel)row.Channel!.Value, TemplateId = row.TemplateId ?? 0, CustomerId = row.CustomerId,
                    Address = row.RecipientAddress, ReservationId = row.ReservationId, ReservationRoomId = row.ReservationRoomId, EInvoiceId = row.EInvoiceId, SourceEventId = row.SourceEventId,
                    BatchId = row.BatchId, RenderContext = row.RenderContext, AttemptNo = row.AttemptNo + 1, PreviousLogId = row.Id, DedupKey = NotificationLogRules.AttemptKey(row.DedupKey, row.AttemptNo + 1),
                    Values = await _reader.ReadValuesAsync(row.TriggerCode, row.ReservationId, row.ReservationRoomId, row.CustomerId, row.RenderContext, ct),
                };
                var reason = await _reader.CheckAsync(row.TriggerCode, row.ReservationId, row.ReservationRoomId, row.CustomerId, NotificationLogRules.TargetDateOf(row.DedupKey), businessDate, now, ct);
                if (reason is not null)
                    await _sender.SkipAsync(request, reason, withRule: true, ct);   // R-14-04-32, 33
                else
                    await _sender.SendAsync(request, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Tự thử lại dòng nhật ký #{LogId} lỗi — thử lại ở lượt sau", row.Id);
            }
        }
    }

    /// <summary>[Rule] R-14-05-4 [AI-PROPOSED]: xoá thật dòng đệm đã gộp quá 7 ngày (đọc theo dõi rồi xoá, không xoá hàng loạt bằng câu lệnh). Gửi dòng đệm quá 24 giờ thuộc F-14-02 (#43 đợt 2).</summary>
    /// <param name="batchItems">Repository vùng đệm (scope riêng).</param>
    /// <param name="now">Bây giờ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private static async Task PurgeBatchItemsAsync(INotificationBatchItemRepository batchItems, DateTime now, CancellationToken ct)
    {
        var limit = now.AddDays(-NotificationLogRules.ConsumedBatchRetentionDays);
        var rows = await batchItems.SearchTopAsync(NotificationLogRules.MaskBatchSize, x => x.ConsumedDate != null && x.ConsumedDate < limit, q => q.OrderBy(x => x.Id), cancellationToken: ct);
        if (rows.Count == 0)
            return;
        foreach (var row in rows)
            batchItems.Delete(row);
        await batchItems.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT bước bảo trì trong scope DI RIÊNG (một dòng hỏng không chặn bước khác — vòng sửa 2); <paramref name="asSystem"/> = true và đang ở job (HttpContext dựng tay) ⇒ người thực hiện của nhật ký lõi
    /// là Hệ thống (sid 0 — R-14-04-47, A-59) trong lúc bước chạy. Ngữ cảnh khách sạn của scope được phân giải TRƯỚC khi đổi người. Lỗi ⇒ log, không ném.
    /// </summary>
    /// <param name="step">Tên bước (log).</param>
    /// <param name="asSystem">Ghi nhật ký với người thực hiện Hệ thống.</param>
    /// <param name="work">Việc với service provider của scope riêng.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private async Task RunIsolatedAsync(string step, bool asSystem, Func<IServiceProvider, Task> work, CancellationToken ct)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IHotelContext>().PrefetchAsync(ct);
            var http = _http.HttpContext;
            var swap = asSystem && http is not null && http.Items.ContainsKey(NotificationLogRules.JobContextKey);
            var previous = http?.User;
            if (swap)
                http!.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sid", "0")], "pms-notification-system"));
            try
            {
                await work(scope.ServiceProvider);
            }
            finally
            {
                if (swap && previous is not null)
                    http!.User = previous;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lượt chạy thông báo: bước {Step} lỗi — bước sau vẫn chạy", step);
        }
    }

    /// <summary>Hàm làm gì: lấy (theo dõi) bốn dòng trạng thái quét, tạo dòng còn thiếu và LƯU NGAY; trùng khoá duy nhất (lượt quét song song vừa tạo) ⇒ bỏ dòng thêm, đọc lại (vòng sửa 2). Tác dụng phụ: INSERT tối đa bốn dòng.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Bốn dòng trạng thái (đang theo dõi).</returns>
    private async Task<List<NotificationScheduleState>> EnsureStatesAsync(CancellationToken ct)
    {
        var states = await _states.SearchAsync(false, cancellationToken: ct);
        var added = NotificationLogRules.MilestoneTriggers.Where(t => states.All(x => x.TriggerCode != t)).Select(t => new NotificationScheduleState { TriggerCode = t }).ToList();
        if (added.Count == 0)
            return states;
        foreach (var row in added)
            await _states.AddAsync(row, ct);
        try
        {
            await _states.SaveChangesAsync(ct);
            states.AddRange(added);
            return states;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            foreach (var row in added)
                _states.Delete(row);   // bỏ dòng Added khỏi bộ theo dõi
            return await _states.SearchAsync(false, cancellationToken: ct);
        }
    }

    /// <summary>Hàm làm gì: chạy MỘT bước trong scope hiện tại; lỗi ⇒ log, không ném. Tham số: tên bước, việc. Trả về: tác vụ. Tác dụng phụ: theo việc.</summary>
    /// <param name="step">Tên bước.</param>
    /// <param name="work">Việc.</param>
    /// <returns>Tác vụ.</returns>
    private async Task RunStepAsync(string step, Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lượt chạy thông báo: bước {Step} lỗi — bước sau vẫn chạy", step);
        }
    }
}
