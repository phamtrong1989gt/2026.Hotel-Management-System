namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của lệnh hoá đơn TX-15 (R-09-02-6, R-09-02-36, R-09-03-20) — cài trong <c>EInvoiceRepository.Locks.cs</c> bằng <c>RowLockExtensions.LockRowsAsync</c> của lõi (bộ lọc khách sạn áp lên trên: hàng khách sạn khác không bị khoá hay lộ).
/// PHẢI gọi trong giao dịch đang mở; chờ quá hạn ⇒ ném <see cref="EInvoiceLockTimeoutException"/> (dịch vụ đổi thành <c>ERR-BUSY</c>).
/// Thứ tự cố định: <c>TimeSystem</c> (chia sẻ) → <c>Reservation</c> (độc quyền, mã tăng dần) → <c>Transaction</c> (chia sẻ, mã tăng dần) → <c>EInvoice</c> (độc quyền) → <c>Customer</c> (chia sẻ, khi người mua là khách).
/// </summary>
public interface IEInvoiceRowLock
{
    /// <summary>Hàm làm gì: khoá CHIA SẺ hàng ngày hệ thống của khách sạn và trả ngày (giữ tới hết giao dịch). Tham số: <paramref name="timeout"/> — thời hạn chờ; <paramref name="ct"/> — token huỷ. Trả về: ngày hoặc null khi chưa có dòng. Tác dụng phụ: giữ khoá.</summary>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc null.</returns>
    Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá ĐỘC QUYỀN các đơn theo mã TĂNG DẦN. Tham số: <paramref name="reservationIds"/> — mã đơn; <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: số đơn đã khoá (đơn khách sạn khác không tính). Tác dụng phụ: giữ khoá.</summary>
    /// <param name="reservationIds">Mã đơn.</param>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đơn đã khoá.</returns>
    Task<int> LockReservationsAsync(IReadOnlyCollection<int> reservationIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá CHIA SẺ các giao dịch theo mã TĂNG DẦN (lô 500). Tham số: <paramref name="transactionIds"/>; <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: không. Tác dụng phụ: giữ khoá.</summary>
    /// <param name="transactionIds">Mã giao dịch.</param>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task LockTransactionsSharedAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá ĐỘC QUYỀN hàng hoá đơn (so-sánh-rồi-ghi). Tham số: <paramref name="invoiceIds"/> — mã hoá đơn (vd hoá đơn + gốc), khoá theo mã tăng dần; <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: số hàng đã khoá. Tác dụng phụ: giữ khoá.</summary>
    /// <param name="invoiceIds">Mã hoá đơn.</param>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hàng đã khoá.</returns>
    Task<int> LockInvoicesAsync(IReadOnlyCollection<int> invoiceIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khoá CHIA SẺ hàng khách là người mua (TX-15, R-09-01-35). Tham số: <paramref name="customerId"/>; <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: true khi khách còn ở khách sạn này. Tác dụng phụ: giữ khoá.</summary>
    /// <param name="customerId">Mã khách.</param>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách còn tồn tại.</returns>
    Task<bool> LockCustomerSharedAsync(int customerId, TimeSpan timeout, CancellationToken ct = default);
}
