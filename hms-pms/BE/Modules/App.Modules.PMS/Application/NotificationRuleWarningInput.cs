using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Trạng thái SAU khi ghi của một quy tắc, đủ để tính cảnh báo cần xác nhận (R-14-02-9, -18).
/// </summary>
/// <param name="Trigger">Loại thông báo.</param>
/// <param name="LeadOffset">Số nhắc sau khi ghi.</param>
/// <param name="IsActive">Quy tắc đang hoạt động sau khi ghi.</param>
/// <param name="LeadChanged">Lượt ghi đặt số nhắc mới (thêm, hoặc sửa đổi <c>LeadOffset</c>); false = giữ nguyên số nhắc đang lưu.</param>
public sealed record NotificationRuleWarningInput(ENotificationTriggerCode Trigger, int? LeadOffset, bool IsActive, bool LeadChanged = true);
