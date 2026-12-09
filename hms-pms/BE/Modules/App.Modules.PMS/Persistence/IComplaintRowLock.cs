using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của lệnh ghi khiếu nại (MOD-13, module #41; R-13-01-19, R-13-02-18, R-13-03-16): khoá ĐỘC QUYỀN một hàng <c>Complaint</c> rồi mới nạp lại và so-sánh-rồi-ghi. <c>Complaint</c> là khoá CUỐI của thứ tự khoá (sau
/// <c>TimeSystem</c> / <c>Reservation</c> của Folio khi ghi đền bù). PHẢI gọi TRONG giao dịch đang mở. Hiện thực: <see cref="ComplaintRepository"/> (CÙNG DbContext / giao dịch của dịch vụ).
/// </summary>
public interface IComplaintRowLock
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền hàng khiếu nại <paramref name="complaintId"/> (XLOCK, HOLDLOCK, ROWLOCK) qua bộ lọc khách sạn. Tham số: <paramref name="complaintId"/> — mã khiếu nại; <paramref name="timeout"/> — thời hạn chờ khoá; <paramref name="ct"/> — token huỷ.
    /// Trả về: true khi khoá được hàng; false khi không có hàng (không tồn tại / khách sạn khác). Tác dụng phụ: giữ khoá tới hết giao dịch; quá hạn ⇒ ném <see cref="ComplaintLockTimeoutException"/>.
    /// </summary>
    /// <param name="complaintId">Mã khiếu nại.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Có khoá được hàng hay không.</returns>
    Task<bool> LockComplaintAsync(int complaintId, TimeSpan timeout, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: khoá CHIA SẺ hàng loại khiếu nại <paramref name="categoryId"/> (HOLDLOCK, ROWLOCK — ngữ nghĩa SERIALIZABLE trên đúng hàng đó) qua bộ lọc khách sạn rồi trả bản đọc DƯỚI khoá (A-145, R-13-01-7).
    /// Khoá giữ tới khi giao dịch ghi khiếu nại commit: Xoá loại (Serializable, đếm khiếu nại rồi DELETE) / Sửa loại sang Ngừng phải chờ, nên khiếu nại không thể trỏ tới loại vừa bị xoá giữa lúc kiểm và lúc ghi.
    /// KHÔNG khoá TimeSystem / đơn / phòng-đơn (R-13-01-14 giữ nguyên). Tham số: <paramref name="categoryId"/> — mã loại; <paramref name="timeout"/> — thời hạn chờ khoá; <paramref name="ct"/> — token huỷ.
    /// Trả về: loại (đọc dưới khoá) hoặc null khi không có hàng (không tồn tại / khách sạn khác). Tác dụng phụ: giữ khoá tới hết giao dịch; quá hạn ⇒ ném <see cref="ComplaintLockTimeoutException"/>.
    /// </summary>
    /// <param name="categoryId">Mã loại khiếu nại.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại khiếu nại đọc dưới khoá, hoặc null.</returns>
    Task<ComplaintCategory?> LockCategoryAsync(int categoryId, TimeSpan timeout, CancellationToken ct = default);
}
