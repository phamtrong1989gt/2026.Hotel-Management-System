namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối (g) Kết quả kiểm của M7 (R-15-08-18): một phần của CheckSummary.</summary>
public class RevenueReportCheckRowDTO
{
    /// <summary>Mã kiểm NA-nn (khoá sắp xếp, KHÔNG hiện ra màn / bản in — hiện <see cref="CheckName"/>).</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Tên đọc được của kiểm (<see cref="NightAuditCheckNames"/>).</summary>
    public string CheckName { get; set; } = string.Empty;

    /// <summary>R / W / H (khoá sắp xếp, KHÔNG hiện ra màn / bản in — hiện <see cref="LevelLabel"/>).</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>Chữ của mức: Cảnh báo cao · Cảnh báo cần lý do · Cảnh báo.</summary>
    public string LevelLabel { get; set; } = string.Empty;

    /// <summary>Số vướng.</summary>
    public int IssueCount { get; set; }

    /// <summary>Số vướng theo người, ghi bằng TÊN người dùng (không hiện mã người dùng).</summary>
    public string ByUser { get; set; } = string.Empty;

    /// <summary>Lý do rút gọn (chỉ mức R).</summary>
    public string? Reason { get; set; }
}
