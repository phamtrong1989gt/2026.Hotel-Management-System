namespace App.Modules.PMS.Application;

/// <summary>
/// Tổng giao dịch HIỆU LỰC (không ở trang 100) của MỘT <c>PaymentKind</c> trên mọi Folio của đơn (VW-05; MOD-06 B3 / B4). <see cref="Amount"/> dương theo loại (như <see cref="FolioPaymentRow.Amount"/>).
/// </summary>
/// <param name="Kind">PaymentKind 0..3.</param>
/// <param name="Amount">Tổng số tiền dương theo loại.</param>
/// <param name="Count">Số giao dịch hiệu lực.</param>
public sealed record FolioPaymentKindTotal(byte Kind, decimal Amount, int Count);
