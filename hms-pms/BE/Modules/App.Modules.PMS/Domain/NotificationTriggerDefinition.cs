namespace App.Modules.PMS.Domain;

/// <summary>
/// Định nghĩa cố định của MỘT loại thông báo: nhóm, kênh cho phép và tên các biến được dùng trong mẫu (R-14-01-5, R-14-01-6, R-14-01-9).
/// </summary>
/// <param name="Trigger">Loại thông báo.</param>
/// <param name="Group">Nhóm.</param>
/// <param name="Channels">Kênh cho phép.</param>
/// <param name="Variables">Tên biến được dùng (không kèm ngoặc), theo thứ tự hiển thị.</param>
public sealed record NotificationTriggerDefinition(
    ENotificationTriggerCode Trigger,
    ENotificationTriggerGroup Group,
    IReadOnlyList<ENotificationChannel> Channels,
    IReadOnlyList<string> Variables);
