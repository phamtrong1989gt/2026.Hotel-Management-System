using System.Globalization;
using App.Modules.PMS.Application.Command;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật giá trị của tham số gửi thông báo (F-14-03): khoảng từng ô (R-14-03-22, 23), kiểm chéo chặn (R-14-03-24), điều kiện và câu của hai cảnh báo (R-14-03-25, 26). Hàm thuần, không đọc cơ sở dữ liệu.
/// Nhãn ô ở đây dùng chung cho câu lỗi và nhật ký (khớp nhãn trên màn).
/// </summary>
public static class NotificationSettingRules
{
    /// <summary>Nhãn ô ngưỡng gộp.</summary>
    public const string LabelGroupThreshold = "Ngưỡng gộp đơn đoàn";

    /// <summary>Nhãn ô số lần thử lại.</summary>
    public const string LabelRetryCount = "Số lần thử lại";

    /// <summary>Nhãn ô giãn cách thử lại.</summary>
    public const string LabelRetryInterval = "Giãn cách thử lại (phút)";

    /// <summary>Nhãn ô tuổi tối đa của chuỗi thử lại.</summary>
    public const string LabelRetryWindow = "Tuổi tối đa của chuỗi thử lại (giờ)";

    /// <summary>Nhãn ô số lần giao lại khi chờ gộp lô.</summary>
    public const string LabelBatchWaitRetryCount = "Số lần giao lại khi chờ gộp lô";

    /// <summary>Nhãn ô giãn cách chờ gộp lô.</summary>
    public const string LabelBatchWaitMinutes = "Giãn cách chờ gộp lô (phút)";

    /// <summary>Nhãn ô chu kỳ quét.</summary>
    public const string LabelScanInterval = "Chu kỳ quét (phút)";

    /// <summary>Nhãn ô hạn lưu địa chỉ nhận.</summary>
    public const string LabelAddressRetention = "Hạn lưu địa chỉ nhận (ngày)";

    /// <summary>Nhãn công tắc đơn kênh bán.</summary>
    public const string LabelSendChannelOrderNotices = "Gửi cả thông báo giao dịch cho đơn kênh bán";

    /// <summary>Câu thiếu giá trị công tắc.</summary>
    public const string MsgSendChannelRequired = "Giá trị " + LabelSendChannelOrderNotices + " không được để trống";

    /// <summary>Câu kiểm chéo chặn (R-14-03-24).</summary>
    public const string MsgRetryWindowExceeded = "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại";

    /// <summary>Số dòng tối đa che mỗi lượt chạy (R-14-04-47) — chỉ dùng trong câu cảnh báo.</summary>
    public const int MaskBatchSize = 1000;

    /// <summary>
    /// Hàm làm gì: kiểm chín giá trị theo thứ tự ô trên màn, dừng ở lỗi đầu tiên (trống → không phải số nguyên → ngoài khoảng). Tham số: <paramref name="command"/> — lệnh; <paramref name="values"/> — nhận bộ giá trị khi hợp lệ.
    /// Trả về: lỗi (ô + câu) hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh Lưu.</param>
    /// <param name="values">Bộ giá trị khi hợp lệ.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static NotificationSettingInputError? Validate(EditNotificationSettingCommand command, out NotificationSettingValues values)
    {
        values = NotificationSettingDefaults.Values;
        NotificationSettingInputError? error = null;

        var group = Read(ref error, nameof(command.GroupThreshold), LabelGroupThreshold, command.GroupThreshold, 2, 500);
        var retry = Read(ref error, nameof(command.RetryCount), LabelRetryCount, command.RetryCount, 0, 10);
        var interval = Read(ref error, nameof(command.RetryIntervalMinutes), LabelRetryInterval, command.RetryIntervalMinutes, 1, 1440);
        var window = Read(ref error, nameof(command.RetryWindowHours), LabelRetryWindow, command.RetryWindowHours, 1, 168);
        var batchRetry = Read(ref error, nameof(command.BatchWaitRetryCount), LabelBatchWaitRetryCount, command.BatchWaitRetryCount, 1, 20);
        var batchMinutes = Read(ref error, nameof(command.BatchWaitMinutes), LabelBatchWaitMinutes, command.BatchWaitMinutes, 1, 60);
        var scan = Read(ref error, nameof(command.ScanIntervalMinutes), LabelScanInterval, command.ScanIntervalMinutes, 5, 60);
        var retention = Read(ref error, nameof(command.AddressRetentionDays), LabelAddressRetention, command.AddressRetentionDays, 90, 3650);
        if (command.SendChannelOrderNotices is null)
            error ??= new NotificationSettingInputError(nameof(command.SendChannelOrderNotices), MsgSendChannelRequired);

        if (error is not null)
            return error;

        values = new NotificationSettingValues(group, retry, interval, window, batchRetry, batchMinutes, scan, retention, command.SendChannelOrderNotices!.Value);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm chéo CHẶN lưu (R-14-03-24): số lần thử lại × (giãn cách + chu kỳ quét) vượt tuổi tối đa của chuỗi. Tham số: <paramref name="values"/> — giá trị đã hợp khoảng. Trả về: true = phải chặn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="values">Bộ giá trị.</param>
    /// <returns>Có vượt hay không.</returns>
    public static bool ExceedsRetryWindow(NotificationSettingValues values)
        => (long)values.RetryCount * (values.RetryIntervalMinutes + values.ScanIntervalMinutes) > values.RetryWindowHours * 60L;

    /// <summary>
    /// Hàm làm gì: điều kiện cảnh báo chu kỳ quét (R-14-03-25): chu kỳ LỚN HƠN một nửa số phút nhắc. Tham số: <paramref name="scanMinutes"/> — chu kỳ quét; <paramref name="leadOffset"/> — số phút nhắc nhỏ nhất. Trả về: true = cần cảnh báo. Tác dụng phụ: không.
    /// </summary>
    /// <param name="scanMinutes">Chu kỳ quét.</param>
    /// <param name="leadOffset">Số phút nhắc.</param>
    /// <returns>Có cần cảnh báo.</returns>
    public static bool IsScanTooSlow(int scanMinutes, int leadOffset) => scanMinutes * 2L > leadOffset;

    /// <summary>Hàm làm gì: câu cảnh báo chu kỳ quét (R-14-03-25). Tham số: chu kỳ quét, số phút nhắc, tên loại quy tắc. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="scanMinutes">Chu kỳ quét.</param>
    /// <param name="leadOffset">Số phút nhắc nhỏ nhất.</param>
    /// <param name="triggerName">Tên loại của quy tắc.</param>
    /// <returns>Câu cảnh báo.</returns>
    public static string ScanWarning(int scanMinutes, int leadOffset, string triggerName)
        => $"Chu kỳ quét {Number(scanMinutes)} phút lớn hơn một nửa số phút nhắc {Number(leadOffset)} của quy tắc {triggerName}, nhắc có thể trễ hoặc bị bỏ lỡ";

    /// <summary>Hàm làm gì: câu xác nhận hạ hạn lưu địa chỉ nhận (R-14-03-26). Tham số: <paramref name="maskCount"/> — số dòng sẽ bị che. Trả về: câu. Tác dụng phụ: không.</summary>
    /// <param name="maskCount">Số dòng sẽ bị che.</param>
    /// <returns>Câu xác nhận.</returns>
    public static string RetentionWarning(int maskCount)
        => $"{Number(maskCount)} dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa {Number(MaskBatchSize)} dòng mỗi lượt chạy";

    /// <summary>
    /// Hàm làm gì: đọc MỘT ô số dạng chữ và kiểm trống → số nguyên → khoảng (R-14-03-22, 23). Tham số: <paramref name="error"/> — giữ lỗi ĐẦU TIÊN (đã có thì không đè); <paramref name="field"/> — tên trường; <paramref name="label"/> — nhãn ô; <paramref name="raw"/> — chữ nhận vào; <paramref name="min"/>, <paramref name="max"/> — khoảng.
    /// Trả về: số đọc được; <paramref name="min"/> khi lỗi (không dùng). Tác dụng phụ: gán <paramref name="error"/>.
    /// </summary>
    /// <param name="error">Lỗi đầu tiên.</param>
    /// <param name="field">Tên trường của lệnh.</param>
    /// <param name="label">Nhãn ô.</param>
    /// <param name="raw">Chữ nhận vào.</param>
    /// <param name="min">Nhỏ nhất.</param>
    /// <param name="max">Lớn nhất.</param>
    /// <returns>Số đọc được.</returns>
    private static int Read(ref NotificationSettingInputError? error, string field, string label, string? raw, int min, int max)
    {
        string? message = null;
        long value = 0;
        if (string.IsNullOrWhiteSpace(raw))
            message = $"Giá trị {label} không được để trống";
        else if (!long.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out value))
            message = $"Giá trị {label} phải là số nguyên";
        else if (value < min || value > max)
            message = $"Giá trị {label} phải từ {Number(min)} đến {Number(max)}";

        if (message is null)
            return (int)value;

        error ??= new NotificationSettingInputError(field, message);
        return min;
    }

    /// <summary>Hàm làm gì: in số nguyên theo văn hoá bất biến cho câu lỗi / cảnh báo. Tham số: <paramref name="value"/> — số. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
