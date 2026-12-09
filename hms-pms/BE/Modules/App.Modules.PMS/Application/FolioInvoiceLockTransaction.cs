namespace App.Modules.PMS.Application;

/// <summary>Một giao dịch gốc của lệnh huỷ / chuyển và bill đang chứa nó (đọc DƯỚI khoá của Folio) — đầu vào GATE-07 phần hoá đơn (R-09-06-44).</summary>
/// <param name="TransactionId">Mã giao dịch.</param>
/// <param name="Bill">Bill đang chứa giao dịch.</param>
public sealed record FolioInvoiceLockTransaction(int TransactionId, FolioInvoiceBill Bill);
