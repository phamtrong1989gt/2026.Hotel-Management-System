namespace App.Modules.PMS.Application.DTO;

/// <summary>Bản In (LF-M15-02): đầu báo cáo + MỌI dòng của đúng một báo cáo (≤ 2.000).</summary>
public class OperationsReportPrintDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public OperationsReportHeaderDTO Header { get; set; } = new();

    /// <summary>Guest Ledger.</summary>
    public OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>? GuestLedger { get; set; }

    /// <summary>Tiền cọc nhận trước.</summary>
    public OperationsReportPageDTO<OperationsReportDepositRowDTO>? Deposits { get; set; }

    /// <summary>City Ledger.</summary>
    public OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>? CityLedger { get; set; }

    /// <summary>Khách đến và đi.</summary>
    public OperationsReportArrivalPageDTO? ArrivalDeparture { get; set; }

    /// <summary>Báo cáo nhanh cuối ngày.</summary>
    public OperationsReportDailyFlashDTO? DailyFlash { get; set; }

    /// <summary>Tồn kho.</summary>
    public OperationsReportPageDTO<OperationsReportStockRowDTO>? Stock { get; set; }

    /// <summary>Kiểm soát nội bộ (hai phần, đủ dòng).</summary>
    public OperationsReportInternalControlDTO? InternalControl { get; set; }
}
