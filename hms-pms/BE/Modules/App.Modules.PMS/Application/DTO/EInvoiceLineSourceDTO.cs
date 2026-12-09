namespace App.Modules.PMS.Application.DTO;

/// <summary>Một giao dịch nguồn của dòng gộp (bảng kê — <c>EInvoiceItemSource</c>; F-09-06 R-09-06-13).</summary>
public class EInvoiceLineSourceDTO
{
    /// <summary>Số thứ tự dòng hoá đơn chứa nguồn.</summary>
    public int LineNo { get; set; }

    /// <summary>Mã giao dịch nguồn.</summary>
    public int TransactionId { get; set; }

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Tiền trước thuế.</summary>
    public decimal AmountBeforeTax { get; set; }

    /// <summary>Tiền thuế.</summary>
    public decimal TaxAmount { get; set; }
}
