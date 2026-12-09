namespace App.Modules.PMS.Application;

/// <summary>
/// CHỖ CẮM của F-07-06 (DEV CHỐT 3, A-120): phần MOD-07 của ẩn danh hoá khách (EV-24, K71) và gộp khách (EV-30, K72). CHƯA có cài đặt — nối khi module #20 Customer đợt 2 xong
/// (bên phát sự kiện ở Customer gọi qua interface này hoặc qua <c>IEventHandler&lt;…&gt;</c>), xem backlog. Quy tắc phải cài: F-07-06 R-07-06-3…15 (dọn bốn cột cá nhân, đặt <c>ErasureRequestedAt</c>,
/// xoá file tạm của lô chứa khách, đổi <c>CustomerId</c> sang khách giữ hoặc đặt hết hiệu lực khi trùng khoá, rồi làm mới phòng-đơn), chạy lặp an toàn theo <c>EventId</c> (chờ inbox của lõi, A-55).
/// </summary>
public interface IStayDeclarationPersonalDataHandler
{
    /// <summary>
    /// Hàm làm gì: xử lý khách bị ẩn danh hoá (EV-24) trong khách sạn <paramref name="hotelId"/>. Tham số: khách sạn của phong bì; mã khách; mã sự kiện (chống lặp); token huỷ.
    /// Trả về: tác vụ. Tác dụng phụ (khi cài): dọn hồ sơ chưa Đã khai báo / Đã khai báo hết thời hạn lưu, đặt <c>ErasureRequestedAt</c> cho hồ sơ Đã khai báo còn hạn, xoá file tạm, ghi lịch sử EV-24.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="customerId">Khách bị ẩn danh hoá.</param>
    /// <param name="eventId">Mã sự kiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task OnCustomerAnonymizedAsync(int hotelId, int customerId, string eventId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xử lý gộp khách (EV-30): hồ sơ của <paramref name="mergedCustomerId"/> chuyển sang <paramref name="keptCustomerId"/> hoặc hết hiệu lực khi phòng-đơn đã có hồ sơ của khách giữ.
    /// Tham số: khách sạn; khách giữ; khách bị gộp; mã sự kiện; token huỷ. Trả về: tác vụ. Tác dụng phụ (khi cài): sửa hồ sơ + lịch sử EV-30 + làm mới phòng-đơn.
    /// </summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="keptCustomerId">Khách giữ.</param>
    /// <param name="mergedCustomerId">Khách bị gộp.</param>
    /// <param name="eventId">Mã sự kiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task OnCustomersMergedAsync(int hotelId, int keptCustomerId, int mergedCustomerId, string eventId, CancellationToken ct = default);
}
