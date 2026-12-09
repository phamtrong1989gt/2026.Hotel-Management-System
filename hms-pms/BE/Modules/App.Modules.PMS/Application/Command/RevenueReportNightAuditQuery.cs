namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc báo cáo Night Audit (F-15-08, M7): một ngày có dòng Close (R-15-08-6).</summary>
public class RevenueReportNightAuditQuery
{
    /// <summary>Ngày kinh doanh đã đóng (trống ⇒ ngày Close mới nhất).</summary>
    public DateTime? Date { get; set; }
}
