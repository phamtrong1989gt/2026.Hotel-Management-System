namespace App.Modules.PMS.Application.Command;

/// <summary>Trang của danh sách phụ của báo cáo doanh thu (ngày đã đóng, đối tác, chi tiết) — cỡ trang 20 / 50 / 100 (DC-14, R-15-01-11).</summary>
public class RevenueReportPagedQuery
{
    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang: 20, 50 hoặc 100 (ngoài ⇒ PARAM_INVALID).</summary>
    public int PageSize { get; set; } = 50;
}
