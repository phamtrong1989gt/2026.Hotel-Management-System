namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của các giao dịch GHI TIỀN của Folio (TX-05 ghi · TX-07 huỷ; R-08-02-20, R-08-03-23, R-08-04-24): cài trong <c>TransactionRepository.Locks.cs</c> bằng <c>RowLockExtensions.LockRowsAsync</c> của lõi
/// (bộ lọc khách sạn áp lên trên nên hàng khách sạn khác không bao giờ bị khoá hay lộ). PHẢI gọi trong giao dịch đang mở; chờ quá hạn ⇒ ném <see cref="FolioLockTimeoutException"/> (dịch vụ đổi thành <c>ERR-BUSY</c>).
/// Thứ tự khoá cố định: <c>TimeSystem</c> (chia sẻ) → <c>Reservation</c> (chia sẻ / độc quyền) → <c>Shift</c> của người ghi (chia sẻ — Đóng ca lấy độc quyền nên chờ giao dịch tiền đang chạy, R-10-02-32) → giao dịch gốc theo <c>Id</c> tăng dần (độc quyền).
/// </summary>
public interface IFolioRowLock
{
    /// <summary>Khoá CHIA SẺ hàng ngày hệ thống của khách sạn và trả ngày (giữ tới hết giao dịch); chưa có dòng ⇒ null.</summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc null.</returns>
    Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá hàng đơn: <paramref name="exclusive"/> true = ĐỘC QUYỀN (Refund, Receivable, đền bù, giảm giá phần trăm — đổi số dư bill đang kiểm trần), false = chia sẻ; trả false khi đơn không còn ở khách sạn này.</summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="exclusive">Độc quyền hay chia sẻ.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được hàng không.</returns>
    Task<bool> LockReservationAsync(int reservationId, bool exclusive, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá CHIA SẺ hàng ca của người ghi (chặn Đóng ca xen vào); trả false khi ca không còn ở khách sạn này.</summary>
    /// <param name="shiftId">Id ca.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được hàng không.</returns>
    Task<bool> LockShiftSharedAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá ĐỘC QUYỀN các giao dịch gốc theo Id TĂNG DẦN (R-08-04-16); id không có ở khách sạn của request thì bỏ qua (kiểm tồn tại là việc của người gọi).</summary>
    /// <param name="transactionIds">Id giao dịch.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockTransactionsAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá ĐỘC QUYỀN dòng <c>FolioPageInfo</c> của bill (nếu đã có) để đọc – so <c>ExpectedUpdatedDate</c> – ghi KHÔNG bị người sau đè người trước (R-08-01-25); chưa có dòng thì không có gì để khoá (hai lệnh tạo lần đầu: chỉ mục duy nhất ⇒ ERR-STATE).</summary>
    /// <param name="reservationId">Id đơn.</param>
    /// <param name="folioReservationRoomId">Phòng-đơn của Folio; null = sổ quỹ chung.</param>
    /// <param name="page">Trang (bill).</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockPageInfoAsync(int reservationId, int? folioReservationRoomId, int page, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>Khoá ĐỘC QUYỀN dòng <c>FolioSetting</c> của khách sạn (nếu đã có) — cùng lý do với <see cref="LockPageInfoAsync"/> (R-08-10-13).</summary>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task LockSettingAsync(TimeSpan timeout, CancellationToken ct = default);
}
