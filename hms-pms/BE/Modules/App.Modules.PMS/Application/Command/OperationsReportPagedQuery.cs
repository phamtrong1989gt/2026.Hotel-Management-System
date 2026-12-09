namespace App.Modules.PMS.Application.Command;

/// <summary>Trang của danh sách phụ / bảng của báo cáo vận hành — cỡ trang 20 / 50 / 100 (DC-14, R-15-05-39).</summary>
public class OperationsReportPagedQuery
{
    /// <summary>Trang (từ 1).</summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>Cỡ trang: 20, 50 hoặc 100 (ngoài ⇒ PARAM_INVALID).</summary>
    public int PageSize { get; set; } = 50;
}
