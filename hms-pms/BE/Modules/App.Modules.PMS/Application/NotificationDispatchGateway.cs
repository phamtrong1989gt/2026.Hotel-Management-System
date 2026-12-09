using System.Globalization;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Options;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="INotificationDispatchGateway"/> — DEV CHỐT 2 (A-147): Purpose <see cref="NotificationLogRules.Purpose"/>; TemplateCode = mã mẫu PMS; Mode từ <see cref="NotificationDispatchOptions"/> (mặc định Fake);
/// kênh PMS 0 / 1 → <see cref="MessageChannel"/> 1 / 2; Email HtmlBody HTML-encode, SMS HtmlBody + Subject rỗng; IdempotencyKey theo DedupKey ĐẦY ĐỦ của dòng sẽ ghi; CorrelationId = SourceEventId hoặc băm DedupKey; SubjectReference <c>H&lt;HotelId&gt;</c>.
/// </summary>
public sealed class NotificationDispatchGateway : INotificationDispatchGateway
{
    private readonly IMessageDispatcher _dispatcher;
    private readonly NotificationDispatchOptions _options;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ gửi của lõi, cấu hình. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="dispatcher">Bộ gửi của lõi.</param>
    /// <param name="options">Cấu hình Pms:Notification.</param>
    public NotificationDispatchGateway(IMessageDispatcher dispatcher, IOptions<NotificationDispatchOptions> options)
    {
        _dispatcher = dispatcher;
        _options = options?.Value ?? new NotificationDispatchOptions();
    }

    /// <inheritdoc />
    public async Task<NotificationDispatchOutcome> DispatchAsync(NotificationSendRequest request, NotificationComposeResult composed, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(composed);
        var email = request.Channel == ENotificationChannel.Email;
        var body = composed.Body ?? string.Empty;
        var correlation = string.IsNullOrWhiteSpace(request.SourceEventId) ? NotificationLogRules.Hash(request.DedupKey) : request.SourceEventId!;
        var message = new MessageDispatchRequest(
            Purpose: NotificationLogRules.Purpose,
            Channel: email ? MessageChannel.Email : MessageChannel.Sms,
            Recipient: composed.Address ?? string.Empty,
            Subject: email ? composed.Subject ?? string.Empty : string.Empty,
            TextBody: body,
            HtmlBody: email ? NotificationContentBuilder.Html(body) : string.Empty,
            SubjectReference: "H" + request.HotelId.ToString(CultureInfo.InvariantCulture),
            TemplateCode: NotificationLogRules.Cut(composed.TemplateCode, 100) ?? string.Empty,
            CorrelationId: NotificationLogRules.Cut(correlation, 100)!,
            IdempotencyKey: NotificationLogRules.IdempotencyKey(request.IdempotencyExtra is null ? request.DedupKey : request.DedupKey + "|" + request.IdempotencyExtra),
            ExpiresAtUtc: null,
            Mode: _options.DispatchMode);
        var result = await _dispatcher.DispatchAsync(message, ct);
        return NotificationDispatchMapper.Map(result);
    }
}
