using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Chi tiết hoá đơn (GetById — quyền Detail; M5 / M10 / M11): cột hoá đơn + dòng + bill + tổng hợp thuế + chuỗi quan hệ. [PII] người mua (D90).</summary>
public class EInvoiceDetailDTO
{
    /// <summary>Mã.</summary>
    public int Id { get; set; }

    /// <summary>Số hiển thị.</summary>
    public string DisplayNumber { get; set; } = string.Empty;

    /// <summary>Trạng thái.</summary>
    public EInvoiceStatus Status { get; set; }

    /// <summary>Loại hoá đơn.</summary>
    public EInvoiceType InvoiceType { get; set; }

    /// <summary>Có mã cơ quan thuế.</summary>
    public bool HasTaxAuthorityCode { get; set; }

    /// <summary>Ngày lập nháp.</summary>
    public DateTime InvoiceDate { get; set; }

    /// <summary>Ngày lập pháp lý.</summary>
    public DateOnly? LegalInvoiceDate { get; set; }

    /// <summary>Mẫu số.</summary>
    public string? TemplateNo { get; set; }

    /// <summary>Ký hiệu.</summary>
    public string? SeriesSymbol { get; set; }

    /// <summary>Nhà cung cấp.</summary>
    public string? ProviderCode { get; set; }

    /// <summary>Môi trường.</summary>
    public EInvoiceEnvironment? ProviderEnvironment { get; set; }

    /// <summary>Người bán — tên.</summary>
    public string? SellerName { get; set; }

    /// <summary>Người bán — MST.</summary>
    public string? SellerTaxCode { get; set; }

    /// <summary>Người bán — địa chỉ.</summary>
    public string? SellerAddress { get; set; }

    /// <summary>Người mua.</summary>
    public EInvoiceBuyerDTO Buyer { get; set; } = new();

    /// <summary>Đã che nháp (EV-24).</summary>
    public bool BuyerPersonalDataCleared { get; set; }

    /// <summary>Cần kiểm lại.</summary>
    public bool NeedsRecheck { get; set; }

    /// <summary>Hình thức thanh toán.</summary>
    public EPaymentMethodType PaymentMethod { get; set; }

    /// <summary>Gộp dòng.</summary>
    public bool LinesMerged { get; set; }

    /// <summary>Gom tiền phòng.</summary>
    public bool RoomNightsGrouped { get; set; }

    /// <summary>Đã điều chỉnh dòng bằng tay.</summary>
    public bool LinesAdjusted { get; set; }

    /// <summary>Tổng giao dịch nguồn hiện hành (chỉ tính ở nháp đã điều chỉnh tay — để báo lệch).</summary>
    public decimal? SourceTotalAmount { get; set; }

    /// <summary>Tổng trước thuế.</summary>
    public decimal TotalAmountBeforeTax { get; set; }

    /// <summary>Tổng thuế.</summary>
    public decimal TotalTaxAmount { get; set; }

    /// <summary>Tổng tiền.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Số tiền bằng chữ.</summary>
    public string AmountInWords { get; set; } = string.Empty;

    /// <summary>Hoá đơn gốc.</summary>
    public int? RelatedInvoiceId { get; set; }

    /// <summary>Loại quan hệ.</summary>
    public EInvoiceRelationType? RelationType { get; set; }

    /// <summary>Lý do quan hệ.</summary>
    public string? RelationReason { get; set; }

    /// <summary>Số văn bản thoả thuận.</summary>
    public string? RelationAgreementRef { get; set; }

    /// <summary>Ngày văn bản.</summary>
    public DateOnly? RelationAgreementDate { get; set; }

    /// <summary>Thời điểm ký.</summary>
    public DateTime? SignedAt { get; set; }

    /// <summary>Số hoá đơn.</summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>Mã tra cứu.</summary>
    public string? LookupCode { get; set; }

    /// <summary>Mã cơ quan thuế.</summary>
    public string? TaxAuthorityCode { get; set; }

    /// <summary>Mã chính nhà cung cấp.</summary>
    public string? ProviderInvoiceId { get; set; }

    /// <summary>Số lần thử.</summary>
    public int IssueAttemptCount { get; set; }

    /// <summary>Kết quả chưa rõ.</summary>
    public bool IssueUnknownResult { get; set; }

    /// <summary>Giờ phát hành.</summary>
    public DateTime? IssuedAt { get; set; }

    /// <summary>Thời điểm huỷ.</summary>
    public DateTime? CancelledAt { get; set; }

    /// <summary>Lý do huỷ.</summary>
    public string? CancelReason { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Dấu cập nhật (ExpectedStamp của lệnh sửa).</summary>
    public DateTime Stamp { get; set; }

    /// <summary>Lỗi gần nhất.</summary>
    public string? LastError { get; set; }

    /// <summary>Dòng.</summary>
    public List<EInvoiceLineDTO> Items { get; set; } = [];

    /// <summary>Bill.</summary>
    public List<EInvoiceBillDTO> Bills { get; set; } = [];

    /// <summary>Tổng hợp thuế.</summary>
    public List<EInvoiceTaxSummaryDTO> TaxSummaries { get; set; } = [];

    /// <summary>Chuỗi quan hệ (gốc + mọi hoá đơn quan hệ).</summary>
    public List<EInvoiceRelationDTO> Relations { get; set; } = [];

    /// <summary>Cảnh báo (lập chậm, không trả mã CQT).</summary>
    public List<EInvoiceIssueDTO> Warnings { get; set; } = [];
}
