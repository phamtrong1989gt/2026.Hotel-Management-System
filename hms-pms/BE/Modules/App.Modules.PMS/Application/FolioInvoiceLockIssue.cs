namespace App.Modules.PMS.Application;

/// <summary>Vướng Chặn phần hoá đơn của GATE-07 / GATE-09 (R-09-06-44, 45): mã của MOD-09 và câu NGUYÊN VĂN mà Folio hiện cho người dùng; kèm mã giao dịch vướng khi có (đánh dấu đỏ ở hộp huỷ / chuyển).</summary>
/// <param name="Code">Mã vướng (<c>GIAO_DICH_TRONG_HOA_DON</c> · <c>BILL_TRONG_HOA_DON</c>).</param>
/// <param name="Message">Câu báo nguyên văn.</param>
/// <param name="TransactionId">Giao dịch vướng (GATE-07) hoặc null.</param>
public sealed record FolioInvoiceLockIssue(string Code, string Message, int? TransactionId = null);
