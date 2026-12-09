namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối tổng hợp đầu bảng (R-15-06-22): không theo ô Trạng thái, đếm theo phòng-đơn.</summary>
public class OperationsReportArrivalSummaryDTO
{
    /// <summary>Dự kiến.</summary>
    public int Expected { get; set; }

    /// <summary>Đã nhận phòng (Khách đến) / Đã trả phòng (Khách đi).</summary>
    public int Done { get; set; }

    /// <summary>Chưa đến (Khách đến) / Chờ trả phòng (Khách đi).</summary>
    public int Pending { get; set; }

    /// <summary>Không đến (chỉ Khách đến).</summary>
    public int NoShow { get; set; }
}
