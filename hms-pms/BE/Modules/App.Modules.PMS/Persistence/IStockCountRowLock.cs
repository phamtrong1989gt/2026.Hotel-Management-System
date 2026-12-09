namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá ĐỘC QUYỀN hàng phiếu kiểm kê (#39 — R-12-04-25, 36; R-12-06-12) — tách thành giao diện riêng để test thay được. PHẢI gọi TRONG giao dịch đang mở, SAU khoá chia sẻ <c>TimeSystem</c>
/// (<see cref="IStockTransferRowLock.LockSystemDateAsync"/>) và TRƯỚC khoá <c>Product</c> (<see cref="IStockTransferRowLock.LockProductAsync"/>) — thứ tự khoá của MOD-12 (A-125). Khoá giữ tới hết giao dịch.
/// Chỉ chạm hàng của khách sạn đang làm việc (A-10). Cài đặt: <see cref="StockCountRepository"/> (cùng thể hiện repository — một DbContext / giao dịch với dịch vụ).
/// </summary>
public interface IStockCountRowLock
{
    /// <summary>
    /// Hàm làm gì: lấy khoá ĐỘC QUYỀN hàng <c>StockCount</c> có <paramref name="stockCountId"/> của khách sạn đang làm việc. Tham số: <paramref name="stockCountId"/> — số phiếu; <paramref name="timeout"/> — thời gian chờ khoá tối đa; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>true</c> khi có hàng của khách sạn này (đã giữ khoá); <c>false</c> khi không có (không còn / khách sạn khác). Tác dụng phụ: giữ khoá tới hết giao dịch; không đổi dữ liệu; chờ quá hạn ⇒ <see cref="StockTransferLockTimeoutException"/>.
    /// </summary>
    /// <param name="stockCountId">Số phiếu.</param>
    /// <param name="timeout">Thời gian chờ khoá tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có hàng hay không.</returns>
    Task<bool> LockStockCountAsync(int stockCountId, TimeSpan timeout, CancellationToken ct = default);
}
