using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần của một mẫu thông báo mà module quy tắc cần (đọc, KHÔNG gồm tiêu đề / nội dung): để hiện Mã — Tên ở lưới và kiểm khớp / còn hoạt động (R-14-02-5, -6, -72).
/// </summary>
/// <param name="Id">Id mẫu.</param>
/// <param name="Code">Mã mẫu.</param>
/// <param name="Name">Tên mẫu.</param>
/// <param name="TriggerCode">Loại thông báo của mẫu.</param>
/// <param name="Channel">Kênh của mẫu.</param>
/// <param name="IsActive">Mẫu đang hoạt động.</param>
public sealed record NotificationRuleTemplateInfo(int Id, string Code, string Name, ENotificationTriggerCode TriggerCode, ENotificationChannel Channel, bool IsActive);
