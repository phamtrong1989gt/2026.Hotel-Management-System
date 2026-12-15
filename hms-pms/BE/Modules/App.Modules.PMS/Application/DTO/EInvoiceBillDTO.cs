namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill (M2 / M3 / bill của hoá đơn — R-09-01-8, R-09-01-56).</summary>
public class EInvoiceBillDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Folio (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Đối tác của đơn.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Tên đối tác.</summary>
    public string? PartnerName { get; set; }

    /// <summary>Ngày hoàn tất đơn (R-09-01-7).</summary>
    public DateOnly? CompletedDate { get; set; }

    /// <summary>Số phòng của Folio hoặc «Sổ quỹ chung».</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Số giao dịch Revenue.</summary>
    public int RevenueCount { get; set; }

    /// <summary>Tổng Revenue.</summary>
    public decimal RevenueTotal { get; set; }

    /// <summary>Có thông tin khách của bill (FolioPageInfo).</summary>
    public bool HasGuestInfo { get; set; }

    /// <summary>Số trang có doanh thu của đơn.</summary>
    public int RevenuePageCount { get; set; }

    /// <summary>Đủ điều kiện (không có vướng Chặn).</summary>
    public bool IsEligible { get; set; }

    /// <summary>Vướng của bill.</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];

    /// <summary>Tóm tắt vướng / «Đủ điều kiện».</summary>
    public string EligibilityText { get; set; } = string.Empty;

    /// <summary>Nháp đang chứa bill.</summary>
    public List<int> InDraftIds { get; set; } = [];

    /// <summary>«Có trong nháp số …».</summary>
    public string? InDraftText { get; set; }

    /// <summary>Có giao dịch điều chỉnh (PostMode Adjustment — R-09-03-9).</summary>
    public bool HasAdjustmentTransaction { get; set; }

    /// <summary>Tên khách của bill (nếu có).</summary>
    public string? GuestName { get; set; }

    /// <summary>Các dòng dịch vụ của bill (hộp chọn bill).</summary>
    public List<EInvoiceBillLineDTO> ServiceLines { get; set; } = [];

    /// <summary>Đang khoá trong hoá đơn (bill của hoá đơn — chi tiết).</summary>
    public bool IsLocked { get; set; }
}
