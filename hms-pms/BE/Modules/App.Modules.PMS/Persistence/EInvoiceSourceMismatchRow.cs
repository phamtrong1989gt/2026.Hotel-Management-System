using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Một hoá đơn đã ký lệch tổng giao dịch nguồn — dòng của NA-30 phần (a) và bộ lọc Kiểm Đóng ngày = 1 (F-09-06 R-09-06-47, 11). Tổng nguồn tính TẠI CSDL (dòng thường theo <c>EInvoiceItem.TransactionId</c>,
/// dòng gộp theo <c>EInvoiceItemSource</c>; giao dịch không tra được tính 0).
/// </summary>
public sealed class EInvoiceSourceMismatchRow
{
    /// <summary>Mã hoá đơn.</summary>
    public int Id { get; init; }

    /// <summary>Số hoá đơn (trống khi chưa có số).</summary>
    public string? InvoiceNumber { get; init; }

    /// <summary>Trạng thái (Signed / Issued / Adjusted).</summary>
    public EInvoiceStatus Status { get; init; }

    /// <summary>Thời điểm ký.</summary>
    public DateTime? SignedAt { get; init; }

    /// <summary>Tổng tiền của hoá đơn.</summary>
    public decimal TotalAmount { get; init; }

    /// <summary>Tổng <c>Total</c> của mọi giao dịch nguồn.</summary>
    public decimal SourceTotal { get; init; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; init; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; init; }

    /// <summary>Thời điểm tạo.</summary>
    public DateTime CreatedDate { get; init; }

    /// <summary>Thời điểm sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; init; }
}
