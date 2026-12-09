namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn đọc / xuất kết quả một lượt rà soát (GET ScanResult · ScanIssues, POST ScanExport; R-11-06-17, 25, 29, 30). Không thuộc tính danh sách nên không cần binder dấu phẩy (A-131(1)).</summary>
public class NightAuditScanQuery
{
    /// <summary>Mã lượt rà soát (bắt buộc).</summary>
    public string? ScanRunId { get; set; }

    /// <summary>Lọc module.</summary>
    public string? Module { get; set; }

    /// <summary>Lọc mã kiểm.</summary>
    public string? CheckCode { get; set; }

    /// <summary>Lọc ngày.</summary>
    public DateTime? Date { get; set; }

    /// <summary>Lọc mức (BLOCK · HIGH · REASON · WARN).</summary>
    public string? Level { get; set; }

    /// <summary>Trang (trống = 1; nhỏ hơn 1 = PAGE_INVALID).</summary>
    public int? PageIndex { get; set; }

    /// <summary>Cỡ trang (trống = 50; ngoài 1…100 = PAGE_INVALID).</summary>
    public int? PageSize { get; set; }
}
