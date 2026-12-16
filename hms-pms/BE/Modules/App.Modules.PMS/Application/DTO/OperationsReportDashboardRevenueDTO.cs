namespace App.Modules.PMS.Application.DTO;

/// <summary>Ô «Tổng doanh thu» của Dashboard (R-15-10-24): tổng <c>Total</c> của mọi giao dịch Revenue (tiền phòng, thuê giờ, dịch vụ — cùng R-15-07-13); được âm.</summary>
public class OperationsReportDashboardRevenueDTO
{
    /// <summary>Của Ngày xem X.</summary>
    public decimal Day { get; set; }

    /// <summary>Lũy kế từ ngày đầu của tháng chứa X tới X (gồm X).</summary>
    public decimal MonthToDate { get; set; }
}
