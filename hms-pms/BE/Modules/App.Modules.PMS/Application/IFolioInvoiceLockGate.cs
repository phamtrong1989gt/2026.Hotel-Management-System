namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-07 (huỷ giao dịch, chuyển trang, chuyển Folio) và GATE-09 (ghi giao dịch tiền) — PHẦN HOÁ ĐƠN do MOD-09 đăng ký vào cổng của MOD-08 (F-09-06 R-09-06-44, 45; DEV CHỐT 2a của #35, A-147).
/// Giao diện đặt phía Folio (bên hỏi), cài đặt phía EInvoice (<see cref="EInvoiceFolioLockGateCheck"/>); bản mặc định <see cref="NoFolioInvoiceLockGate"/> «không vướng» đăng ký <c>TryAdd</c>.
/// Folio gọi TRONG giao dịch ghi, SAU khoá <c>Reservation</c> (+ <c>Transaction</c> độc quyền với huỷ / chuyển) — cùng hàng mà ký hoá đơn khoá X (TX-15) nên hai bên không chen nhau. CHỈ ĐỌC.
/// </summary>
public interface IFolioInvoiceLockGate
{
    /// <summary>
    /// Hàm làm gì: GATE-07 phần hoá đơn — huỷ: giao dịch nằm trong bill thuộc hoá đơn còn hiệu lực ⇒ <c>GIAO_DICH_TRONG_HOA_DON</c>; chuyển trang / Folio: bill nguồn hoặc bill đích thuộc hoá đơn còn hiệu lực ⇒ <c>BILL_TRONG_HOA_DON</c>.
    /// Tham số: <paramref name="operation"/> — thao tác; <paramref name="transactions"/> — giao dịch gốc kèm bill đang chứa; <paramref name="target"/> — bill đích (chỉ chuyển trang / Folio); <paramref name="ct"/> — token huỷ.
    /// Trả về: các vướng Chặn (rỗng nếu đạt). Tác dụng phụ: chỉ đọc. Lỗi đọc ⇒ ném (cả lệnh của Folio hoàn lại).
    /// </summary>
    /// <param name="operation">Thao tác của GATE-07.</param>
    /// <param name="transactions">Giao dịch gốc và bill của chúng.</param>
    /// <param name="target">Bill đích (null với huỷ).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các vướng Chặn.</returns>
    Task<IReadOnlyList<FolioInvoiceLockIssue>> CheckTransactionsAsync(FolioInvoiceLockOperation operation, IReadOnlyCollection<FolioInvoiceLockTransaction> transactions, FolioInvoiceBill? target, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: GATE-09 phần hoá đơn — bill đích của dòng ghi (mọi loại giao dịch, cả chế độ Normal và Adjustment) nằm trong hoá đơn còn hiệu lực ⇒ vướng Chặn <c>BILL_TRONG_HOA_DON</c>.
    /// Tham số: <paramref name="target"/> — bill đích; <paramref name="ct"/> — token huỷ. Trả về: vướng hoặc null. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="target">Bill đích của dòng ghi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng Chặn hoặc null.</returns>
    Task<FolioInvoiceLockIssue?> CheckPostAsync(FolioInvoiceBill target, CancellationToken ct = default);
}
