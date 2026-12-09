namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang Vướng đọc từ bản lưu tạm (GET CloseIssues / ReopenIssues; R-11-02-7). <see cref="Restarted"/> = bản lưu tạm hết hạn và máy chủ đã chạy lượt xem trước MỚI (<see cref="PreviewRunId"/> mới).</summary>
public class NightAuditIssuePageDTO
{
    /// <summary>Mã lượt xem trước.</summary>
    public string PreviewRunId { get; set; } = string.Empty;

    /// <summary>Đã chạy lại xem trước vì bản lưu tạm hết hạn.</summary>
    public bool Restarted { get; set; }

    /// <summary>Các dòng của trang.</summary>
    public List<NightAuditIssueDTO> Items { get; set; } = [];

    /// <summary>Tổng số dòng chi tiết khớp bộ lọc.</summary>
    public int Total { get; set; }
}
