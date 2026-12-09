namespace App.Modules.PMS.Application;

/// <summary>Đọc lại đối tượng của một thông báo (đơn, phòng-đơn, khách) để dựng biến và kiểm còn hợp lệ (F-14-04 R-14-04-14, 33; F-14-05 R-14-05-16). Chỉ đọc, theo khách sạn đang chạy (H1).</summary>
public interface INotificationTargetReader
{
    /// <summary>Hàm làm gì: dựng giá trị biến từ đối tượng. Tham số: loại, đơn, phòng-đơn, khách, ngữ cảnh dựng, token huỷ. Trả về: biến → giá trị (thiếu thì không có khoá). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="trigger">Mã loại.</param>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="reservationRoomId">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <param name="renderContext">Ngữ cảnh dựng đã lưu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Giá trị biến.</returns>
    Task<Dictionary<string, string?>> ReadValuesAsync(string trigger, int? reservationId, int? reservationRoomId, int? customerId, string? renderContext, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: kiểm đối tượng còn hợp lệ tại thời điểm xử lý (R-14-04-33, R-14-05-16). Tham số: loại, đơn, phòng-đơn, khách, ngày mục tiêu, ngày hệ thống D (null = chưa có), bây giờ, token huỷ.
    /// Trả về: <c>null</c> khi còn hợp lệ, <c>DA_DOI_TRANG_THAI</c> hoặc <c>QUA_HAN</c>. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="trigger">Mã loại.</param>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="reservationRoomId">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <param name="targetDate">Ngày mục tiêu.</param>
    /// <param name="businessDate">Ngày hệ thống.</param>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Mã lý do hoặc null.</returns>
    Task<string?> CheckAsync(string trigger, int? reservationId, int? reservationRoomId, int? customerId, DateTime? targetDate, DateTime? businessDate, DateTime now, CancellationToken ct = default);
}
