namespace App.Modules.PMS.Application;

/// <summary>
/// Phần còn nợ của MỘT giao dịch Receivable GỐC tại ngày D (R-08-11-11, R-08-11-43) — kết quả tính của <see cref="PartnerDebtMath"/>.
/// </summary>
/// <param name="TransactionId">Giao dịch Receivable gốc.</param>
/// <param name="ReservationId">Đơn chứa giao dịch.</param>
/// <param name="BookingReference">Mã đặt phòng của đơn.</param>
/// <param name="DateSystem">Ngày ghi nợ.</param>
/// <param name="AgeDays">Tuổi nợ (ngày) tới D (R-08-11-14).</param>
/// <param name="Amount">Giá trị tuyệt đối của <c>Total</c>.</param>
/// <param name="ReversedAmount">Phần đã đảo dấu (dòng đối ứng hiệu lực tại D).</param>
/// <param name="AllocatedAmount">Tổng phân bổ của phiếu thu chưa bị đảo tại D.</param>
/// <param name="Outstanding">Phần còn nợ = Amount − ReversedAmount − AllocatedAmount.</param>
public sealed record PartnerDebtLine(int TransactionId, int ReservationId, string BookingReference, DateTime DateSystem, int AgeDays, decimal Amount, decimal ReversedAmount, decimal AllocatedAmount, decimal Outstanding);
