using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Dữ kiện của MỘT bill đọc cho hoá đơn (VW-22 / VW-03 / VW-04 / VW-05 — đọc bằng repository chỉ đọc, GAP backlog) + kết quả kiểm sẵn GATE-10 (R-09-01-4, 5).</summary>
public sealed class EInvoiceBillFacts
{
    /// <summary>Khoá bill.</summary>
    public EInvoiceBillKey Key { get; init; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Đối tác của đơn.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Nhóm nguồn khách của đơn.</summary>
    public int? PartnerGroupId { get; set; }

    /// <summary>Tên đối tác.</summary>
    public string? PartnerName { get; set; }

    /// <summary>Tên khách của bill (FolioPageInfo), nếu có.</summary>
    public string? GuestName { get; set; }

    /// <summary>Đơn hoàn tất (DC-16).</summary>
    public bool IsCompleted { get; set; }

    /// <summary>Ngày hoàn tất đơn (R-09-01-7).</summary>
    public DateOnly? CompletedDate { get; set; }

    /// <summary>Tên Folio.</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Giao dịch Revenue hiệu lực của bill.</summary>
    public List<Transaction> Revenue { get; set; } = [];

    /// <summary>Có thông tin khách của bill.</summary>
    public bool HasGuestInfo { get; set; }

    /// <summary>Số trang có doanh thu của đơn.</summary>
    public int RevenuePageCount { get; set; }

    /// <summary>Hoá đơn còn hiệu lực đang khoá bill (khác hoá đơn bỏ qua).</summary>
    public int? LockedByInvoiceId { get; set; }

    /// <summary>Số hoá đơn đang khoá bill.</summary>
    public string? LockedByInvoiceNumber { get; set; }

    /// <summary>Nháp đang chứa bill (cảnh báo R-09-01-34).</summary>
    public List<int> InDraftIds { get; set; } = [];

    /// <summary>Có giao dịch điều chỉnh (PostMode 1).</summary>
    public bool HasAdjustmentTransaction { get; set; }

    /// <summary>Vướng (Chặn / Cảnh báo).</summary>
    public List<EInvoiceIssueDTO> Issues { get; set; } = [];

    /// <summary>Không có vướng Chặn.</summary>
    public bool IsEligible => Issues.All(x => x.Level != EInvoiceIssueLevel.Block);

    /// <summary>Tên bill hiển thị.</summary>
    public string Name => EInvoiceRules.BillName(FolioName, Key.Page, BookingReference);
}
