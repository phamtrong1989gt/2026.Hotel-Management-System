using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Số của ngày liền trước Ngày xem (R-15-10-25) — chỉ để so sánh; cùng công thức và luật «-» của ngày xem.</summary>
public class OperationsReportDashboardPreviousDTO
{
    /// <summary>Ngày X − 1 (được thuộc tháng trước).</summary>
    public DateTime Date { get; set; }

    /// <summary>Nhãn số liệu của X − 1 (mũi tên so sánh chỉ khi cả hai ngày «Đã chốt»).</summary>
    public EOperationsDataState DataState { get; set; }

    /// <summary>Công suất; null khi 0 phòng khả dụng.</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>ADR; null khi thiếu quyền Doanh thu hoặc không tính được.</summary>
    public decimal? Adr { get; set; }

    /// <summary>RevPAR; null khi thiếu quyền Doanh thu hoặc không tính được.</summary>
    public decimal? Revpar { get; set; }

    /// <summary>Tổng doanh thu; null khi thiếu quyền Doanh thu (R-15-10-29).</summary>
    public decimal? Revenue { get; set; }
}
