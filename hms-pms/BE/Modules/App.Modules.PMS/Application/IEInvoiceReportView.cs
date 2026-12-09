namespace App.Modules.PMS.Application;

/// <summary>
/// VW-12 — khung nhìn hoá đơn MOD-09 công bố cho MOD-15 (báo cáo; báo cáo khác thêm sau qua EP-06) — F-09-06 R-09-06-55 (DEV CHỐT 2c của #35, A-147). CHƯA có bên đọc (MOD-15 nối sau).
/// CHỈ ĐỌC, theo khách sạn đang mở (H1). KHÔNG công bố <c>Buyer*</c>, <c>AmountInWords</c>, payload, khoá nhà cung cấp, <c>ProviderEnvironment</c>, mã <c>EInvoiceProviderRef</c>; MOD-08 không đọc VW-12 (hỏi GATE-07 / GATE-09).
/// </summary>
public interface IEInvoiceReportView
{
    /// <summary>
    /// Hàm làm gì: một trang hoá đơn theo bộ lọc (khoảng <c>LegalInvoiceDate</c> hai đầu tính cả, <c>Status</c> một hoặc nhiều — rỗng là không lọc, tối đa 100 mã đơn) kèm bill và tổng theo <c>TaxRateType</c> của các hoá đơn trong trang.
    /// Tham số: <paramref name="query"/> — bộ lọc + trang (DC-14); <paramref name="ct"/> — token huỷ. Trả về: trang. Tác dụng phụ: chỉ đọc.
    /// Lỗi: quá 100 mã đơn ⇒ ném <see cref="EInvoiceAbortException"/> mã <c>LIST_TOO_LONG</c> (người gọi chia lô).
    /// </summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang VW-12.</returns>
    Task<EInvoiceReportPage> GetPageAsync(EInvoiceReportQuery query, CancellationToken ct = default);
}
