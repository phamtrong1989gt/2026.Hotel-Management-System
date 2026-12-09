namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lần gọi đầu F-15-19 (M6): trang đầu + hàng Tổng + DANH SÁCH mã đơn đã sắp (R-15-19-29).</summary>
public class GuestReportOrderPageDTO : GuestReportPageDTO<GuestReportOrderRowDTO>
{
    /// <summary>Mọi mã đơn khớp bộ lọc theo thứ tự R-15-19-14 (giao diện cắt trang rồi gọi GetOrderRows).</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<int> OrderIds { get; set; } = [];
}
