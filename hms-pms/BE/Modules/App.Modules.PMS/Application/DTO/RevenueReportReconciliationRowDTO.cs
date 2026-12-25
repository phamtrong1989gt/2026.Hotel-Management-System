namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng bảng đối chiếu (F-15-11, R-15-11-13…15): nhóm thuế suất hoặc hàng Tổng. Phía hoá đơn và Chênh lệch trống khi khách sạn chưa có hoá đơn đã phát hành (R-15-11-18).</summary>
public class RevenueReportReconciliationRowDTO
{
    /// <summary>«0%», «5%», «8%», «10%», «Khác» hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Sổ cái — trước thuế (tiền hàng + phí phục vụ).</summary>
    public decimal LedgerBeforeTax { get; set; }

    /// <summary>Sổ cái — thuế.</summary>
    public decimal LedgerTax { get; set; }

    /// <summary>Sổ cái — tổng cộng.</summary>
    public decimal LedgerTotal { get; set; }

    /// <summary>Hoá đơn — trước thuế.</summary>
    public decimal? InvoiceBeforeTax { get; set; }

    /// <summary>Hoá đơn — thuế.</summary>
    public decimal? InvoiceTax { get; set; }

    /// <summary>Hoá đơn — tổng cộng.</summary>
    public decimal? InvoiceTotal { get; set; }

    /// <summary>Chênh lệch trước thuế (sổ cái − hoá đơn).</summary>
    public decimal? DiffBeforeTax { get; set; }

    /// <summary>Chênh lệch thuế.</summary>
    public decimal? DiffTax { get; set; }

    /// <summary>Chênh lệch tổng cộng.</summary>
    public decimal? DiffTotal { get; set; }

    /// <summary>Tổng cộng − (trước thuế + thuế) của sổ cái; khác 0 ⇒ nhãn «Lệch [n] đồng» (R-15-11-16 b).</summary>
    public decimal Mismatch { get; set; }
}
