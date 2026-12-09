namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của TX-08 (Đóng ngày / Mở lại ngày — F-11-02 R-11-02-34…36, F-11-03 R-11-03-20): khoá ĐỘC QUYỀN dòng <c>TimeSystem</c> của khách sạn đang làm việc (chờ các giao dịch TX-01…TX-28 đang giữ khoá CHIA SẺ),
/// rồi (chỉ Đóng ngày) khoá CHIA SẺ mọi dòng <c>Room</c> của khách sạn tới hết giao dịch. Gọi TRONG giao dịch đang mở; quá <c>timeout</c> (CF-31) ⇒ <see cref="TimeSystemLockTimeoutException"/>.
/// Cài ở <see cref="TimeSystemRepository"/> (cùng DbContext / giao dịch của request); mẫu <c>ShiftRepository.Locks.cs</c>.
/// </summary>
public interface ITimeSystemRowLock
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền dòng <c>TimeSystem</c> của khách sạn đang làm việc. Tham số: <paramref name="timeout"/> — thời hạn chờ khoá (CF-31); <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> khi khách sạn có dòng (đã khoá), <c>false</c> khi chưa có dòng. Tác dụng phụ: giữ khoá tới hết giao dịch; quá hạn ⇒ <see cref="TimeSystemLockTimeoutException"/>.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có dòng hay không.</returns>
    Task<bool> LockSystemTimeExclusiveAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá CHIA SẺ mọi dòng <c>Room</c> của khách sạn đang làm việc tới hết giao dịch (R-11-02-36). Tham số: <paramref name="timeout"/> — thời hạn; <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: giữ khoá; quá hạn ⇒ <see cref="TimeSystemLockTimeoutException"/>.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task LockHotelRoomsSharedAsync(TimeSpan timeout, CancellationToken ct = default);
}
