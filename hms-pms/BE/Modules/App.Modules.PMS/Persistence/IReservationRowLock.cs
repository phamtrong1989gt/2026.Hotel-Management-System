using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của các giao dịch TX-01 / 02 / 03 / 10 của đơn đặt phòng (R-06-02-15, R-06-03-10, R-06-05-17, R-06-09-6). Cài trong <c>ReservationRepository.Locks.cs</c> bằng <c>RowLockExtensions.LockRowsAsync</c>
/// của lõi (bộ lọc khách sạn áp lên trên). PHẢI gọi trong giao dịch đang mở; quá hạn chờ ⇒ ném <see cref="ReservationLockTimeoutException"/> (dịch vụ đổi thành <c>ERR-BUSY</c>).
/// Thứ tự khoá cố định: <c>TimeSystem</c> → (khoá Tồn) → <c>Room</c> (Id tăng dần) → hàng DANH MỤC được tham chiếu (chia sẻ, <see cref="LockCatalogRowsAsync"/>) → <c>Reservation</c> → <c>ReservationRoom</c> → <c>Customer</c>;
/// TX-10 KHÔNG khoá <c>TimeSystem</c>. Giao dịch đã bị CSDL huỷ ⇒ <see cref="ReservationTransactionAbortedException"/>.
/// </summary>
public interface IReservationRowLock
{
    /// <summary>
    /// Khoá ĐỘC QUYỀN theo KHÁCH SẠN (khoá ứng dụng, chủ = giao dịch) PHẢI lấy TRƯỚC khi đọc tồn của lệnh Tạo đơn và giữ tới commit (A-109): hai đơn đồng thời không cùng qua kiểm Tồn / CF-16. Quá hạn chờ ⇒ <see cref="ReservationLockTimeoutException"/>.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockAvailabilityAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá CHIA SẺ hàng ngày hệ thống của khách sạn và trả ngày; chưa có dòng ⇒ null.</summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc null.</returns>
    Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá các phòng theo Id TĂNG DẦN (chia sẻ hoặc độc quyền); phòng không có ở khách sạn của request thì bỏ qua (kiểm tồn tại là việc của người gọi).</summary>
    /// <param name="roomIds">Id phòng.</param>
    /// <param name="mode">Kiểu khoá.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockRoomsAsync(IReadOnlyCollection<int> roomIds, RowLockMode mode, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Khoá CHIA SẺ các hàng danh mục mà lệnh ghi sắp tham chiếu (A-146; DDL không có khoá ngoại — A-60): Xoá / Sửa danh mục (đếm tham chiếu rồi xoá) không xen vào giữa lúc kiểm và lúc ghi đơn.
    /// Thứ tự trong lời gọi: Partner → PartnerGroup → Payment → BookingStatus → RoomType (Id tăng dần). Id null / ≤ 0 bỏ qua; hàng không có ở khách sạn của request thì không khoá (kiểm tồn tại là việc của người gọi).
    /// </summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="partnerGroupId">Nhóm nguồn khách.</param>
    /// <param name="paymentId">Hình thức thanh toán.</param>
    /// <param name="bookingStatusId">Nguồn đặt phòng.</param>
    /// <param name="roomTypeIds">Loại phòng.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockCatalogRowsAsync(int? partnerId, int? partnerGroupId, int? paymentId, int? bookingStatusId, IReadOnlyCollection<int>? roomTypeIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá ĐỘC QUYỀN hàng đơn; false khi đơn không còn / không thuộc khách sạn.</summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được không.</returns>
    Task<bool> LockReservationAsync(int reservationId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá ĐỘC QUYỀN hàng phòng-đơn; false khi không còn / không thuộc khách sạn.</summary>
    /// <param name="reservationRoomId">Id phòng-đơn.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được không.</returns>
    Task<bool> LockReservationRoomAsync(int reservationRoomId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá CHIA SẺ hàng khách (chặn ẩn danh hoá xen vào); false khi không còn / không thuộc khách sạn.</summary>
    /// <param name="customerId">Id khách.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được không.</returns>
    Task<bool> LockCustomerAsync(int customerId, TimeSpan timeout, CancellationToken ct = default);
}
