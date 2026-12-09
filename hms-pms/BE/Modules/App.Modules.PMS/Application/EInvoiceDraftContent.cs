using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Nội dung nháp đã dựng từ bill (dịch vụ dùng chung cho dựng thử / lập / sửa / thay thế / điều chỉnh): bill + giao dịch nguồn + dòng + vướng.</summary>
public sealed class EInvoiceDraftContent
{
    /// <summary>Dữ kiện bill.</summary>
    public List<EInvoiceBillFacts> Bills { get; init; } = [];

    /// <summary>Giao dịch nguồn.</summary>
    public List<EInvoiceSourceRow> Rows { get; init; } = [];

    /// <summary>Dòng.</summary>
    public List<EInvoiceBuiltLine> Lines { get; set; } = [];

    /// <summary>Vướng / cảnh báo.</summary>
    public List<EInvoiceIssueDTO> Issues { get; init; } = [];

    /// <summary>Số đơn khác nhau.</summary>
    public int OrderCount => Bills.Select(x => x.Key.ReservationId).Distinct().Count();

    /// <summary>Tổng trước thuế.</summary>
    public decimal TotalBeforeTax => Lines.Sum(x => x.AmountBeforeTax);

    /// <summary>Tổng thuế.</summary>
    public decimal TotalTax => Lines.Sum(x => x.TaxAmount);

    /// <summary>Tổng tiền.</summary>
    public decimal Total => TotalBeforeTax + TotalTax;

    /// <summary>Có vướng Chặn.</summary>
    public bool HasBlock => Issues.Any(x => x.Level == EInvoiceIssueLevel.Block);
}
