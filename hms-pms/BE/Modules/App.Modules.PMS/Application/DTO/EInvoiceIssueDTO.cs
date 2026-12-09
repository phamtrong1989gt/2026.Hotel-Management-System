namespace App.Modules.PMS.Application.DTO;

/// <summary>Một vướng / cảnh báo của hoá đơn (R-09-01-5): mã · thông điệp · mức; gắn bill khi vướng theo bill.</summary>
public class EInvoiceIssueDTO
{
    /// <summary>Mã vướng (bảng «Ngoại lệ & mã lỗi»).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Thông điệp.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Mức.</summary>
    public EInvoiceIssueLevel Level { get; set; }

    /// <summary>Đơn của bill (khi vướng theo bill).</summary>
    public int? ReservationId { get; set; }

    /// <summary>Folio của bill.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang của bill.</summary>
    public int? Page { get; set; }
}
