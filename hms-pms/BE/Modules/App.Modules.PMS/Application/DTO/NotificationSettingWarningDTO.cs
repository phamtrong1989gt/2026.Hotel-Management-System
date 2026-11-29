namespace App.Modules.PMS.Application.DTO;

/// <summary>Một cảnh báo của lệnh Lưu tham số gửi thông báo phải được người dùng xác nhận trước khi ghi (R-14-03-25, 26).</summary>
public class NotificationSettingWarningDTO
{
    /// <summary>Cảnh báo chu kỳ quét lớn so với số phút nhắc (xác nhận bằng <c>ConfirmScanInterval</c>).</summary>
    public const string CodeScanInterval = "SCAN_INTERVAL";

    /// <summary>Hạ hạn lưu địa chỉ nhận (xác nhận bằng <c>ConfirmAddressRetention</c>).</summary>
    public const string CodeAddressRetention = "ADDRESS_RETENTION";

    /// <summary>Mã cảnh báo.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Câu hiện cho người dùng.</summary>
    public string Message { get; set; } = string.Empty;
}
