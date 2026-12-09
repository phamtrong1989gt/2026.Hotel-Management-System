namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM MÓC nhận sự kiện của module hoá đơn (DEV CHỐT 3 — CHỈ interface, chưa cài, chưa nối hộp sự kiện lõi A-55; backlog EInvoice):
/// EV-11 Mở lại ngày ⇒ đặt <c>NeedsRecheck</c> (R-09-01-41) · EV-24 khách ẩn danh hoá ⇒ che nháp (R-09-01-42) · EV-30 gộp khách ⇒ đổi <c>BuyerSourceId</c> (R-09-01-44). Phong bì thiếu mã ⇒ R-09-01-45. Xử lý lặp lại được theo <c>EventId</c>.
/// </summary>
public interface IEInvoiceEventHandler
{
    /// <summary>Hàm làm gì: EV-11 — đặt cờ Cần kiểm lại cho nháp có bill thuộc đơn hoàn tất đúng ngày <paramref name="reopenedDate"/>. Tham số: mã sự kiện, khách sạn, ngày. Trả về: số nháp đổi. Tác dụng phụ: ghi CSDL.</summary>
    /// <param name="eventId">Mã sự kiện.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="reopenedDate">Ngày được mở lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số nháp đổi.</returns>
    Task<int> HandleDayReopenedAsync(Guid eventId, int hotelId, DateOnly? reopenedDate, CancellationToken ct);

    /// <summary>Hàm làm gì: EV-24 — che người mua của nháp lấy khách làm người mua. Tham số: mã sự kiện, khách sạn, mã khách. Trả về: số nháp đổi. Tác dụng phụ: ghi CSDL.</summary>
    /// <param name="eventId">Mã sự kiện.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="customerId">Mã khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số nháp đổi.</returns>
    Task<int> HandleCustomerAnonymizedAsync(Guid eventId, int hotelId, int customerId, CancellationToken ct);

    /// <summary>Hàm làm gì: EV-30 — đổi mã khách bị gộp sang mã khách giữ ở nháp. Tham số: mã sự kiện, khách sạn, khách giữ, khách bị gộp. Trả về: số nháp đổi. Tác dụng phụ: ghi CSDL.</summary>
    /// <param name="eventId">Mã sự kiện.</param>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="keptCustomerId">Khách giữ.</param>
    /// <param name="mergedCustomerId">Khách bị gộp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số nháp đổi.</returns>
    Task<int> HandleCustomersMergedAsync(Guid eventId, int hotelId, int keptCustomerId, int mergedCustomerId, CancellationToken ct);
}
