namespace App.Modules.PMS.Application;

/// <summary>
/// Khoá CHUNG của mọi lệnh làm GIẢM số phòng bán (ngừng sử dụng / xoá / đổi loại phòng, ngừng loại phòng, khoá / gia hạn khoá phòng — ĐỀ BÀI «tồn phòng» 2026-12-26; F-02-05 R-02-05-10 / R-02-05-37, F-02-06 R-02-06-12 / R-02-06-13,
/// F-06-03 R-06-03-18 mục d): lấy cùng khoá tồn theo khách sạn mà lệnh Tạo đơn / Xếp phòng lấy (<c>PMS:ReservationAvailability:{hotelId}</c>) nên hai phía nối tiếp nhau, không đua nhau (đặt vượt trong im lặng).
/// </summary>
public interface IRoomStockLock
{
    /// <summary>
    /// Hàm làm gì: lấy khoá của lệnh làm giảm phòng bán, theo ĐÚNG thứ tự khoá của Đặt phòng (<c>IReservationRowLock</c>): ngày hệ thống (chia sẻ) → khoá Tồn của khách sạn → các hàng <c>Room</c> (độc quyền, Id tăng dần; danh sách rỗng ⇒ bỏ qua bước này).
    /// PHẢI gọi trong giao dịch đang mở, TRƯỚC khi đọc để kiểm; khoá giữ tới khi giao dịch kết thúc. Quá hạn chờ ⇒ <see cref="App.Modules.PMS.Persistence.ReservationLockTimeoutException"/> (nơi gọi đổi thành <c>ERR-BUSY</c>); giao dịch đã bị CSDL huỷ ⇒
    /// <see cref="App.Modules.PMS.Persistence.ReservationTransactionAbortedException"/>.
    /// </summary>
    /// <param name="roomIds">Các phòng của lệnh (rỗng khi lệnh chỉ cần khoá tồn — vd ngừng sử dụng loại phòng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống ĐỌC DƯỚI khoá chia sẻ (<c>null</c> khi khách sạn chưa có dòng ngày hệ thống) — nơi gọi đã đọc ngày hệ thống TRƯỚC giao dịch (vd Khoá phòng) so với giá trị này: Đóng ngày xong trong lúc chờ khoá ⇒ ngày đã đọc là ngày CŨ ⇒ không được ghi theo ngày cũ (xử như chờ khoá quá hạn). Nơi gọi không dùng ngày trong lần ghi (Phòng, Loại phòng) bỏ qua giá trị này.</returns>
    Task<DateTime?> LockAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}
