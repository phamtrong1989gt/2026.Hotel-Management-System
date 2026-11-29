namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT nơi giữ giá trị mặc định của tham số gửi thông báo (R-14-03-21: CF-13, CF-22, CF-26) — khớp <c>DEFAULT</c> của cột ở <c>sql-table/NotificationHotelSetting.sql</c>.
/// Module đọc tham số về sau (F-14-02 / 04 / 05) dùng đúng lớp này khi khách sạn chưa có hàng.
/// </summary>
public static class NotificationSettingDefaults
{
    /// <summary>Chín giá trị mặc định: gộp 5 · thử lại 3 lần cách 15 phút trong 24 giờ · chờ lô 5 lần cách 2 phút · quét 15 phút · lưu địa chỉ 3650 ngày · công tắc tắt.</summary>
    public static NotificationSettingValues Values { get; } = new(
        GroupThreshold: 5,
        RetryCount: 3,
        RetryIntervalMinutes: 15,
        RetryWindowHours: 24,
        BatchWaitRetryCount: 5,
        BatchWaitMinutes: 2,
        ScanIntervalMinutes: 15,
        AddressRetentionDays: 3650,
        SendChannelOrderNotices: false);
}
