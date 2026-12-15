using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dựng thử nháp (PrepareDraft — thao tác con K37, CHỈ ĐỌC): dòng, tổng, tổng hợp thuế, trần, điền sẵn người mua / thanh toán, vướng.</summary>
public class EInvoiceDraftPreviewDTO
{
    /// <summary>Dòng.</summary>
    public List<EInvoiceLineDTO> Lines { get; set; } = [];

    /// <summary>Tổng hợp thuế.</summary>
    public List<EInvoiceTaxSummaryDTO> TaxSummaries { get; set; } = [];

    /// <summary>Bill.</summary>
    public List<EInvoiceBillDTO> Bills { get; set; } = [];

    /// <summary>Tổng trước thuế.</summary>
    public decimal TotalAmountBeforeTax { get; set; }

    /// <summary>Tổng thuế.</summary>
    public decimal TotalTaxAmount { get; set; }

    /// <summary>Tổng tiền.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Số tiền bằng chữ.</summary>
    public string AmountInWords { get; set; } = string.Empty;

    /// <summary>Gom tiền phòng đã áp.</summary>
    public bool RoomNightsGrouped { get; set; }

    /// <summary>Số đơn.</summary>
    public int OrderCount { get; set; }

    /// <summary>Vượt trần (R-09-01-10).</summary>
    public bool OverLimit { get; set; }

    /// <summary>Số nháp khi tách.</summary>
    public int GroupCount { get; set; }

    /// <summary>Người mua điền sẵn (R-09-01-26, 27) — null khi để trống.</summary>
    public EInvoiceBuyerDTO? Buyer { get; set; }

    /// <summary>Hình thức thanh toán điền sẵn (R-09-01-30).</summary>
    public EPaymentMethodType? PaymentMethod { get; set; }

    /// <summary>Vướng / cảnh báo.</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];
}
