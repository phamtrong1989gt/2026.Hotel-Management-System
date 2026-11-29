namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả lệnh Lưu tham số gửi thông báo: <see cref="Item"/> = tham số sau khi ghi (chỉ khi Thành công); <see cref="Warnings"/> = cảnh báo cần xác nhận (khi chưa ghi).</summary>
public class NotificationSettingSaveResultDTO
{
    /// <summary>Đã ghi.</summary>
    public const string CodeOk = "OK";

    /// <summary>Chưa ghi: còn cảnh báo chưa xác nhận.</summary>
    public const string CodeConfirmRequired = "CONFIRM_REQUIRED";

    /// <summary>Chưa ghi: kiểm chéo thử lại (R-14-03-24).</summary>
    public const string CodeRetryWindowExceeded = "RETRY_WINDOW_EXCEEDED";

    /// <summary>«OK» · «CONFIRM_REQUIRED» · «RETRY_WINDOW_EXCEEDED».</summary>
    public string ResultCode { get; set; } = CodeOk;

    /// <summary>Tham số sau khi ghi; trống khi chưa ghi.</summary>
    public NotificationSettingDTO? Item { get; set; }

    /// <summary>MỌI cảnh báo đang áp cho bộ giá trị gửi lên (khi <see cref="ResultCode"/> là cần xác nhận).</summary>
    public List<NotificationSettingWarningDTO> Warnings { get; set; } = [];
}
