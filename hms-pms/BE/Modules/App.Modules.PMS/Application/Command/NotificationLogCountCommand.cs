using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đếm chip trạng thái M1 — cùng bộ lọc với <see cref="NotificationLogSearchPagedCommand"/> trừ Status (UI-14-04-3).</summary>
public class NotificationLogCountCommand
{
    /// <summary>Từ ngày (yyyy-MM-dd).</summary>
    public string? FromDate { get; set; }

    /// <summary>Đến ngày (yyyy-MM-dd).</summary>
    public string? ToDate { get; set; }

    /// <summary>Loại thông báo.</summary>
    public string? TriggerCode { get; set; }

    /// <summary>Kênh.</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mã lý do.</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Ô tìm.</summary>
    public string? SearchText { get; set; }
}
