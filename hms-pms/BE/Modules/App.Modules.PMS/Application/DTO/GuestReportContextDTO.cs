namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh màn Báo cáo khách: D, mặc định ngày, trần, ô lọc (R-15-14-3, 5, 6; R-15-15-29; R-15-17-8; R-15-18-8).</summary>
public class GuestReportContextDTO
{
    /// <summary>Khách sạn đang làm việc.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Khách sạn còn Sử dụng.</summary>
    public bool HotelActive { get; set; }

    /// <summary>Ngày hệ thống D (null ⇒ «Khách sạn chưa có ngày hệ thống»).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Mặc định Từ ngày = ngày đầu tháng chứa D.</summary>
    public DateTime? MonthStart { get; set; }

    /// <summary>Khách sạn đã gán dịch vụ CANCEL_FEE.</summary>
    public bool CancelFeeConfigured { get; set; }

    /// <summary>Cỡ trang cho phép.</summary>
    public List<int> PageSizes { get; set; } = [];

    /// <summary>Cỡ trang mặc định.</summary>
    public int DefaultPageSize { get; set; }

    /// <summary>Khoảng tối đa (ngày).</summary>
    public int MaxDays { get; set; }

    /// <summary>Trần Xuất.</summary>
    public int ExportLimit { get; set; }

    /// <summary>Trần In.</summary>
    public int PrintLimit { get; set; }

    /// <summary>Loại phòng (kể cả Ngừng sử dụng).</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOptionDTO> RoomTypes { get; set; } = [];

    /// <summary>Loại dịch vụ Nature Revenue.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOptionDTO> ServiceTypes { get; set; } = [];

    /// <summary>Dịch vụ Nature Revenue (ParentId = loại dịch vụ).</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOptionDTO> RevenueServices { get; set; } = [];

    /// <summary>Hình thức thanh toán = dịch vụ Nature Payment.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOptionDTO> PaymentServices { get; set; } = [];
}
