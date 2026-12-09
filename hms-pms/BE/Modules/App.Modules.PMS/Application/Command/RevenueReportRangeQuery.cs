namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc khoảng ngày chung (F-15-02 ADR, F-15-03 RevPAR; lớp cha của các báo cáo theo khoảng) — R-15-01-10, R-15-02-12.</summary>
public class RevenueReportRangeQuery : RevenueReportPagedQuery
{
    /// <summary>Từ ngày (tính cả hai đầu).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (≤ ngày hệ thống D; tối đa 366 ngày).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Cách xem: 0 Theo ngày, 1 Theo tháng / Theo loại phòng / Theo dịch vụ / Theo đối tác tuỳ báo cáo (ngoài 0, 1 ⇒ PARAM_INVALID).</summary>
    public int ViewMode { get; set; }
}
