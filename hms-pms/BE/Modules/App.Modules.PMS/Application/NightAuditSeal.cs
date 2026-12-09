namespace App.Modules.PMS.Application;

/// <summary>Bốn số niêm phong của một ngày do MOD-08 (NA-34) tính và trả; MOD-11 chỉ ghi đúng giá trị nhận được vào dòng Close (R-11-02-44, R-08-09-63). Dấu giữ theo dấu lưu của <c>Total</c> (DC-09).</summary>
/// <param name="TransactionCount">Số giao dịch có <c>DateSystem</c> = ngày (kể cả đảo dấu, trang 100).</param>
/// <param name="Revenue">Tổng <c>Total</c> doanh thu.</param>
/// <param name="Payment">Tổng <c>Total</c> thanh toán.</param>
/// <param name="Cash">Tổng <c>Total</c> tiền mặt (số ròng).</param>
public sealed record NightAuditSeal(int TransactionCount, decimal Revenue, decimal Payment, decimal Cash);
