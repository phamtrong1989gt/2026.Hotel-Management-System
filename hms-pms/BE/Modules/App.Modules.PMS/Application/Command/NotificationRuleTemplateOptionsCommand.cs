using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh lấy danh sách mẫu chọn được cho một loại + kênh (GET TemplateOptions, R-14-02-6).</summary>
public class NotificationRuleTemplateOptionsCommand
{
    /// <summary>Loại thông báo.</summary>
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh.</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mẫu đang gắn của quy tắc đang sửa — được liệt kê cả khi đã ngừng để hiện kèm «ngừng hoạt động» (R-14-02-72).</summary>
    public int? CurrentTemplateId { get; set; }
}
