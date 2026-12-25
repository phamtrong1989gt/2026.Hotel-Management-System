namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc của «Đối chiếu doanh thu và hoá đơn» (F-15-11; R-15-11-6, 7, 26). Khách sạn suy từ vai trò (A-83), không do client gửi.</summary>
public class RevenueReportReconciliationQuery : RevenueReportPagedQuery
{
    /// <summary>Từ ngày.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateTime? ToDate { get; set; }
}
