namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả một lần Xem «Đối chiếu doanh thu và hoá đơn» (F-15-11): bảng đối chiếu cố định 5 nhóm + Tổng và một trang bill chưa có hoá đơn kèm tổng của toàn bộ danh sách.</summary>
public class RevenueReportReconciliationDTO
{
    /// <summary>Đầu báo cáo.</summary>
    public RevenueReportHeaderDTO Header { get; set; } = new();

    /// <summary>Năm dòng nhóm thuế suất.</summary>
    // R88-OK: kết quả tính cố định năm nhóm, không phải con 1-N
    public List<RevenueReportReconciliationRowDTO> Rows { get; set; } = [];

    /// <summary>Hàng Tổng.</summary>
    public RevenueReportReconciliationRowDTO Total { get; set; } = new();

    /// <summary>Khách sạn đã có hoá đơn đã phát hành hoặc đã điều chỉnh (R-15-11-18); sai ⇒ phía hoá đơn hiện «-».</summary>
    public bool HasInvoices { get; set; }

    /// <summary>Bill chưa có hoá đơn của trang đang xem.</summary>
    // R88-OK: trang kết quả tính, không phải con 1-N
    public List<RevenueReportUnbilledRowDTO> Bills { get; set; } = [];

    /// <summary>Số bill của toàn bộ danh sách.</summary>
    public int BillCount { get; set; }

    /// <summary>Tổng doanh thu của toàn bộ danh sách bill.</summary>
    public decimal BillRevenueTotal { get; set; }

    /// <summary>Trang.</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang.</summary>
    public int PageSize { get; set; }
}
