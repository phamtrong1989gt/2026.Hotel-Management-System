namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng kết quả kiểm của lượt rà soát (R-11-06-12, 17): kiểm «Theo ngày» một dòng mỗi ngày; kiểm «Hiện tại» và dòng UNSUPPORTED không gắn ngày.</summary>
public class NightAuditScanRowDTO
{
    /// <summary>Ngày D (trống với kiểm «Hiện tại» / UNSUPPORTED).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Mã kiểm.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Module.</summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>DAILY · CURRENT.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>PASS · BLOCK · HIGH · REASON · WARN · ERROR · TIMEOUT · UNSUPPORTED.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Tổng số vướng thật.</summary>
    public int IssueCount { get; set; }

    /// <summary>Số dòng chi tiết đã giữ (tối đa 200).</summary>
    public int DetailCount { get; set; }

    /// <summary>Thời gian chạy (ms).</summary>
    public long DurationMs { get; set; }

    /// <summary>Ghi chú (vd lý do UNSUPPORTED).</summary>
    public string? Note { get; set; }
}
