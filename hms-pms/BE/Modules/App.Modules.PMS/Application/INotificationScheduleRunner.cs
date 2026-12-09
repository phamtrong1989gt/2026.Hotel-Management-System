namespace App.Modules.PMS.Application;

/// <summary>Lượt chạy của bộ lập lịch cho KHÁCH SẠN ĐANG CHẠY (H1) — F-14-05 R-14-05-3, 4; cũng là thân của Chạy ngay (R-14-05-24).</summary>
public interface INotificationScheduleRunner
{
    /// <summary>Hàm làm gì: tới hạn quét chưa (bây giờ cách lần quét gần nhất ≥ ScanIntervalMinutes của khách sạn). Tham số: bây giờ, token huỷ. Trả về: tới hạn. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="now">Bây giờ (UTC+7).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tới hạn.</returns>
    Task<bool> IsDueAsync(DateTime now, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: quét bốn loại mốc (cập nhật NotificationScheduleState, phát EV-17 trong tiến trình); <paramref name="maintenance"/> = true thì chạy tiếp tự thử lại → dọn dòng đệm đã gộp quá 7 ngày → che hết hạn lưu Ở CUỐI (R-14-05-4).
    /// Tham số: có chạy phần bảo trì, token huỷ. Trả về: tổng ứng viên / EV-17 / lỗi. Tác dụng phụ: ghi trạng thái quét, nhật ký gửi (qua khung gửi), che địa chỉ.
    /// </summary>
    /// <param name="maintenance">Chạy phần bảo trì (job nền).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả quét.</returns>
    Task<NotificationScanResult> RunAsync(bool maintenance, CancellationToken ct = default);
}
