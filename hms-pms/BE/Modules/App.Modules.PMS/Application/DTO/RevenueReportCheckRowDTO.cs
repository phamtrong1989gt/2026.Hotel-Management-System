namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối (g) Kết quả kiểm của M7 (R-15-08-18): một phần của CheckSummary.</summary>
public class RevenueReportCheckRowDTO
{
    /// <summary>Mã kiểm NA-nn.</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>R / W / H.</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>Số vướng.</summary>
    public int IssueCount { get; set; }

    /// <summary>Số vướng theo người (chuỗi đã tách).</summary>
    public string ByUser { get; set; } = string.Empty;

    /// <summary>Lý do rút gọn (chỉ mức R).</summary>
    public string? Reason { get; set; }
}
