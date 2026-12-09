namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả F-15-16 (M3).</summary>
public class GuestReportStayPageDTO : GuestReportPageDTO<GuestReportStayRowDTO>
{
    /// <summary>Phòng-đơn thuê giờ không tính (R-15-16-10) — không vào bảng, không vào hàng Tổng.</summary>
    public int HourlyExcluded { get; set; }
}
