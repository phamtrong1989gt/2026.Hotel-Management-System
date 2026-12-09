namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp chi tiết một đơn (M7): trang giao dịch (phân trang ở CSDL) + tổng theo nhóm.</summary>
public class GuestReportOrderDetailDTO
{
    /// <summary>Mã đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Giao dịch của trang.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOrderDetailRowDTO> Rows { get; set; } = [];

    /// <summary>Tổng số giao dịch của đơn.</summary>
    public int TotalRows { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }

    /// <summary>Mốc đọc đã dùng.</summary>
    public int ReadMark { get; set; }

    /// <summary>Tổng theo nhóm.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportOrderGroupDTO> Groups { get; set; } = [];
}
