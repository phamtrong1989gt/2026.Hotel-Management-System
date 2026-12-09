namespace App.Modules.PMS.Application.DTO;

/// <summary>Huy hiệu + dải «chưa đóng ngày» (F-14-06 R-14-06-24, 27).</summary>
public class NotificationAlertSummaryDTO
{
    /// <summary>Số cảnh báo mới (FE hiện tối đa «99+»).</summary>
    public int NewAlertCount { get; set; }

    /// <summary>Mốc đã xem của người dùng.</summary>
    public DateTime? LastSeenAt { get; set; }

    /// <summary>Dải thông tin «chưa đóng ngày» (null khi không hiện).</summary>
    public string? DayNotClosedBanner { get; set; }
}
