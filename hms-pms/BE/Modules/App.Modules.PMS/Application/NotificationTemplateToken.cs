namespace App.Modules.PMS.Application;

/// <summary>
/// Một đoạn biến trong chữ của mẫu thông báo.
/// </summary>
/// <param name="Kind">Loại đoạn.</param>
/// <param name="Start">Vị trí bắt đầu (chỉ số ký tự UTF-16).</param>
/// <param name="Length">Độ dài đoạn.</param>
/// <param name="Name">Chữ giữa hai ngoặc với đoạn <see cref="ENotificationTemplateTokenKind.Variable"/> (giữ nguyên khoảng trắng); rỗng với đoạn khác.</param>
public readonly record struct NotificationTemplateToken(ENotificationTemplateTokenKind Kind, int Start, int Length, string Name);
