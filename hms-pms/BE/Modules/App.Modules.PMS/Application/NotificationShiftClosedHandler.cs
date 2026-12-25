using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-14 <see cref="ShiftClosedEvent"/> (F-14-06 R-14-06-9): chênh lệch 0 ⇒ KHÔNG ghi gì; khác 0 ⇒ cảnh báo nêu mã ca, người đóng (<c>ClosedByUserId</c> ⇒ TÊN HIỂN THỊ, dev 2026-12-23; không tra được ⇒ «không rõ»), chênh lệch giữ dấu,
/// ngày hệ thống lúc xử lý. Sự kiện chưa có EventId (A-55) ⇒ phạm vi <c>VS&lt;ShiftId&gt;</c> [AI-PROPOSED].
/// </summary>
public sealed class NotificationShiftClosedHandler : IEventHandler<ShiftClosedEvent>
{
    private readonly NotificationEventScope _scope;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ chạy scope riêng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scope">Bộ chạy scope riêng.</param>
    public NotificationShiftClosedHandler(NotificationEventScope scope) => _scope = scope;

    /// <inheritdoc />
    public Task HandleAsync(ShiftClosedEvent @event, CancellationToken ct = default)
    {
        if (@event is null || @event.Difference == 0)
            return Task.CompletedTask;   // R-14-06-9
        return _scope.RunAsync("EV-14", @event.HotelId, async (sp, token) =>
        {
            var e = @event;
            var day = (await sp.GetRequiredService<ITimeSystemView>().GetAsync(token))?.Date;
            var values = new Dictionary<string, string?>
            {
                [NotificationVariables.ShiftId] = e.ShiftId.ToString(CultureInfo.InvariantCulture),
                [NotificationVariables.ShiftUserId] = await NotificationUserNameReader.ReadAsync(sp, e.ClosedByUserId, token),   // dev 2026-12-23: TÊN HIỂN THỊ (khoá biến giữ nguyên); không tra được ⇒ «không rõ»
                [NotificationVariables.ShiftDifference] = e.Difference.ToString("+#,##0;-#,##0;0", CultureInfo.GetCultureInfo("vi-VN")),
                [NotificationVariables.BusinessDate] = day?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            };
            await sp.GetRequiredService<INotificationAlertWriter>().WriteAsync(
                new NotificationAlertRequest(e.HotelId, NotificationTriggerCodes.ShiftDifferenceAlert, $"VS{e.ShiftId}", $"EV-14:S{e.ShiftId}", values), token);
        }, ct);
    }
}
