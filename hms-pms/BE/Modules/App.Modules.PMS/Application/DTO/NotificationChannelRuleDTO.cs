using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kênh cho phép của một loại thông báo kèm giới hạn nội dung và việc có tiêu đề hay không (R-14-01-6, R-14-01-7, R-14-01-8).</summary>
public class NotificationChannelRuleDTO
{
    /// <summary>Kênh.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Số ký tự Unicode tối đa của nội dung.</summary>
    public int MaxBodyLength { get; set; }

    /// <summary>Kênh dùng tiêu đề.</summary>
    public bool HasSubject { get; set; }
}
