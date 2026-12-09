namespace App.Modules.PMS.Application.DTO;

/// <summary>Một trang dòng vướng đọc từ bản tạm của lượt rà soát (R-11-06-25).</summary>
public class NightAuditScanIssuePageDTO : INightAuditScanResultCode
{
    /// <inheritdoc />
    public string? ResultCode { get; set; }

    /// <summary>Mã lượt.</summary>
    public string ScanRunId { get; set; } = string.Empty;

    /// <summary>Các dòng của trang.</summary>
    public List<NightAuditScanIssueDTO> Items { get; set; } = [];

    /// <summary>Tổng số dòng (sau lọc).</summary>
    public int Total { get; set; }
}
