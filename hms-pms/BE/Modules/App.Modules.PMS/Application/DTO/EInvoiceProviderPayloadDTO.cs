using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Nội dung gửi và nhận của một lần gọi (M4; F-09-06 R-09-06-24): NGUYÊN văn (D90), mỗi phần cắt ở 20000 ký tự đầu tại máy chủ.</summary>
public class EInvoiceProviderPayloadDTO
{
    /// <summary>Mã dòng log.</summary>
    public int Id { get; set; }

    /// <summary>Hoá đơn.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Số hoá đơn hoặc «Nháp số [Id]».</summary>
    public string InvoiceDisplayNumber { get; set; } = string.Empty;

    /// <summary>Hành động.</summary>
    public EInvoiceProviderLogAction Action { get; set; }

    /// <summary>Kết quả.</summary>
    public bool IsSuccess { get; set; }

    /// <summary>Thời điểm gọi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Nội dung gửi (đã cắt).</summary>
    public string? RequestPayload { get; set; }

    /// <summary>Nội dung gửi dài hơn 20000 ký tự (nhãn «đã cắt»).</summary>
    public bool RequestTruncated { get; set; }

    /// <summary>Nội dung nhận (đã cắt).</summary>
    public string? ResponsePayload { get; set; }

    /// <summary>Nội dung nhận dài hơn 20000 ký tự.</summary>
    public bool ResponseTruncated { get; set; }
}
