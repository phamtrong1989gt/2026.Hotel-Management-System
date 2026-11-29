namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của giao dịch TX-14 (MOD-10 · F-10-01…04; R-10-01-18, R-10-02-32): cài trong <c>ShiftRepository</c> (một chỗ — DI trả CÙNG thể hiện). Thứ tự khoá cố định: (1) chia sẻ hàng <c>TimeSystem</c> của khách sạn
/// (để Mở / Đóng ca không xen vào Đóng ngày) → (2) độc quyền hàng <c>Shift</c> (một ca) hoặc mọi hàng <c>Shift</c> của khách sạn (Mở ca khi CF-44 bật). Gọi TRONG giao dịch đang mở; chờ quá hạn ⇒ <see cref="ShiftLockTimeoutException"/> (<c>ERR-BUSY</c>).
/// </summary>
public interface IShiftRowLock
{
    /// <summary>
    /// Hàm làm gì: lấy khoá CHIA SẺ hàng <c>TimeSystem</c> của khách sạn đang làm việc (giữ tới hết giao dịch). Không đọc ngày để so (ca độc lập ngày kinh doanh — R-10-01-4).
    /// Tham số: <paramref name="timeout"/> — thời hạn chờ (CF-31 + 5 giây); <paramref name="ct"/> — token huỷ. Trả về: <c>true</c> nếu có hàng <c>TimeSystem</c> (chưa có hàng thì không có gì để khoá, vẫn cho qua). Tác dụng phụ: khoá hàng; chờ quá hạn ⇒ ném.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có hàng <c>TimeSystem</c> để khoá hay không.</returns>
    Task<bool> LockSystemTimeSharedAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá ĐỘC QUYỀN một hàng <c>Shift</c> của khách sạn đang làm việc (chờ các giao dịch ghi / huỷ tiền đang giữ khoá chia sẻ — R-10-02-32).
    /// Tham số: <paramref name="shiftId"/> — mã ca; <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: <c>true</c> nếu hàng tồn tại ở khách sạn này. Tác dụng phụ: khoá hàng; chờ quá hạn ⇒ ném.
    /// </summary>
    /// <param name="shiftId">Mã ca.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hàng có tồn tại ở khách sạn này hay không.</returns>
    Task<bool> LockShiftAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá ĐỘC QUYỀN theo phạm vi mọi hàng <c>Shift</c> của khách sạn (Mở ca khi CF-44 bật — R-10-01-11: hai lệnh cùng lúc chỉ một lệnh qua).
    /// Tham số: <paramref name="timeout"/>; <paramref name="ct"/>. Trả về: không. Tác dụng phụ: khoá phạm vi; chờ quá hạn ⇒ ném.
    /// </summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockHotelShiftsAsync(TimeSpan timeout, CancellationToken ct = default);
}
