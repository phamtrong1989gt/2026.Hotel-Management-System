using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Báo cáo nhanh cuối ngày (F-15-07 — R-15-07-7…19).</summary>
public class OperationsReportDailyFlashDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public OperationsReportHeaderDTO Header { get; set; } = new();

    /// <summary>Ngày kinh doanh X.</summary>
    public DateTime Date { get; set; }

    /// <summary>Trạng thái số liệu (R-15-07-7).</summary>
    public EOperationsDataState DataState { get; set; }

    /// <summary>Câu giải thích của trạng thái.</summary>
    public string? StateNote { get; set; }

    /// <summary>Phòng khả dụng.</summary>
    public int Available { get; set; }

    /// <summary>Phòng bán.</summary>
    public int Sold { get; set; }

    /// <summary>Công suất % (null ⇒ «-»).</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>Doanh thu phòng (null khi chưa cấu hình ROOM_DAY).</summary>
    public decimal? RoomRevenue { get; set; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — không vào Doanh thu phòng, ADR, RevPAR; vẫn nằm trong tổng doanh thu.</summary>
    public decimal NonLodgingRevenue { get; set; }

    /// <summary>ADR (null ⇒ «-»).</summary>
    public decimal? Adr { get; set; }

    /// <summary>RevPAR (null ⇒ «-»).</summary>
    public decimal? Revpar { get; set; }

    /// <summary>Cảnh báo chưa cấu hình ROOM_DAY (R-15-07-12).</summary>
    public bool RoomDayNotConfigured { get; set; }

    /// <summary>Tổng doanh thu.</summary>
    public decimal TotalRevenue { get; set; }

    /// <summary>Trong đó Tiền phòng.</summary>
    public decimal RoomPart { get; set; }

    /// <summary>Trong đó Thuê giờ.</summary>
    public decimal HourPart { get; set; }

    /// <summary>Trong đó Dịch vụ khác.</summary>
    public decimal OtherPart { get; set; }

    /// <summary>Doanh thu thuần (Σ TotalFirstTax).</summary>
    public decimal NetAmount { get; set; }

    /// <summary>Phí dịch vụ (Σ TotalService).</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Thuế (Σ TotalTax).</summary>
    public decimal Tax { get; set; }

    /// <summary>Lệch = Tổng doanh thu − (thuần + phí + thuế); ≠ 0 ⇒ dải cảnh báo (R-15-07-15).</summary>
    public decimal Mismatch { get; set; }

    /// <summary>Phòng đến.</summary>
    public int Arrivals { get; set; }

    /// <summary>Phòng đi.</summary>
    public int Departures { get; set; }

    /// <summary>Khách đến.</summary>
    public int ArrivalGuests { get; set; }

    /// <summary>Khách đi.</summary>
    public int DepartureGuests { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Top 5 dịch vụ.</summary>
    public List<OperationsReportTopServiceDTO> TopServices { get; set; } = [];

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Dải cảnh báo.</summary>
    public List<string> Warnings { get; set; } = [];
}
