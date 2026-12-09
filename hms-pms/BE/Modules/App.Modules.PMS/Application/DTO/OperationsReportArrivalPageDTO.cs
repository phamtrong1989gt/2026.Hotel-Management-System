namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Khách đến và đi (F-15-06): khối tổng hợp + trang phòng-đơn hoặc trang đơn (Gom theo đơn).</summary>
public class OperationsReportArrivalPageDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public OperationsReportHeaderDTO Header { get; set; } = new();

    /// <summary>Khối tổng hợp.</summary>
    public OperationsReportArrivalSummaryDTO Summary { get; set; } = new();

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Trang phòng-đơn (chế độ thường).</summary>
    public List<OperationsReportArrivalRowDTO> Rows { get; set; } = [];

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Trang đơn (Gom theo đơn).</summary>
    public List<OperationsReportArrivalGroupRowDTO> Groups { get; set; } = [];

    /// <summary>Tổng số dòng (phòng-đơn hoặc đơn).</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Có cột Buồng phòng (Khách đến, Ngày = D).</summary>
    public bool ShowHousekeeping { get; set; }
}
