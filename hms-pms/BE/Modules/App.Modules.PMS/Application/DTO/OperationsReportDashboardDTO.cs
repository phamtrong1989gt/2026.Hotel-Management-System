using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Dashboard của quản lý khách sạn (F-15-10 — R-15-10-7…14, 24…30). QUYỀN (R-15-10-29): <see cref="RevenueAllowed"/> false ⇒ không có số tiền nào — <see cref="Adr"/>, <see cref="Revpar"/>, lũy kế = null,
/// <see cref="Revenue"/> / <see cref="TopServices"/> / tiền của <see cref="Previous"/> và <see cref="Trend"/> = null (đường mã hoá của lõi bỏ hẳn trường null), các cờ suy từ tiền = false.
/// </summary>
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

    /// <summary>Ngày đầu của kỳ Lũy kế Công suất / ADR / RevPAR (R-15-10-48): ngày 1 của tháng, hoặc ngày khách sạn bắt đầu hoạt động khi muộn hơn; sau <see cref="Date"/> ⇒ chưa có lũy kế.</summary>
    public DateTime MonthFrom { get; set; }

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

    /// <summary>Vai trò giữ quyền Doanh thu <c>RevenueReport/Index</c> (R-15-10-29) — false khác «không tính được»: khi đó FE không vẽ ô / cột / khối tiền.</summary>
    public bool RevenueAllowed { get; set; }

    /// <summary>Số phòng bị loại khỏi mẫu số của Ngày xem (R-15-10-30); null khi ngày đã chốt lấy mẫu số theo số chốt.</summary>
    public int? ExcludedRooms { get; set; }

    /// <summary>Tổng doanh thu của Ngày xem + lũy kế tháng (R-15-10-24); null khi thiếu quyền Doanh thu.</summary>
    public OperationsReportDashboardRevenueDTO? Revenue { get; set; }

    /// <summary>Số của ngày liền trước (R-15-10-25).</summary>
    public OperationsReportDashboardPreviousDTO Previous { get; set; } = new();

    // R88-OK: dãy ngày TÍNH TOÁN, không phải con 1-N
    /// <summary>7 ngày tới Ngày xem, cũ → mới (R-15-10-26).</summary>
    public List<OperationsReportDashboardTrendDayDTO> Trend { get; set; } = [];

    // R88-OK: dãy đêm TÍNH TOÁN, không phải con 1-N
    /// <summary>14 đêm từ D+1 (R-15-10-27).</summary>
    public List<OperationsReportDashboardForwardNightDTO> Forward { get; set; } = [];

    // R88-OK: dòng báo cáo TÍNH TOÁN, không phải con 1-N
    /// <summary>Dịch vụ doanh thu cao của Ngày xem, tối đa 5 (R-15-10-28 = R-15-07-19); null khi thiếu quyền Doanh thu.</summary>
    public List<OperationsReportTopServiceDTO>? TopServices { get; set; }
}
