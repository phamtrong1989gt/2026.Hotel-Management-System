using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng danh sách hoá đơn (M1 · M6 · M8 — R-09-01-55, R-09-02-39, R-09-03-19). Không có số giấy tờ người mua (UI-09-01-10).</summary>
public class EInvoiceListItemDTO
{
    /// <summary>Mã.</summary>
    public int Id { get; set; }

    /// <summary>Số hoá đơn hoặc «Nháp số [Id]».</summary>
    public string DisplayNumber { get; set; } = string.Empty;

    /// <summary>Trạng thái.</summary>
    public EInvoiceStatus Status { get; set; }

    /// <summary>Loại hoá đơn.</summary>
    public EInvoiceType InvoiceType { get; set; }

    /// <summary>Người mua.</summary>
    public string BuyerName { get; set; } = string.Empty;

    /// <summary>Mã số thuế người mua.</summary>
    public string? BuyerTaxCode { get; set; }

    /// <summary>Số đơn.</summary>
    public int OrderCount { get; set; }

    /// <summary>Số bill.</summary>
    public int BillCount { get; set; }

    /// <summary>Số dòng.</summary>
    public int LineCount { get; set; }

    /// <summary>Tổng tiền.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Ngày lập nháp (ngày hệ thống lúc tạo).</summary>
    public DateTime InvoiceDate { get; set; }

    /// <summary>Ngày lập pháp lý.</summary>
    public DateOnly? LegalInvoiceDate { get; set; }

    /// <summary>Số hoá đơn.</summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>Ký hiệu.</summary>
    public string? SeriesSymbol { get; set; }

    /// <summary>Mã tra cứu.</summary>
    public string? LookupCode { get; set; }

    /// <summary>Hoá đơn gốc.</summary>
    public int? RelatedInvoiceId { get; set; }

    /// <summary>Loại quan hệ.</summary>
    public EInvoiceRelationType? RelationType { get; set; }

    /// <summary>«Điều chỉnh / Thay thế [số gốc]».</summary>
    public string? RelationText { get; set; }

    /// <summary>Cần kiểm lại.</summary>
    public bool NeedsRecheck { get; set; }

    /// <summary>Số lần thử phát hành.</summary>
    public int IssueAttemptCount { get; set; }

    /// <summary>Kết quả chưa rõ.</summary>
    public bool IssueUnknownResult { get; set; }

    /// <summary>Lỗi gần nhất (EInvoiceProviderLog, rút gọn).</summary>
    public string? LastError { get; set; }

    /// <summary>Môi trường (trống khi chưa phát hành lần nào).</summary>
    public EInvoiceEnvironment? ProviderEnvironment { get; set; }

    /// <summary>Ngày hoàn tất đơn lớn nhất.</summary>
    public DateOnly? CompletedDate { get; set; }

    /// <summary>Cảnh báo lập chậm (CF-23).</summary>
    public bool IsLate { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn qua IUserMappingService — chỉ Id + tên hiển thị + ảnh).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Tên người tạo («Hệ thống» khi 0).</summary>
    public string? CreatedUserName { get; set; }

    /// <summary>Dấu cập nhật (UpdatedDate ?? CreatedDate).</summary>
    public DateTime Stamp { get; set; }

    /// <summary>Mã đặt phòng của các bill trong hoá đơn.</summary>
    public List<string> BookingReferences { get; set; } = [];

    /// <summary>Mã đặt phòng gộp một chuỗi (cột xuất Excel).</summary>
    public string BookingReferenceText => string.Join(", ", BookingReferences);

    /// <summary>Nháp đã điều chỉnh tay (khoá gom / gộp và thêm / bỏ bill).</summary>
    public bool LinesAdjusted { get; set; }
}
