namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của giao dịch TX-12 (cập nhật buồng phòng — F-05-03 R-05-03-8, -10): khoá ĐỘC QUYỀN hàng <c>Room</c>, KHÔNG khoá <c>TimeSystem</c>. Tách giao diện riêng để test thay được (SQLite không khoá hàng).
/// PHẢI gọi trong giao dịch đang mở; quá hạn chờ ⇒ <see cref="HousekeepingLockTimeoutException"/> (dịch vụ đổi thành <c>ERR-BUSY</c>). Cài đặt: <c>BatchOperationRepository.Locks.cs</c> (cùng DbContext).
/// </summary>
public interface IHousekeepingRowLock
{
    /// <summary>
    /// Hàm làm gì: lấy khoá ĐỘC QUYỀN hàng phòng của khách sạn đang làm việc (bộ lọc khách sạn trung tâm áp lên trên). Tham số: <paramref name="roomId"/> — phòng; <paramref name="timeout"/> — thời hạn chờ (CF-31 + 5 giây);
    /// <paramref name="ct"/> — token huỷ. Trả về: <c>true</c> khi có hàng (đã giữ khoá tới hết giao dịch), <c>false</c> khi không có ở khách sạn này. Tác dụng phụ: giữ khoá; không đổi dữ liệu.
    /// </summary>
    /// <param name="roomId">Phòng cần khoá.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có hàng hay không.</returns>
    Task<bool> LockRoomAsync(int roomId, TimeSpan timeout, CancellationToken ct = default);
}
