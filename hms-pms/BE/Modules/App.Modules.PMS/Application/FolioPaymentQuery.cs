namespace App.Modules.PMS.Application;

/// <summary>
/// Điều kiện đọc giao dịch THANH TOÁN (<c>Nature</c> 1) của MỌI Folio của một đơn qua VW-05 (<see cref="IFolioTransactionView.ListPaymentsAsync"/>) — tab Thanh toán CHỈ XEM của hộp chi tiết đơn
/// (MOD-06 B4, dev chốt 2026-12-03 UI-06-01-13; R-06-01-27, R-08-01-3). CHỈ ĐỌC.
/// </summary>
/// <param name="ReservationId">Đơn (cùng khách sạn đang mở; khách sạn khác ⇒ trang rỗng).</param>
/// <param name="Kind">Lọc một <c>PaymentKind</c> (0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Công nợ đối tác); trống = mọi loại.</param>
/// <param name="IncludeCancelled">true ⇒ kèm giao dịch ĐÃ HUỶ (trang 100, cờ <c>IsCancelled</c>); dòng đảo dấu (<c>ReferentType</c> 1) KHÔNG bao giờ trả.</param>
/// <param name="PageIndex">Trang (từ 1).</param>
/// <param name="PageSize">Cỡ trang (kẹp về 1..<see cref="IFolioTransactionView.MaxCandidates"/>).</param>
public sealed record FolioPaymentQuery(int ReservationId, byte? Kind, bool IncludeCancelled, int PageIndex, int PageSize);
