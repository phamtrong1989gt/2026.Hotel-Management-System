namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bộ cấp số thứ tự của <c>BookingReference</c> (H5, QP-7, R-06-02-14: <c>BK-&lt;năm&gt;-&lt;số 5 chữ số&gt;</c>, đếm theo năm trên TOÀN hệ thống, lỗi giao dịch thì không tiêu số). Chưa có bảng đếm ở <c>sql-table/</c> (GAP): cài
/// bằng khoá ứng dụng <c>sp_getapplock</c> theo năm (chủ = giao dịch) + MAX phần số của mã cùng năm ở mọi khách sạn + 1, chỉ mục duy nhất <c>UX_Reservation_BookingReference</c> làm lưới an toàn. PHẢI gọi trong giao dịch đang mở.
/// </summary>
public interface IBookingReferenceSequence
{
    /// <summary>Hàm làm gì: lấy số thứ tự kế tiếp của năm <paramref name="year"/>. Tác dụng phụ: giữ khoá ứng dụng tới hết giao dịch (không ghi bảng nào). Quá hạn chờ ⇒ <see cref="ReservationLockTimeoutException"/>.</summary>
    /// <param name="year">Năm của ngày hệ thống.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số thứ tự kế tiếp (từ 1).</returns>
    Task<int> NextAsync(int year, TimeSpan timeout, CancellationToken ct = default);
}
