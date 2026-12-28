namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Xuất / xem bản in «Đối chiếu doanh thu và hoá đơn» (R-15-11-30, 33, 35): đúng bộ lọc của lần Xem, mọi dòng.</summary>
public class RevenueReportReconciliationExportCommand
{
    /// <summary>Từ ngày.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày.</summary>
    public DateTime? ToDate { get; set; }
}
