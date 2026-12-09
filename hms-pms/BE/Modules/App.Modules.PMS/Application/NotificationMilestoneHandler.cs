using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 xử lý EV-17 <see cref="NotificationMilestoneEvent"/> (F-14-05 LF-M14-08; R-14-05-15…17; F-14-06 R-14-06-14): quy tắc không còn hoạt động ⇒ dừng, không ghi; đối tượng đổi / quá hạn ⇒ MỘT dòng Skipped;
/// HOLD_UNTIL ⇒ MỘT dòng Internal; nhắc Check-in / Check-out ⇒ người đặt của đơn; sinh nhật ⇒ chính khách — rồi khung gửi F-14-04.
/// <para>[AI-PROPOSED] Người nhận tối thiểu theo R-14-05-17 (người đặt: hồ sơ khách người đặt nếu có, không thì email / điện thoại người đặt của đơn) — #43 (F-14-02 đợt 2) thay bằng bộ chọn người nhận đầy đủ.</para>
/// </summary>
public sealed class NotificationMilestoneHandler : IEventHandler<NotificationMilestoneEvent>
{
    private readonly NotificationEventScope _scope;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ chạy scope riêng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scope">Bộ chạy scope riêng.</param>
    public NotificationMilestoneHandler(NotificationEventScope scope) => _scope = scope;

    /// <inheritdoc />
    public Task HandleAsync(NotificationMilestoneEvent @event, CancellationToken ct = default)
    {
        if (@event is null || @event.ObjectId <= 0 || string.IsNullOrWhiteSpace(@event.EventId))
            return Task.CompletedTask;   // R-14-05-31: phong bì thiếu ⇒ không xử lý
        return _scope.RunAsync("EV-17", @event.HotelId, (sp, token) => ProcessAsync(sp, @event, token), ct);
    }

    /// <summary>Hàm làm gì: xử lý một EV-17 trong scope riêng (R-14-05-15…17). Tác dụng phụ: tối đa MỘT dòng nhật ký gửi qua khung gửi.</summary>
    private static async Task ProcessAsync(IServiceProvider sp, NotificationMilestoneEvent e, CancellationToken ct)
    {
        var rule = await sp.GetRequiredService<INotificationRuleRepository>().GetByIdAsync(e.RuleId, cancellationToken: ct);
        if (rule is null || !rule.IsActive || rule.TriggerCode != e.MilestoneType || rule.Channel is not { } channel)
            return;   // R-14-05-15

        var birthday = e.MilestoneType == NotificationTriggerCodes.BirthdayGreeting;
        int? reservationId = birthday ? null : e.ObjectId;
        int? customerId = birthday ? e.ObjectId : null;
        var scopeKey = (birthday ? "C" : "R") + e.ObjectId.ToString(CultureInfo.InvariantCulture) + "@" + NotificationLogRules.Day(e.TargetDate);
        var reader = sp.GetRequiredService<INotificationTargetReader>();
        var sender = sp.GetRequiredService<INotificationSender>();
        var businessDate = (await sp.GetRequiredService<ITimeSystemView>().GetAsync(ct))?.Date;
        var sourceEventId = "EV-17:" + e.EventId;

        var reason = await reader.CheckAsync(e.MilestoneType, reservationId, null, customerId, e.TargetDate, businessDate, AppClock.Now, ct);
        if (reason is not null)
        {
            await sender.SkipAsync(new NotificationSendRequest
            {
                HotelId = e.HotelId, TriggerCode = e.MilestoneType, Channel = channel, TemplateId = rule.TemplateId ?? 0, ReservationId = reservationId, CustomerId = customerId,
                SourceEventId = sourceEventId, DedupKey = NotificationLogRules.DedupKey(e.MilestoneType, scopeKey, channel, "-"),
            }, reason, withRule: true, ct);   // R-14-05-16
            return;
        }

        var values = await reader.ReadValuesAsync(e.MilestoneType, reservationId, null, customerId, null, ct);
        if (channel == ENotificationChannel.Internal)
        {
            await sender.SendAsync(new NotificationSendRequest
            {
                HotelId = e.HotelId, TriggerCode = e.MilestoneType, Channel = channel, TemplateId = rule.TemplateId ?? 0, ReservationId = reservationId,
                SourceEventId = sourceEventId, DedupKey = NotificationLogRules.DedupKey(e.MilestoneType, scopeKey, channel, "-"), Values = values,
            }, ct);   // R-14-06-14
            return;
        }

        var (recipientCustomer, address, recipientKey) = await RecipientAsync(sp, e, birthday, channel, ct);
        await sender.SendAsync(new NotificationSendRequest
        {
            HotelId = e.HotelId, TriggerCode = e.MilestoneType, Channel = channel, TemplateId = rule.TemplateId ?? 0, ReservationId = reservationId, CustomerId = recipientCustomer,
            Address = address, SourceEventId = sourceEventId, DedupKey = NotificationLogRules.DedupKey(e.MilestoneType, scopeKey, channel, recipientKey), Values = values,
        }, ct);
    }

    /// <summary>[Rule] R-14-05-17 [AI-PROPOSED tối thiểu]: sinh nhật ⇒ chính khách (C&lt;Id&gt;); nhắc ⇒ người đặt (hồ sơ khách người đặt C&lt;Id&gt;, không thì liên hệ của đơn ORD).</summary>
    private static async Task<(int? CustomerId, string? Address, string Key)> RecipientAsync(IServiceProvider sp, NotificationMilestoneEvent e, bool birthday, ENotificationChannel channel, CancellationToken ct)
    {
        var customers = sp.GetRequiredService<ICustomerRepository>();
        int? customerId = birthday ? e.ObjectId : null;
        string? address = null;
        if (!birthday)
        {
            var rid = e.ObjectId;
            var orderer = (await sp.GetRequiredService<IReservationRepository>().SearchAsync(
                predicate: x => x.Id == rid, select: x => new Reservation { Id = x.Id, OrdererCustomerId = x.OrdererCustomerId, OrdererEmail = x.OrdererEmail, OrdererPhone = x.OrdererPhone }, cancellationToken: ct)).FirstOrDefault();
            customerId = orderer?.OrdererCustomerId;
            address = channel == ENotificationChannel.Email ? orderer?.OrdererEmail : orderer?.OrdererPhone;
        }

        if (customerId is { } cid)
        {
            var contact = (await customers.SearchAsync(predicate: x => x.Id == cid, select: x => new Customer { Id = x.Id, Email = x.Email, Phone = x.Phone }, cancellationToken: ct)).FirstOrDefault();
            var own = channel == ENotificationChannel.Email ? contact?.Email : contact?.Phone;
            if (!string.IsNullOrWhiteSpace(own))
                address = own;
            return (cid, address, "C" + cid.ToString(CultureInfo.InvariantCulture));
        }

        return (null, address, "ORD");
    }
}
