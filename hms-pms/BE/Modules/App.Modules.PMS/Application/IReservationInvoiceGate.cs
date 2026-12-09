namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-12 điều kiện (4) — kiểm do MOD-09 (Hoá đơn điện tử) ĐĂNG KÝ vào cổng hoàn tác của MOD-06 (F-06-14 R-06-14-6, F-06-15 R-06-15-7; F-09-06 R-09-06-46; A-146 thay decisions #41 của Reservation).
/// Giao diện đặt phía Reservation (bên hỏi), cài đặt phía EInvoice (<see cref="EInvoiceReservationUndoGateCheck"/>). Reservation gọi TRONG giao dịch hoàn tác Check-out (K11) / Huỷ - NoShow (K12),
/// SAU khoá X <c>Reservation</c> — cùng hàng mà ký / phát hành hoá đơn khoá X (<c>IEInvoiceRowLock.LockReservationsAsync</c>) nên hai bên không chen nhau. CHỈ ĐỌC.
/// </summary>
public interface IReservationInvoiceGate
{
    /// <summary>
    /// Hàm làm gì: đơn có bill nằm trong hoá đơn còn hiệu lực (dòng <c>EInvoiceReservation</c> của đơn có <c>IsLocked</c>) thì trả vướng Chặn kèm câu nguyên văn của MOD-09; không vướng ⇒ null.
    /// Tham số: <paramref name="reservationId"/> — đơn (khách sạn đang mở); <paramref name="bookingReference"/> — mã đơn cho câu báo; <paramref name="ct"/> — token huỷ.
    /// Trả về: vướng hoặc null. Tác dụng phụ: chỉ đọc. Lỗi đọc ⇒ ném (bên gọi đổi thành «Không kiểm tra được điều kiện…», R-06-14-7).
    /// </summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="bookingReference">Mã đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng Chặn hoặc null.</returns>
    Task<ReservationInvoiceGateIssue?> CheckAsync(int reservationId, string? bookingReference, CancellationToken ct = default);
}
