namespace App.Modules.PMS.Application;

/// <summary>
/// Một trang giao dịch thanh toán của đơn (VW-05 <see cref="IFolioTransactionView.ListPaymentsAsync"/>; MOD-06 B4) kèm tổng theo loại (giao dịch hiệu lực, KHÔNG phụ thuộc bộ lọc loại / trang) và
/// «đã thu ròng» = −Σ <c>Total</c> mọi giao dịch <c>Nature</c> 1 của đơn (cùng công thức <c>TotalPaid</c> của Folio — R-08-01-13).
/// </summary>
public sealed class FolioPaymentPage
{
    /// <summary>Dòng của trang (ngày hệ thống giảm dần rồi Id giảm dần).</summary>
    public IReadOnlyList<FolioPaymentRow> Items { get; init; } = [];

    /// <summary>Tổng số dòng khớp bộ lọc (trước phân trang).</summary>
    public int Total { get; init; }

    /// <summary>Tổng theo loại 0..3 (luôn đủ bốn phần tử, loại không có giao dịch = 0).</summary>
    public IReadOnlyList<FolioPaymentKindTotal> ByKind { get; init; } = [];

    /// <summary>Đã thu ròng (cọc + thanh toán + công nợ − hoàn).</summary>
    public decimal PaidNet { get; init; }
}
