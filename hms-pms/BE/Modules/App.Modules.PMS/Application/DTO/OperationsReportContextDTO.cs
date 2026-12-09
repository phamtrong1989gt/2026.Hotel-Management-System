namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh mở màn: D, mặc định ngày, trần, ô lọc (R-15-05-8, R-15-07-6, R-15-09-6, R-15-12-6).</summary>
public class OperationsReportContextDTO
{
    /// <summary>Ngày hệ thống D (null ⇒ «Khách sạn chưa có ngày hệ thống», khoá Xem).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mặc định Ngày kinh doanh F-15-07 (ngày liền trước D nếu đã Close, không thì D).</summary>
    public DateTime? FlashDate { get; set; }

    /// <summary>Ngày đầu tháng chứa D (F-15-09).</summary>
    public DateTime? MonthStart { get; set; }

    /// <summary>Ngày đầu tháng cách tháng chứa D hai tháng (F-15-12).</summary>
    public DateTime? InternalControlFrom { get; set; }

    /// <summary>Cỡ trang cho phép.</summary>
    public List<int> PageSizes { get; set; } = [];

    /// <summary>Cỡ trang mặc định.</summary>
    public int DefaultPageSize { get; set; }

    /// <summary>Trần Xuất.</summary>
    public int ExportLimit { get; set; }

    /// <summary>Trần In.</summary>
    public int PrintLimit { get; set; }

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Ô lọc Loại phòng (kể cả Ngừng sử dụng).</summary>
    public List<OperationsReportOptionDTO> RoomTypes { get; set; } = [];

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Ô lọc Kho (kể cả Ngừng sử dụng).</summary>
    public List<OperationsReportOptionDTO> Warehouses { get; set; } = [];
}
