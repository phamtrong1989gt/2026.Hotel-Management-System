namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn một trang Vướng của lượt xem trước (GET PreviewClose / CloseIssues / PreviewReopen / ReopenIssues; R-11-02-7, 8): lượt (<see cref="PreviewRunId"/>), lọc <see cref="Module"/> / <see cref="Level"/>, trang (50 / tối đa 100).</summary>
public class NightAuditIssueQuery
{
    /// <summary>Mã lượt xem trước (CloseIssues / ReopenIssues); bỏ qua ở PreviewClose / PreviewReopen (luôn lượt mới).</summary>
    public string? PreviewRunId { get; set; }

    /// <summary>Lọc module (<c>MOD-08</c> …); trống = tất cả.</summary>
    public string? Module { get; set; }

    /// <summary>Lọc mức (<c>BLOCK</c> · <c>HIGH</c> · <c>REASON</c> · <c>WARN</c>); trống = tất cả.</summary>
    public string? Level { get; set; }

    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Số dòng mỗi trang (mặc định 50, tối đa 100).</summary>
    public int PageSize { get; set; } = 50;
}
