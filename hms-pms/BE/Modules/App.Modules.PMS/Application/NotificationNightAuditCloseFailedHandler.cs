using System.Globalization;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-14 nhận EV-23 <see cref="NightAuditCloseFailedEvent"/> (F-14-06 R-14-06-8): mã nguyên nhân ngoài GHI_LOI / HET_HAN_CHO_KHOA / LOI_KHAC hoặc trống ⇒ LOI_KHAC; khoá (khách sạn, ngày lỗi, mã).
/// EV-23 được phát SAU khi giao dịch Đóng ngày đã rollback, trong CÙNG scope (DbContext còn thay đổi hỏng) ⇒ BẮT BUỘC ghi ở scope riêng (<see cref="NotificationEventScope"/>) — không bao giờ lưu lại thay đổi của Đóng ngày.
/// </summary>
public sealed class NotificationNightAuditCloseFailedHandler : IEventHandler<NightAuditCloseFailedEvent>
{
    private readonly NotificationEventScope _scope;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: bộ chạy scope riêng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="scope">Bộ chạy scope riêng.</param>
    public NotificationNightAuditCloseFailedHandler(NotificationEventScope scope) => _scope = scope;

    /// <inheritdoc />
    public Task HandleAsync(NightAuditCloseFailedEvent @event, CancellationToken ct = default)
        => _scope.RunAsync("EV-23", @event?.HotelId ?? 0, async (sp, token) =>
        {
            var e = @event!;
            var code = e.ReasonCode is NightAuditRules.FailureWrite or NightAuditRules.FailureLockTimeout ? e.ReasonCode : NightAuditRules.FailureOther;
            var reason = code switch
            {
                NightAuditRules.FailureWrite => "Lỗi ghi dữ liệu",
                NightAuditRules.FailureLockTimeout => "Hệ thống đang bận, chờ quá thời gian",
                _ => "Lỗi khác",
            };
            var values = new Dictionary<string, string?>
            {
                [NotificationVariables.BusinessDate] = e.BusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                [NotificationVariables.ErrorReason] = reason,
            };
            var day = NotificationLogRules.Day(e.BusinessDate);
            await sp.GetRequiredService<INotificationAlertWriter>().WriteAsync(
                new NotificationAlertRequest(e.HotelId, NotificationTriggerCodes.NightAuditFailedAlert, $"H{e.HotelId}@{day}@{code}", $"EV-23:{day}:{code}", values), token);
        }, ct);
}
