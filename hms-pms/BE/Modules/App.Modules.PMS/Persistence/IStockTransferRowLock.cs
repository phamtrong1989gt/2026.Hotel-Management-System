namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của giao dịch TX-28 (F-12-07 R-12-07-17) — tách thành giao diện riêng để test thay được. Hai hàm PHẢI gọi TRONG giao dịch đang mở, theo đúng thứ tự: <see cref="LockSystemDateAsync"/> TRƯỚC, <see cref="LockProductAsync"/> sau;
/// khoá giữ tới khi giao dịch commit / rollback. Chỉ chạm hàng của khách sạn đang làm việc (A-10). Cài đặt: <see cref="StockTransferRepository"/>.
/// </summary>
public interface IStockTransferRowLock
{
    /// <summary>
    /// Hàm làm gì: lấy khoá CHIA SẺ hàng <c>TimeSystem</c> của khách sạn (chặn Đóng ngày đổi ngày giữa chừng) và đọc ngày hệ thống dưới khoá. Tham số: <paramref name="timeout"/> — thời gian chờ khoá tối đa; <paramref name="ct"/> — token huỷ.
    /// Trả về: ngày hệ thống, hoặc <c>null</c> khi khách sạn chưa có dòng. Tác dụng phụ: giữ khoá tới hết giao dịch; chờ quá hạn ⇒ <see cref="StockTransferLockTimeoutException"/>.
    /// </summary>
    /// <param name="timeout">Thời gian chờ khoá tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc null.</returns>
    Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: lấy khoá ĐỘC QUYỀN hàng <c>Product</c> của khách sạn — các lệnh cùng sản phẩm ghi lần lượt. Tham số: <paramref name="productId"/> — sản phẩm; <paramref name="timeout"/> — thời gian chờ khoá tối đa; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> khi có hàng của khách sạn này (đã giữ khoá); <c>false</c> khi không có. Tác dụng phụ: giữ khoá tới hết giao dịch; không đổi dữ liệu; chờ quá hạn ⇒ <see cref="StockTransferLockTimeoutException"/>.
    /// </summary>
    /// <param name="productId">Sản phẩm cần khoá.</param>
    /// <param name="timeout">Thời gian chờ khoá tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có hàng hay không.</returns>
    Task<bool> LockProductAsync(int productId, TimeSpan timeout, CancellationToken ct = default);
}
