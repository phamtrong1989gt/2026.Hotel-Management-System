namespace App.Modules.PMS.Application.DTO;

/// <summary>Chín tham số gửi thông báo ở dạng hiển thị (dùng cho giá trị hiện hành và giá trị mặc định). KHÔNG có thời gian chờ nhà cung cấp (R-14-03-35).</summary>
public class NotificationSettingValuesDTO
{
    /// <summary>Ngưỡng gộp đơn đoàn.</summary>
    public int GroupThreshold { get; set; }

    /// <summary>Số lần thử lại.</summary>
    public int RetryCount { get; set; }

    /// <summary>Giãn cách thử lại (phút).</summary>
    public int RetryIntervalMinutes { get; set; }

    /// <summary>Tuổi tối đa của chuỗi thử lại (giờ).</summary>
    public int RetryWindowHours { get; set; }

    /// <summary>Số lần giao lại khi chờ gộp lô.</summary>
    public int BatchWaitRetryCount { get; set; }

    /// <summary>Giãn cách chờ gộp lô (phút).</summary>
    public int BatchWaitMinutes { get; set; }

    /// <summary>Chu kỳ quét (phút).</summary>
    public int ScanIntervalMinutes { get; set; }

    /// <summary>Hạn lưu địa chỉ nhận (ngày).</summary>
    public int AddressRetentionDays { get; set; }

    /// <summary>Gửi cả thông báo giao dịch cho đơn kênh bán.</summary>
    public bool SendChannelOrderNotices { get; set; }
}
