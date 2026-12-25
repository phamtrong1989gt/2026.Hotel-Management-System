using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-10 <see cref="NightAuditClosedEvent"/> (F-14-06 R-14-06-10, 11): <c>WarningCount</c> = 0 ⇒ KHÔNG ghi gì; &gt; 0 ⇒ MỘT cảnh báo, <c>IsHighAlert</c> khi <c>HighWarningCount</c> &gt; 0.
/// Sự kiện chưa có EventId (A-55) ⇒ phạm vi khoá <c>V&lt;NightAuditLogId&gt;</c> [AI-PROPOSED] — mỗi lần Đóng ngày một dòng nhật ký Night Audit nên vẫn «mỗi lần đóng một cảnh báo». Phát sau commit; chỉ báo, không chặn.
/// </summary>
public sealed class NotificationNightAuditClosedHandler : IEventHandler<NightAuditClosedEvent>
{
    private readonly NotificationEventScope _scope;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ chạy scope riêng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scope">Bộ chạy scope riêng.</param>
    public NotificationNightAuditClosedHandler(NotificationEventScope scope) => _scope = scope;

    /// <inheritdoc />
    public Task HandleAsync(NightAuditClosedEvent @event, CancellationToken ct = default)
    {
        if (@event is null || @event.WarningCount <= 0)
            return Task.CompletedTask;   // R-14-06-10: không cảnh báo, không dòng nhật ký (kể cả thiếu quy tắc)
        return _scope.RunAsync("EV-10", @event.HotelId, async (sp, token) =>
        {
            var e = @event;
            var values = new Dictionary<string, string?>
            {
                [NotificationVariables.BusinessDate] = e.ClosedDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                [NotificationVariables.CloseUserId] = await NotificationUserNameReader.ReadAsync(sp, e.UserId, token),   // dev 2026-12-23: TÊN HIỂN THỊ (khoá biến giữ nguyên); không tra được ⇒ «không rõ»
                [NotificationVariables.WarningCount] = e.WarningCount.ToString(CultureInfo.InvariantCulture),
                [NotificationVariables.HighWarningCount] = e.HighWarningCount.ToString(CultureInfo.InvariantCulture),
            };
            await sp.GetRequiredService<INotificationAlertWriter>().WriteAsync(
                new NotificationAlertRequest(e.HotelId, NotificationTriggerCodes.NightAuditWarningAlert, $"V{e.NightAuditLogId}", $"EV-10:NA{e.NightAuditLogId}", values, IsHighAlert: e.HighWarningCount > 0), token);
        }, ct);
    }
}
