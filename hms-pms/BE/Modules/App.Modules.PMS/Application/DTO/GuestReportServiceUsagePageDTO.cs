namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả F-15-17 (M4): trang giao dịch + hàng Tổng + dải lệch.</summary>
public class GuestReportServiceUsagePageDTO : GuestReportPageDTO<GuestReportServiceUsageRowDTO>
{
    /// <summary>Tổng số dòng lệch (toàn kết quả).</summary>
    public int MismatchCount { get; set; }

    /// <summary>Tổng tiền lệch (hàng Tổng).</summary>
    public decimal MismatchAmount { get; set; }

    /// <summary>≤ 20 dòng lệch đầu tiên.</summary>
    // R88-OK: danh sách TÍNH TOÁN của báo cáo, không phải con 1-N
    public List<GuestReportMismatchDTO> Mismatches { get; set; } = [];
}
