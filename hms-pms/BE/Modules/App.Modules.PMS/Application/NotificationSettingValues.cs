using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chín tham số gửi thông báo đã ở dạng chuẩn (số nguyên, công tắc) — đơn vị so «cũ → mới» của nhật ký (R-14-03-32) và giá trị đem ghi.
/// <c>ProviderTimeoutSeconds</c> KHÔNG thuộc bộ này nên không bao giờ bị đọc hay ghi (R-14-03-35).
/// </summary>
/// <param name="GroupThreshold">Ngưỡng gộp đơn đoàn.</param>
/// <param name="RetryCount">Số lần thử lại.</param>
/// <param name="RetryIntervalMinutes">Giãn cách thử lại (phút).</param>
/// <param name="RetryWindowHours">Tuổi tối đa của chuỗi thử lại (giờ).</param>
/// <param name="BatchWaitRetryCount">Số lần giao lại khi chờ gộp lô.</param>
/// <param name="BatchWaitMinutes">Giãn cách chờ gộp lô (phút).</param>
/// <param name="ScanIntervalMinutes">Chu kỳ quét (phút).</param>
/// <param name="AddressRetentionDays">Hạn lưu địa chỉ nhận (ngày).</param>
/// <param name="SendChannelOrderNotices">Gửi cả thông báo giao dịch cho đơn kênh bán.</param>
public sealed record NotificationSettingValues(
    int GroupThreshold,
    int RetryCount,
    int RetryIntervalMinutes,
    int RetryWindowHours,
    int BatchWaitRetryCount,
    int BatchWaitMinutes,
    int ScanIntervalMinutes,
    int AddressRetentionDays,
    bool SendChannelOrderNotices)
{
    /// <summary>Hàm làm gì: chín giá trị đang lưu của một hàng. Tham số: <paramref name="row"/> — hàng. Trả về: bộ giá trị. Tác dụng phụ: không.</summary>
    /// <param name="row">Hàng tham số.</param>
    /// <returns>Bộ giá trị.</returns>
    public static NotificationSettingValues From(NotificationHotelSetting row) => new(
        row.GroupThreshold, row.RetryCount, row.RetryIntervalMinutes, row.RetryWindowHours,
        row.BatchWaitRetryCount, row.BatchWaitMinutes, row.ScanIntervalMinutes, row.AddressRetentionDays, row.SendChannelOrderNotices);

    /// <summary>Hàm làm gì: chép chín giá trị vào hàng (KHÔNG đụng <c>HotelId</c>, <c>ProviderTimeoutSeconds</c> và cột kiểm toán). Tham số: <paramref name="row"/> — hàng đích. Trả về: không. Tác dụng phụ: sửa <paramref name="row"/>.</summary>
    /// <param name="row">Hàng đích.</param>
    public void ApplyTo(NotificationHotelSetting row)
    {
        row.GroupThreshold = GroupThreshold;
        row.RetryCount = RetryCount;
        row.RetryIntervalMinutes = RetryIntervalMinutes;
        row.RetryWindowHours = RetryWindowHours;
        row.BatchWaitRetryCount = BatchWaitRetryCount;
        row.BatchWaitMinutes = BatchWaitMinutes;
        row.ScanIntervalMinutes = ScanIntervalMinutes;
        row.AddressRetentionDays = AddressRetentionDays;
        row.SendChannelOrderNotices = SendChannelOrderNotices;
    }
}
