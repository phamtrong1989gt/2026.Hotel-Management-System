using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Lưu tham số gửi thông báo của khách sạn đang mở (PUT Edit; F-14-03). KHÔNG mang <c>Id</c> / <c>HotelId</c>: mỗi khách sạn một hàng, khách sạn suy từ vai trò (A-83, R-14-03-1). KHÔNG có <c>ProviderTimeoutSeconds</c> (R-14-03-35).
/// <para>[Rule] Tám ô số nhận dạng CHỮ (JSON số hoặc chữ đều đọc được) để máy chủ trả đúng câu «để trống» / «phải là số nguyên» / «phải từ … đến …» kể cả khi gọi thẳng API (R-14-03-22, 23).
/// Công tắc <c>bool?</c> + <c>[Required]</c> (bỏ trường không âm thầm thành tắt). Hai cờ xác nhận để trống = CHƯA xác nhận (R-14-03-25, 26).</para>
/// </summary>
public class EditNotificationSettingCommand
{
    /// <summary>Ngưỡng gộp đơn đoàn 2..500.</summary>
    public string? GroupThreshold { get; set; }

    /// <summary>Số lần thử lại 0..10.</summary>
    public string? RetryCount { get; set; }

    /// <summary>Giãn cách thử lại 1..1440 phút.</summary>
    public string? RetryIntervalMinutes { get; set; }

    /// <summary>Tuổi tối đa của chuỗi thử lại 1..168 giờ.</summary>
    public string? RetryWindowHours { get; set; }

    /// <summary>Số lần giao lại khi chờ gộp lô 1..20.</summary>
    public string? BatchWaitRetryCount { get; set; }

    /// <summary>Giãn cách chờ gộp lô 1..60 phút.</summary>
    public string? BatchWaitMinutes { get; set; }

    /// <summary>Chu kỳ quét 5..60 phút.</summary>
    public string? ScanIntervalMinutes { get; set; }

    /// <summary>Hạn lưu địa chỉ nhận 90..3650 ngày.</summary>
    public string? AddressRetentionDays { get; set; }

    /// <summary>Gửi cả thông báo giao dịch cho đơn kênh bán (R-14-03-28).</summary>
    [Required(ErrorMessage = NotificationSettingRules.MsgSendChannelRequired)]
    public bool? SendChannelOrderNotices { get; set; }

    /// <summary>Đã xác nhận cảnh báo chu kỳ quét lớn so với số phút nhắc (R-14-03-25); không lưu.</summary>
    public bool? ConfirmScanInterval { get; set; }

    /// <summary>Đã xác nhận hạ hạn lưu địa chỉ nhận (R-14-03-26); không lưu.</summary>
    public bool? ConfirmAddressRetention { get; set; }
}
