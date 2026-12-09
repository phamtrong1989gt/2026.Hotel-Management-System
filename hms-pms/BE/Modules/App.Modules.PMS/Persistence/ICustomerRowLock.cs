namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của MOD-03 đợt 2 (A-129 mục 2 / 6): TX-09 (ẩn danh hoá) / TX-20 (gộp) khoá ĐỘC QUYỀN hàng <c>Customer</c> theo Id TĂNG DẦN, có thời hạn; lô ẩn danh hoá «nhận» hàng <c>BatchOperation</c> không chờ.
/// Cài ở <c>CustomerRepository.Locks.cs</c> bằng <c>RowLockExtensions.LockRowsAsync</c> của lõi (chỉ SQL Server, trong giao dịch đang mở; bộ lọc khách sạn áp lên trên). Đăng ký DI = CÙNG thể hiện <see cref="ICustomerRepository"/>.
/// </summary>
public interface ICustomerRowLock
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền các hàng khách theo Id tăng dần (thứ tự khoá của TX-20). Tham số: <paramref name="customerIds"/> — mã khách; <paramref name="timeout"/> — thời hạn chờ MỖI hàng; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> khi khoá được MỌI hàng; <c>false</c> khi có hàng không còn / khách sạn khác. Tác dụng phụ: giữ khoá tới hết giao dịch; bận ⇒ <see cref="CustomerLockTimeoutException"/>.
    /// </summary>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="timeout">Thời hạn chờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đã khoá đủ hay không.</returns>
    Task<bool> LockCustomersAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: «nhận» một lô bằng khoá độc quyền hàng <c>BatchOperation</c> KHÔNG chờ (A-129 mục 6). Tham số: <paramref name="batchId"/> — lô; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> = đã giữ; <c>false</c> = lần chạy khác đang giữ (hoặc lô không còn). Tác dụng phụ: giữ khoá tới hết giao dịch.
    /// </summary>
    /// <param name="batchId">Lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đã nhận lô hay không.</returns>
    Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default);
}
