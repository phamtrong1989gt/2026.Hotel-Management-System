namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc Kiểm soát nội bộ (F-15-12 — R-15-12-6, 7, 21, 30); hai phần phân trang RIÊNG.</summary>
public class OperationsReportInternalControlQuery : OperationsReportPagedQuery
{
    /// <summary>Từ ngày (bắt buộc).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (bắt buộc, ≤ D, ≤ 366 ngày).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Xem theo: 0 Theo người · 1 Theo tháng · 2 Theo người và tháng.</summary>
    public int ViewMode { get; set; }

    /// <summary>Trang của phần Điều chỉnh kiểm kê.</summary>
    public int StockPageIndex { get; set; } = 1;

    /// <summary>Cỡ trang của phần Điều chỉnh kiểm kê (20 / 50 / 100).</summary>
    public int StockPageSize { get; set; } = 50;
}
