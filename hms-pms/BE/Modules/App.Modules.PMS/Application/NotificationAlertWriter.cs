using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="INotificationAlertWriter"/>: DedupKey <c>&lt;Trigger&gt;:&lt;Phạm vi&gt;:2:-</c>; dòng bỏ qua thiếu quy tắc dùng <c>&lt;Trigger&gt;:&lt;Phạm vi&gt;:-:-</c> (R-14-04-9).</summary>
public sealed class NotificationAlertWriter : INotificationAlertWriter
{
    private readonly INotificationRuleRepository _rules;
    private readonly INotificationSender _sender;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: repository quy tắc, khung gửi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rules">Repository quy tắc.</param>
    /// <param name="sender">Khung gửi.</param>
    public NotificationAlertWriter(INotificationRuleRepository rules, INotificationSender sender)
    {
        _rules = rules;
        _sender = sender;
    }

    /// <inheritdoc />
    public async Task<NotificationSendOutcome> WriteAsync(NotificationAlertRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var trigger = request.TriggerCode;
        var rule = (await _rules.SearchAsync(predicate: x => x.TriggerCode == trigger && x.IsActive && x.Channel == ENotificationChannel.Internal, orderBy: q => q.OrderBy(x => x.Id), cancellationToken: ct)).FirstOrDefault();
        if (rule is null)
        {
            var skip = new NotificationSendRequest
            {
                HotelId = request.HotelId, TriggerCode = trigger, Channel = ENotificationChannel.Internal, ReservationId = request.ReservationId, SourceEventId = request.SourceEventId,
                DedupKey = NotificationLogRules.DedupKey(trigger, request.Scope, null, "-"),
            };
            return await _sender.SkipAsync(skip, NotificationReasonCodes.NoRule, withRule: false, ct);   // R-14-06-6
        }

        return await _sender.SendAsync(new NotificationSendRequest
        {
            HotelId = request.HotelId, TriggerCode = trigger, Channel = ENotificationChannel.Internal, TemplateId = rule.TemplateId ?? 0, ReservationId = request.ReservationId,
            SourceEventId = request.SourceEventId, DedupKey = NotificationLogRules.DedupKey(trigger, request.Scope, ENotificationChannel.Internal, "-"),
            Values = request.Values, IsHighAlert = request.IsHighAlert, IsDataUnreadable = request.IsDataUnreadable,
        }, ct);
    }
}
