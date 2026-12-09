namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại mốc ở M5 (F-14-05 R-14-05-20): cột lưu + ActiveRuleCount tính ra.</summary>
public class NotificationScheduleRowDTO
{
    /// <summary>Loại mốc.</summary>
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Tên loại mốc.</summary>
    public string? TriggerName { get; set; }

    /// <summary>Số quy tắc hoạt động.</summary>
    public int ActiveRuleCount { get; set; }

    /// <summary>Lần quét gần nhất.</summary>
    public DateTime? LastScanAt { get; set; }

    /// <summary>Số ứng viên.</summary>
    public int? LastCandidateCount { get; set; }

    /// <summary>Số EV-17.</summary>
    public int? LastEmittedCount { get; set; }

    /// <summary>Lỗi gần nhất.</summary>
    public string? LastError { get; set; }

    /// <summary>Chưa đóng ngày từ.</summary>
    public DateTime? DaySkipSince { get; set; }
}
