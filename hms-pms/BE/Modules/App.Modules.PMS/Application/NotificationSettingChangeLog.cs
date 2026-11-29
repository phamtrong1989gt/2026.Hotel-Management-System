using System.Globalization;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng nhật ký của lệnh Lưu tham số gửi thông báo (R-14-03-32, A-67): MỘT dòng «tên ô: cũ → mới» cho MỖI tham số đổi. Chín tham số không phải dữ liệu cá nhân nên ghi nguyên giá trị.
/// </summary>
public static class NotificationSettingChangeLog
{
    /// <summary>Dòng duy nhất của lần Lưu đầu khi không tham số nào khác mặc định.</summary>
    public const string CreatedWithDefaults = "Tạo tham số gửi thông báo (giữ mặc định)";

    /// <summary>Chữ của công tắc khi bật.</summary>
    private const string On = "Bật";

    /// <summary>Chữ của công tắc khi tắt.</summary>
    private const string Off = "Tắt";

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của các tham số ĐỔI giữa hai bộ giá trị, theo thứ tự ô trên màn. Tham số: <paramref name="before"/> — giá trị cũ; <paramref name="after"/> — giá trị mới. Trả về: các dòng (rỗng khi không đổi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Giá trị cũ.</param>
    /// <param name="after">Giá trị mới.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Changed(NotificationSettingValues before, NotificationSettingValues after)
    {
        var lines = new List<string>();
        Add(lines, NotificationSettingRules.LabelGroupThreshold, Number(before.GroupThreshold), Number(after.GroupThreshold));
        Add(lines, NotificationSettingRules.LabelRetryCount, Number(before.RetryCount), Number(after.RetryCount));
        Add(lines, NotificationSettingRules.LabelRetryInterval, Number(before.RetryIntervalMinutes), Number(after.RetryIntervalMinutes));
        Add(lines, NotificationSettingRules.LabelRetryWindow, Number(before.RetryWindowHours), Number(after.RetryWindowHours));
        Add(lines, NotificationSettingRules.LabelBatchWaitRetryCount, Number(before.BatchWaitRetryCount), Number(after.BatchWaitRetryCount));
        Add(lines, NotificationSettingRules.LabelBatchWaitMinutes, Number(before.BatchWaitMinutes), Number(after.BatchWaitMinutes));
        Add(lines, NotificationSettingRules.LabelScanInterval, Number(before.ScanIntervalMinutes), Number(after.ScanIntervalMinutes));
        Add(lines, NotificationSettingRules.LabelAddressRetention, Number(before.AddressRetentionDays), Number(after.AddressRetentionDays));
        Add(lines, NotificationSettingRules.LabelSendChannelOrderNotices,
            ChangeLogText.FlagText(before.SendChannelOrderNotices, On, Off), ChangeLogText.FlagText(after.SendChannelOrderNotices, On, Off));
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của lần Lưu ĐẦU (tạo hàng): «cũ» là giá trị mặc định đang áp; không tham số nào khác mặc định ⇒ đúng MỘT dòng <see cref="CreatedWithDefaults"/>. Tham số: <paramref name="after"/> — giá trị vừa tạo. Trả về: các dòng (ít nhất một). Tác dụng phụ: không.
    /// </summary>
    /// <param name="after">Giá trị vừa tạo.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Created(NotificationSettingValues after)
    {
        var lines = Changed(NotificationSettingDefaults.Values, after);
        return lines.Count == 0 ? [CreatedWithDefaults] : lines;
    }

    /// <summary>Hàm làm gì: thêm dòng «nhãn: cũ → mới» khi hai chữ KHÁC nhau. Tham số: <paramref name="lines"/> — danh sách dòng; <paramref name="label"/> — nhãn ô; <paramref name="before"/>, <paramref name="after"/> — chữ cũ / mới. Trả về: không. Tác dụng phụ: thêm tối đa một dòng vào <paramref name="lines"/>.</summary>
    /// <param name="lines">Danh sách dòng.</param>
    /// <param name="label">Nhãn ô.</param>
    /// <param name="before">Chữ cũ.</param>
    /// <param name="after">Chữ mới.</param>
    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }

    /// <summary>Hàm làm gì: in số nguyên theo văn hoá bất biến cho dòng nhật ký. Tham số: <paramref name="value"/> — số. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="value">Số.</param>
    /// <returns>Chuỗi.</returns>
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
