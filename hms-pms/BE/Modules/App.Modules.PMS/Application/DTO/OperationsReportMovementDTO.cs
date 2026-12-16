namespace App.Modules.PMS.Application.DTO;

/// <summary>Khách đến và đi của Ngày xem (R-15-10-34) — cùng khối tổng hợp với báo cáo Khách đến và đi.</summary>
public class OperationsReportMovementDTO
{
    /// <summary>Phòng-đơn nhận trong ngày.</summary>
    public OperationsReportArrivalSummaryDTO DueIn { get; set; } = new();

    /// <summary>Phòng-đơn trả trong ngày.</summary>
    public OperationsReportArrivalSummaryDTO DueOut { get; set; } = new();
}
