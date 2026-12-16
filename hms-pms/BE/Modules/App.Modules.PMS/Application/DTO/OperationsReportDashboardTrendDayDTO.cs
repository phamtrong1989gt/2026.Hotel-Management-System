using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ngày của «Công suất và doanh thu 7 ngày» (R-15-10-26).</summary>
public class OperationsReportDashboardTrendDayDTO
{
    /// <summary>Ngày.</summary>
    public DateTime Date { get; set; }

    /// <summary>Công suất; null khi không tính được (0 phòng khả dụng).</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>Tổng doanh thu của ngày; null khi thiếu quyền Doanh thu (R-15-10-29).</summary>
    public decimal? Revenue { get; set; }

    /// <summary>Nhãn BA giá trị: Đã chốt · Tạm tính · Chưa có số chốt (R-15-10-14).</summary>
    public EOperationsDataState DataState { get; set; }
}
