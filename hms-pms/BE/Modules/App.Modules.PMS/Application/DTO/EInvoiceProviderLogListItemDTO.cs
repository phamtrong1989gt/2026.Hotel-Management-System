using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng thẻ Nhật ký nhà cung cấp (M3; F-09-06 R-09-06-21…23). KHÔNG chứa payload — chỉ cờ <see cref="HasPayload"/> (R-09-06-26).</summary>
public class EInvoiceProviderLogListItemDTO
{
    /// <summary>Mã dòng log.</summary>
    public int Id { get; set; }

    /// <summary>Hoá đơn.</summary>
    public int EInvoiceId { get; set; }

    /// <summary>Số hoá đơn hoặc «Nháp số [Id]».</summary>
    public string InvoiceDisplayNumber { get; set; } = string.Empty;

    /// <summary>Hành động.</summary>
    public EInvoiceProviderLogAction Action { get; set; }

    /// <summary>Lần gọi.</summary>
    public int? AttemptNo { get; set; }

    /// <summary>Kết quả.</summary>
    public bool IsSuccess { get; set; }

    /// <summary>Dòng có nội dung gửi hoặc nhận (nút «Xem nội dung» — R-09-06-23).</summary>
    public bool HasPayload { get; set; }

    /// <summary>Thời điểm gọi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người bấm nút dẫn tới cuộc gọi.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Tên người thực hiện (0 = «Hệ thống» — R-09-06-12).</summary>
    public string? CreatedUserName { get; set; }
}
