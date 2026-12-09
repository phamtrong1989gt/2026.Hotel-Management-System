namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả tổng của một lượt rà soát, đọc từ bản tạm (R-11-06-17, 18, 24, 27): ngày, dòng kết quả (nhóm module rồi ngày), tổng theo mã kiểm / người, trang đầu vướng.</summary>
public class NightAuditScanResultDTO : INightAuditScanResultCode
{
    /// <inheritdoc />
    public string? ResultCode { get; set; }

    /// <summary>Mã lượt.</summary>
    public string ScanRunId { get; set; } = string.Empty;

    /// <summary>DONE · INTERRUPTED (R-11-06-27).</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Từ ngày.</summary>
    public DateTime FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateTime ToDate { get; set; }

    /// <summary>Bộ lọc module của lượt.</summary>
    public string? Module { get; set; }

    /// <summary>Bộ lọc mã kiểm của lượt.</summary>
    public string? CheckCode { get; set; }

    /// <summary>Lúc bấm chạy (UTC+7).</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>Lúc xong (UTC+7).</summary>
    public DateTime FinishedAt { get; set; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Số ngày của khoảng.</summary>
    public int DayCount { get; set; }

    /// <summary>Số ngày đã rà soát xong.</summary>
    public int DoneDayCount { get; set; }

    /// <summary>Tổng số vướng thật.</summary>
    public int TotalIssueCount { get; set; }

    /// <summary>Câu tóm tắt.</summary>
    public string? Message { get; set; }

    /// <summary>Các ngày.</summary>
    public List<NightAuditScanDayDTO> Days { get; set; } = [];

    /// <summary>Dòng kết quả (sắp module, ngày, mã kiểm).</summary>
    public List<NightAuditScanRowDTO> Rows { get; set; } = [];

    /// <summary>Tổng theo mã kiểm.</summary>
    public List<NightAuditScanCountDTO> ByCheck { get; set; } = [];

    /// <summary>Tổng theo người thực hiện.</summary>
    public List<NightAuditScanCountDTO> ByUser { get; set; } = [];

    /// <summary>Trang đầu vướng.</summary>
    public List<NightAuditScanIssueDTO> Issues { get; set; } = [];

    /// <summary>Tổng số dòng vướng chi tiết (sau lọc).</summary>
    public int IssueTotal { get; set; }
}
