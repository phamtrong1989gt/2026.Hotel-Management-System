namespace App.Modules.PMS.Application;

/// <summary>Một dòng VW-22 «Bill của đơn» (F-08-09 R-08-09-23, 26): MỘT bill (Folio, trang) CÓ giao dịch hiệu lực — không có dòng cho trang 100.</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="FolioReservationRoomId">Phòng-đơn của Folio; trống = sổ quỹ chung.</param>
/// <param name="Page">Trang (bill), 1..CF-08.</param>
/// <param name="RevenueTotal">Tổng <c>Total</c> Revenue của bill.</param>
/// <param name="PaymentTotal">Tổng thanh toán của bill (số âm của tổng <c>Total</c> Payment).</param>
/// <param name="Balance">Số dư bill = tổng <c>Total</c> (dương: khách còn nợ; âm: khách thừa tiền).</param>
/// <param name="Count">Số giao dịch hiệu lực.</param>
/// <param name="HasDeposit">Bill có ít nhất một giao dịch Deposit hiệu lực (DC-17).</param>
public sealed record FolioBillBalance(int ReservationId, int? FolioReservationRoomId, int Page, decimal RevenueTotal, decimal PaymentTotal, decimal Balance, int Count, bool HasDeposit);
