namespace App.Modules.PMS.Application.DTO;

/// <summary>Bản In (LF-M15-02; R-15-01-38): đầu báo cáo + toàn bộ dòng của ĐÚNG một báo cáo (các thuộc tính còn lại null).</summary>
public class RevenueReportPrintDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public RevenueReportHeaderDTO Header { get; set; } = new();

    /// <summary>F-15-01.</summary>
    public RevenueReportPageDTO<RevenueReportOccupancyRowDTO>? Occupancy { get; set; }

    /// <summary>F-15-02.</summary>
    public RevenueReportPageDTO<RevenueReportAdrRowDTO>? Adr { get; set; }

    /// <summary>F-15-03.</summary>
    public RevenueReportPageDTO<RevenueReportRevparRowDTO>? Revpar { get; set; }

    /// <summary>F-15-04.</summary>
    public RevenueReportPageDTO<RevenueReportServiceRowDTO>? ServiceRevenue { get; set; }

    /// <summary>F-15-08 (không gồm bảng giao dịch — R-15-08-31).</summary>
    public RevenueReportNightAuditDTO? NightAudit { get; set; }

    /// <summary>F-15-13.</summary>
    public RevenueReportPageDTO<RevenueReportSourceRowDTO>? RevenueBySource { get; set; }
}
