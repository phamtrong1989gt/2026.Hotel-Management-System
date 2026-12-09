using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationSender"/> (F-14-04 K73; DEV CHỐT 1, 2). Khoá phiên theo R-14-04-13 (gửi đầu: (HotelId, DedupKey), chờ <c>Messaging:HttpTimeoutSeconds × MaxFallbackAttempts + 5</c>;
/// thử lại: (HotelId, Id dòng nguồn)); lời gọi lõi chạy NGOÀI giao dịch; dòng ghi bằng MỘT lần lưu; trùng khoá duy nhất ⇒ coi như đã có (R-14-04-12).
/// </summary>
public sealed class NotificationSender : INotificationSender
{
    private readonly INotificationLogRepository _logs;
    private readonly INotificationComposer _composer;
    private readonly INotificationDispatchGateway _gateway;
    private readonly ILogger<NotificationSender> _logger;
    private readonly TimeSpan _lockTimeout;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: repository nhật ký, bộ kiểm + dựng, cầu nối lõi, cấu hình (Messaging), log. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logs">Repository nhật ký gửi.</param>
    /// <param name="composer">Bộ kiểm + dựng.</param>
    /// <param name="gateway">Cầu nối lõi gửi tin.</param>
    /// <param name="configuration">Cấu hình (mục Messaging của lõi).</param>
    /// <param name="logger">Log máy chủ.</param>
    public NotificationSender(INotificationLogRepository logs, INotificationComposer composer, INotificationDispatchGateway gateway, IConfiguration configuration, ILogger<NotificationSender> logger)
    {
        _logs = logs;
        _composer = composer;
        _gateway = gateway;
        _logger = logger;
        _lockTimeout = NotificationLogRules.LockTimeout(configuration.GetValue("Messaging:HttpTimeoutSeconds", 10), configuration.GetValue("Messaging:MaxFallbackAttempts", 3));
    }

    /// <inheritdoc />
    public async Task<NotificationSendOutcome> SendAsync(NotificationSendRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Channel == ENotificationChannel.Internal)
            return await SendInternalAsync(request, ct);

        await using var held = await LockAsync(request, ct);
        if (await AlreadyHandledAsync(request, ct))
            return NotificationSendOutcome.Duplicate;

        var composed = await _composer.ComposeAsync(request, ct);
        var now = AppClock.Now;
        if (composed.Kind == NotificationComposeKind.Skip)
            return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Skipped, composed.ReasonCode, null, null, null, null, null, null, true, now), ct);
        if (composed.Kind == NotificationComposeKind.Fail)
            return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Failed, composed.ReasonCode, composed.Address, NotificationLogRules.MsgDataUnreadable, null, null, null, null, true, now), ct);

        var outcome = await _gateway.DispatchAsync(request, composed, ct);   // NGOÀI giao dịch (R-14-04-27, CR-05)
        now = AppClock.Now;
        return await WriteAsync(NotificationLogRowFactory.Build(request, outcome.Status, outcome.ReasonCode, composed.Address, outcome.ErrorMessage, outcome.ProviderCode, outcome.ProviderMessageId, null, null, true, now), ct);
    }

    /// <inheritdoc />
    public async Task<NotificationSendOutcome> SkipAsync(NotificationSendRequest request, string reasonCode, bool withRule, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);
        if (request.Channel == ENotificationChannel.Internal || !withRule)
        {
            if (await AlreadyHandledAsync(request, ct))
                return NotificationSendOutcome.Duplicate;
            return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Skipped, reasonCode, null, null, null, null, null, null, withRule, AppClock.Now), ct);
        }

        await using var held = await LockAsync(request, ct);
        if (await AlreadyHandledAsync(request, ct))
            return NotificationSendOutcome.Duplicate;
        return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Skipped, reasonCode, null, null, null, null, null, null, true, AppClock.Now), ct);
    }

    /// <summary>[Rule] R-14-04-8, R-14-06-4, 15: Internal không khoá phiên, không đồng ý / địa chỉ / lõi; thiếu dữ liệu ⇒ Failed mang khoá <c>#F&lt;SourceEventId&gt;</c> (không chiếm khoá của cảnh báo thật).</summary>
    private async Task<NotificationSendOutcome> SendInternalAsync(NotificationSendRequest request, CancellationToken ct)
    {
        if (await AlreadyHandledAsync(request, ct))
            return NotificationSendOutcome.Duplicate;
        var composed = await _composer.ComposeAsync(request, ct);
        var now = AppClock.Now;
        if (composed.Kind == NotificationComposeKind.Skip)
            return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Skipped, composed.ReasonCode, null, null, null, null, null, null, true, now), ct);
        if (composed.Kind == NotificationComposeKind.Fail)
        {
            var failed = new NotificationSendRequest
            {
                HotelId = request.HotelId, TriggerCode = request.TriggerCode, Channel = request.Channel, TemplateId = request.TemplateId, ReservationId = request.ReservationId,
                SourceEventId = request.SourceEventId, DedupKey = NotificationLogRules.Cut(request.DedupKey + "#F" + (request.SourceEventId ?? Guid.NewGuid().ToString("N")), NotificationLogRules.DedupKeyMax)!,
            };
            return await WriteAsync(NotificationLogRowFactory.Build(failed, ENotificationLogStatus.Failed, NotificationReasonCodes.DataUnreadable, null, NotificationLogRules.MsgDataUnreadable, null, null, null, null, true, now), ct);
        }

        return await WriteAsync(NotificationLogRowFactory.Build(request, ENotificationLogStatus.Sent, null, null, null, null, null, composed.Subject, composed.Body, true, now), ct);
    }

    /// <summary>Hàm làm gì: chiếm khoá phiên theo (HotelId, khoá nguồn) — R-14-04-13; hết thời gian chờ ⇒ TimeoutException (LOCK_TIMEOUT). Tác dụng phụ: mở kết nối tới khi nhả.</summary>
    private async Task<IAsyncDisposable> LockAsync(NotificationSendRequest request, CancellationToken ct)
    {
        var sourceKey = request.PreviousLogId is { } previous ? "L" + previous.ToString(System.Globalization.CultureInfo.InvariantCulture) : NotificationLogRules.BaseKey(request.DedupKey);
        var held = await _logs.TryAcquireSendLockAsync(NotificationLogRules.LockResource(request.HotelId, sourceKey), _lockTimeout, ct);
        return held ?? throw new TimeoutException("LOCK_TIMEOUT: khoá xử lý thông báo đang bị giữ quá hạn chờ (R-14-04-13).");
    }

    /// <summary>[Rule] R-14-04-12 + R-14-04-30 «chưa có dòng nối tiếp».</summary>
    private async Task<bool> AlreadyHandledAsync(NotificationSendRequest request, CancellationToken ct)
    {
        var key = request.DedupKey;
        if (await _logs.AnyAsync(x => x.DedupKey == key, ct))
            return true;
        if (request.PreviousLogId is not { } previous)
            return false;
        return await _logs.AnyAsync(x => x.PreviousLogId == previous, ct);
    }

    /// <summary>Hàm làm gì: ghi MỘT dòng nhật ký; mọi lỗi lưu ⇒ gỡ dòng Added khỏi bộ theo dõi; trùng khoá ⇒ coi như đã có (R-14-04-12), lỗi khác ⇒ ném. Tác dụng phụ: INSERT.</summary>
    private async Task<NotificationSendOutcome> WriteAsync(NotificationLog row, CancellationToken ct)
    {
        await _logs.AddAsync(row, ct);
        try
        {
            await _logs.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            _logs.Delete(row);   // MỌI lỗi lưu: bỏ dòng Added khỏi bộ theo dõi (lần lưu sau của cùng scope không ghi lại dòng hỏng)
            if (!ex.IsUniqueViolation())
                throw;
            _logger.LogInformation("Nhật ký gửi: khoá chống trùng đã có (xử lý đồng thời) — không ghi thêm");
            return NotificationSendOutcome.Duplicate;
        }

        return new NotificationSendOutcome(true, row.Id, (ENotificationLogStatus)row.Status, row.ReasonCode);
    }
}
