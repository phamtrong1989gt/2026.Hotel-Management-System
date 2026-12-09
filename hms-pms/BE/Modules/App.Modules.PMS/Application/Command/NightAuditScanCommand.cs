namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Chạy rà soát (POST Scan; F-11-06 M11-F06-RUN_SCAN; R-11-06-5…8, 29). Ngày KHÔNG <c>[Required]</c> để dịch vụ trả đúng câu SCAN_DATE_INVALID; bộ lọc trống = không lọc.</summary>
public class NightAuditScanCommand
{
    /// <summary>Từ ngày (ScanFromDate).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (ScanToDate).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Bộ lọc Module (<c>MOD-xx</c> của danh mục NA) hoặc trống.</summary>
    public string? Module { get; set; }

    /// <summary>Bộ lọc Mã kiểm (<c>NA-nn</c>) hoặc trống.</summary>
    public string? CheckCode { get; set; }
}
