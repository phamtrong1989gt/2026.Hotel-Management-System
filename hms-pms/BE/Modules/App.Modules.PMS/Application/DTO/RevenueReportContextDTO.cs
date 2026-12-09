namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh chung của sáu báo cáo (GET GetContext): D, mặc định ngày, trần, ô lọc theo khách sạn đang chọn (R-15-01-8, 9; R-15-02-9; R-15-04-12; R-15-13-13; R-15-08-6).</summary>
public class RevenueReportContextDTO
{
    /// <summary>Khách sạn của vai trò (A-83).</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>false ⇒ FE gắn nhãn «Ngừng sử dụng» (R-15-01-5).</summary>
    public bool HotelActive { get; set; }

    /// <summary>Ngày hệ thống D (null ⇒ «Khách sạn chưa có ngày hệ thống», khoá Xem).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mặc định Từ ngày của Công suất = D − 6.</summary>
    public DateTime? OccupancyFrom { get; set; }

    /// <summary>Mặc định Từ ngày của các báo cáo khác = ngày đầu tháng chứa D.</summary>
    public DateTime? MonthStart { get; set; }

    /// <summary>Ngày Close mới nhất (mặc định M7) hoặc null (NO_CLOSED_DAY).</summary>
    public DateTime? LatestClosedDay { get; set; }

    /// <summary>Khách sạn hiện đã gán ROOM_DAY (R-15-02-28).</summary>
    public bool RoomDayConfigured { get; set; }

    /// <summary>Cỡ trang cho phép.</summary>
    public List<int> PageSizes { get; set; } = [];

    /// <summary>Cỡ trang mặc định.</summary>
    public int DefaultPageSize { get; set; }

    /// <summary>Khoảng tối đa.</summary>
    public int MaxDays { get; set; }

    /// <summary>Trần Xuất.</summary>
    public int ExportLimit { get; set; }

    /// <summary>Trần In.</summary>
    public int PrintLimit { get; set; }

    // R88-OK: danh mục ô lọc tính toán, không phải con 1-N
    /// <summary>Loại phòng (sắp Order, Code).</summary>
    public List<RevenueReportOptionDTO> RoomTypes { get; set; } = [];

    // R88-OK: danh mục ô lọc tính toán, không phải con 1-N
    /// <summary>Loại dịch vụ Nature Revenue (sắp Code).</summary>
    public List<RevenueReportOptionDTO> ServiceTypes { get; set; } = [];

    // R88-OK: danh mục ô lọc tính toán, không phải con 1-N
    /// <summary>Nhóm nguồn khách (sắp Name).</summary>
    public List<RevenueReportOptionDTO> PartnerGroups { get; set; } = [];
}
