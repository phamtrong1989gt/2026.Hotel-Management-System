namespace App.Modules.PMS.Application;

/// <summary>Vướng Chặn GATE-12 (4) do MOD-09 trả (R-09-06-46): mã của MOD-09 và câu NGUYÊN VĂN mà MOD-06 hiện cho người dùng (R-06-14-6, R-06-15-7).</summary>
/// <param name="Code">Mã của MOD-09 (vd <c>DON_CO_BILL_TRONG_HOA_DON</c>).</param>
/// <param name="Message">Câu báo nguyên văn.</param>
public sealed record ReservationInvoiceGateIssue(string Code, string Message);
