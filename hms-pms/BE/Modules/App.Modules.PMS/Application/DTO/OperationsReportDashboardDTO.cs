using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dashboard của quản lý khách sạn (F-15-10 — R-15-10-7…14).</summary>
public class OperationsReportDashboardDTO
{
    /// <summary>«Số liệu lúc».</summary>
    public DateTime DataAt { get; set; }

    /// <summary>Ngày hệ thống D.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Ngày xem X.</summary>
    public DateTime Date { get; set; }

    /// <summary>Nhãn số liệu của X.</summary>
    public EOperationsDataState DataState { get; set; }

    /// <summary>Câu giải thích.</summary>
    public string? StateNote { get; set; }

    /// <summary>Phòng khả dụng của X.</summary>
    public int Available { get; set; }

    /// <summary>Phòng bán của X.</summary>
    public int Sold { get; set; }

    /// <summary>Tỷ lệ lấp đầy của X.</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>Lũy kế tháng.</summary>
    public decimal? MonthOccupancyPercent { get; set; }

    /// <summary>ADR của X.</summary>
    public decimal? Adr { get; set; }

    /// <summary>ADR lũy kế tháng.</summary>
    public decimal? MonthAdr { get; set; }

    /// <summary>RevPAR của X.</summary>
    public decimal? Revpar { get; set; }

    /// <summary>RevPAR lũy kế tháng.</summary>
    public decimal? MonthRevpar { get; set; }

    /// <summary>«Chưa ghi tiền phòng của ngày» (R-15-10-11).</summary>
    public bool RoomRevenueMissing { get; set; }

    /// <summary>Lũy kế tới ngày liền trước (R-15-10-11).</summary>
    public bool MonthUntilPrevious { get; set; }

    /// <summary>Cảnh báo chưa cấu hình ROOM_DAY (R-15-10-10).</summary>
    public bool RoomDayNotConfigured { get; set; }

    /// <summary>Đêm D+1.</summary>
    public DateTime Tomorrow { get; set; }

    /// <summary>Số phòng trống đêm mai = Σ FreeRooms.</summary>
    public int TomorrowFree { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Bảng theo loại phòng.</summary>
    public List<OperationsReportTomorrowRowDTO> TomorrowRows { get; set; } = [];

    /// <summary>Khai báo quá hạn — tổng.</summary>
    public int OverdueTotal { get; set; }

    /// <summary>Quá hạn — khách Việt Nam.</summary>
    public int OverdueVietnam { get; set; }

    /// <summary>Quá hạn — khách nước ngoài.</summary>
    public int OverdueForeign { get; set; }

    /// <summary>Quá hạn — chưa có khách.</summary>
    public int OverdueNoGuest { get; set; }
}
