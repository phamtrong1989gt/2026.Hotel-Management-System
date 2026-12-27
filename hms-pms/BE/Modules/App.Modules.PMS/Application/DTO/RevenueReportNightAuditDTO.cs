using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Báo cáo Night Audit của một ngày đã đóng (F-15-08, M7): đầu báo cáo + khối (a)…(h); bảng giao dịch đọc riêng (GetNightAuditTransactions).</summary>
public class RevenueReportNightAuditDTO
{
    /// <summary>Đầu báo cáo (ReadMark cho bảng giao dịch).</summary>
    public RevenueReportHeaderDTO Header { get; set; } = new();

    /// <summary>Ngày kinh doanh.</summary>
    public DateTime Date { get; set; }

    /// <summary>«Đã mở lại, chưa đóng lại».</summary>
    public bool Reopened { get; set; }

    /// <summary>Người đóng ngày (UserId của dòng Close).</summary>
    public int UserId { get; set; }

    /// <summary>Tên người đóng ngày.</summary>
    public MinApplicationUserDTO? UserObject { get; set; }

    /// <summary>Thời điểm đóng.</summary>
    public DateTime ClosedAt { get; set; }

    /// <summary>Ghi chú dòng Close.</summary>
    public string? Note { get; set; }

    /// <summary>Số lần mở lại.</summary>
    public int ReopenCount { get; set; }

    /// <summary>(a) Phòng khả dụng.</summary>
    public int Available { get; set; }

    /// <summary>(a) Phòng bán.</summary>
    public int Sold { get; set; }

    /// <summary>(a) Công suất %.</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>(a) Phòng đến.</summary>
    public int Arrivals { get; set; }

    /// <summary>(a) Phòng đi.</summary>
    public int Departures { get; set; }

    /// <summary>(a) Doanh thu phòng (null ⇒ «-»).</summary>
    public decimal? RoomRevenue { get; set; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — không vào Doanh thu phòng, ADR, RevPAR; vẫn nằm trong tổng doanh thu.</summary>
    public decimal NonLodgingRevenue { get; set; }

    /// <summary>(a) ADR.</summary>
    public decimal? Adr { get; set; }

    /// <summary>(a) RevPAR.</summary>
    public decimal? Revpar { get; set; }

    /// <summary>Cảnh báo chưa cấu hình ROOM_DAY.</summary>
    public bool RoomDayNotConfigured { get; set; }

    // R88-OK: khối báo cáo tính toán
    /// <summary>(b) Doanh thu theo loại dịch vụ.</summary>
    public List<RevenueReportServiceRowDTO> ServiceTypes { get; set; } = [];

    /// <summary>(b) Hàng Tổng.</summary>
    public RevenueReportServiceRowDTO ServiceTotal { get; set; } = new();

    /// <summary>(b) Số dòng lệch dữ liệu gốc.</summary>
    public int MismatchCount { get; set; }

    // R88-OK: dải cảnh báo tính toán
    /// <summary>(b) Tối đa 20 dòng lệch.</summary>
    public List<RevenueReportMismatchDTO> Mismatches { get; set; } = [];

    // R88-OK: khối báo cáo tính toán
    /// <summary>(c) Thanh toán.</summary>
    public List<RevenueReportPaymentRowDTO> Payments { get; set; } = [];

    /// <summary>(c) Thu công nợ đối tác (VW-20).</summary>
    public decimal PartnerCollection { get; set; }

    // R88-OK: khối báo cáo tính toán
    /// <summary>(d) Thanh toán theo ca.</summary>
    public List<RevenueReportShiftRowDTO> Shifts { get; set; } = [];

    /// <summary>(e) Biến động công nợ (giữ dấu lưu).</summary>
    public decimal DebtChange { get; set; }

    /// <summary>(f) Tiền cọc nhận trước tại thời điểm xem (null ⇒ «-»: không phải ngày Close mới nhất).</summary>
    public decimal? Deposit { get; set; }

    /// <summary>(g) Số kiểm đã chạy (null ⇒ dòng Close cũ).</summary>
    public int? CheckCount { get; set; }

    /// <summary>(g) Số vướng ghi nhận lúc đóng.</summary>
    public int? WarningCount { get; set; }

    /// <summary>(g) Trong đó cảnh báo cao.</summary>
    public int HighWarningCount { get; set; }

    /// <summary>(g) Thời gian chạy kiểm (giây, một chữ số).</summary>
    public decimal? CheckSeconds { get; set; }

    // R88-OK: khối báo cáo tính toán
    /// <summary>(g) Chi tiết (mức nặng trước).</summary>
    public List<RevenueReportCheckRowDTO> Checks { get; set; } = [];

    // R88-OK: khối báo cáo tính toán
    /// <summary>(h) Niêm phong.</summary>
    public List<RevenueReportSealRowDTO> Seal { get; set; } = [];

    /// <summary>Tổng số giao dịch của ngày (≤ ReadMark).</summary>
    public int TransactionCount { get; set; }
}
