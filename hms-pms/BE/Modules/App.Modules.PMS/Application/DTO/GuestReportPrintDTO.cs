namespace App.Modules.PMS.Application.DTO;

/// <summary>Bản In (LF-M15-02): đầu báo cáo + đúng MỘT báo cáo đầy đủ dòng (KHÔNG Ghi chú).</summary>
public class GuestReportPrintDTO
{
    /// <summary>Báo cáo.</summary>
    public int Report { get; set; }

    /// <summary>Đầu báo cáo.</summary>
    public GuestReportHeaderDTO Header { get; set; } = new();

    /// <summary>F-15-14.</summary>
    public GuestReportGuestPageDTO? Guests { get; set; }

    /// <summary>F-15-15.</summary>
    public GuestReportCancelPageDTO? CancelNoShow { get; set; }

    /// <summary>F-15-16.</summary>
    public GuestReportStayPageDTO? StayLength { get; set; }

    /// <summary>F-15-17.</summary>
    public GuestReportServiceUsagePageDTO? ServiceUsage { get; set; }

    /// <summary>F-15-18.</summary>
    public GuestReportPaymentPageDTO? Payments { get; set; }

    /// <summary>F-15-19.</summary>
    public GuestReportOrderPageDTO? Orders { get; set; }
}
