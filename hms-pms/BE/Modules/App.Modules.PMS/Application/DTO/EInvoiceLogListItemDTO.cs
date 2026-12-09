using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng danh sách tra cứu hoá đơn (M1; F-09-06 R-09-06-5, 12, 43). Người mua là bản chụp trên hoá đơn; không số giấy tờ / payload.</summary>
public class EInvoiceLogListItemDTO
{
    /// <summary>Mã hoá đơn.</summary>
    public int Id { get; set; }

    /// <summary>Số hoá đơn hoặc «Nháp số [Id]».</summary>
    public string DisplayNumber { get; set; } = string.Empty;

    /// <summary>Số hoá đơn (trống ở nháp / đã ký chưa phát hành).</summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>Mẫu số.</summary>
    public string? TemplateNo { get; set; }

    /// <summary>Ký hiệu.</summary>
    public string? SeriesSymbol { get; set; }

    /// <summary>Trạng thái.</summary>
    public EInvoiceStatus Status { get; set; }

    /// <summary>Loại hoá đơn.</summary>
    public EInvoiceType InvoiceType { get; set; }

    /// <summary>Ngày hoá đơn (ngày hệ thống lúc tạo nháp — R-09-06-8).</summary>
    public DateTime InvoiceDate { get; set; }

    /// <summary>Ngày lập pháp lý (trống ở nháp).</summary>
    public DateOnly? LegalInvoiceDate { get; set; }

    /// <summary>Tên người mua (bản chụp).</summary>
    public string BuyerName { get; set; } = string.Empty;

    /// <summary>Mã số thuế người mua.</summary>
    public string? BuyerTaxCode { get; set; }

    /// <summary>Số đơn (từ <c>EInvoiceReservation</c>).</summary>
    public int OrderCount { get; set; }

    /// <summary>Số bill (từ <c>EInvoiceReservation</c>).</summary>
    public int BillCount { get; set; }

    /// <summary>Tổng tiền.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Hoá đơn gốc (điều chỉnh / thay thế).</summary>
    public int? RelatedInvoiceId { get; set; }

    /// <summary>Loại quan hệ.</summary>
    public EInvoiceRelationType? RelationType { get; set; }

    /// <summary>Chữ «Điều chỉnh / Thay thế [số gốc]».</summary>
    public string? RelationText { get; set; }

    /// <summary>Người huỷ (mã lõi).</summary>
    public int? CancelledBy { get; set; }

    /// <summary>Tên người huỷ (0 = «Hệ thống»; không tra được thì hiện mã — R-09-06-12).</summary>
    public string? CancelledByName { get; set; }

    /// <summary>Môi trường (trống khi chưa phát hành lần nào).</summary>
    public EInvoiceEnvironment? ProviderEnvironment { get; set; }

    /// <summary>Đã quá thời hạn lưu (R-09-06-9).</summary>
    public bool RetentionExpired { get; set; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedDate { get; set; }
}
