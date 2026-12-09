namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Chạy ngay (M6, F-14-05 R-14-05-24).</summary>
public class NotificationRunNowResultDTO
{
    /// <summary>Số ứng viên.</summary>
    public int CandidateCount { get; set; }

    /// <summary>Số EV-17 đã phát.</summary>
    public int EmittedCount { get; set; }

    /// <summary>Lỗi / cảnh báo theo loại mốc.</summary>
    public List<string> Errors { get; set; } = [];
}
