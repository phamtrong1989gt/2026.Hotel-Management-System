namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của module khai báo lưu trú (#37, A-130): khoá ĐỘC QUYỀN hồ sơ trước so-sánh-rồi-ghi (R-07-03-17) và khoá CHIA SẺ khách trước khi đọc <c>IsAnonymized</c> lúc làm mới (TX-17, R-07-01-25).
/// Cài ở <c>StayDeclarationRepository.Locks.cs</c> bằng <c>RowLockExtensions.LockRowsAsync</c> của lõi (chỉ SQL Server, TRONG giao dịch đang mở; bộ lọc khách sạn áp lên trên). Đăng ký DI = CÙNG thể hiện repository.
/// </summary>
public interface IDeclarationRowLock
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền MỘT hồ sơ trong giao dịch đang mở. Tham số: mã hồ sơ; thời hạn chờ; token huỷ.
    /// Trả về: false khi chờ quá hạn (ERR-BUSY), true khi giữ được khoá hoặc không có hàng (người gọi đọc lại sẽ thấy không còn). Tác dụng phụ: giữ khoá tới hết giao dịch.
    /// </summary>
    /// <param name="stayDeclarationId">Mã hồ sơ.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giữ được khoá.</returns>
    Task<bool> LockDeclarationAsync(int stayDeclarationId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá CHIA SẺ các hàng khách theo mã TĂNG DẦN trong giao dịch đang mở (ẩn danh hoá / gộp khách chờ tới commit). Tham số: mã khách; thời hạn chờ; token huỷ.
    /// Trả về: false khi chờ quá hạn. Tác dụng phụ: giữ khoá tới hết giao dịch.
    /// </summary>
    /// <param name="customerIds">Mã khách.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giữ được khoá.</returns>
    Task<bool> LockCustomersSharedAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default);
}
