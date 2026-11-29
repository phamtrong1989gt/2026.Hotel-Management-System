using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dòng nhật ký của lệnh Lưu cấu hình khai báo (R-07-05-18 / 19, A-67): MỘT dòng «tên tham số: cũ → mới» cho MỖI tham số đổi. Bảy tham số không phải dữ liệu cá nhân nên ghi nguyên giá trị.
/// </summary>
public static class DeclarationSettingChangeLog
{
    /// <summary>Dòng duy nhất của lần Lưu đầu khi không tham số nào khác mặc định (R-07-05-19).</summary>
    public const string CreatedWithDefaults = "Tạo cấu hình khai báo lưu trú (giữ mặc định)";

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của các tham số ĐỔI giữa hai bộ giá trị, theo thứ tự ô trên màn. Tham số: <paramref name="before"/> — giá trị cũ; <paramref name="after"/> — giá trị mới. Trả về: các dòng (rỗng khi không đổi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Giá trị cũ.</param>
    /// <param name="after">Giá trị mới.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Changed(DeclarationSettingValues before, DeclarationSettingValues after)
    {
        var lines = new List<string>();
        Add(lines, "Giờ hạn khách Việt Nam trong ngày", Time(before.DomesticCutoffTime), Time(after.DomesticCutoffTime));
        Add(lines, "Giờ hạn sáng hôm sau", Time(before.DomesticNextDayDeadlineTime), Time(after.DomesticNextDayDeadlineTime));
        Add(lines, "Số giờ hạn khách nước ngoài", Number(before.ForeignDeadlineHours), Number(after.ForeignDeadlineHours));
        Add(lines, "Số giờ giữ file xuất", Number(before.ExportFileRetentionHours), Number(after.ExportFileRetentionHours));
        Add(lines, "Số năm lưu hồ sơ", Number(before.RecordRetentionYears), Number(after.RecordRetentionYears));
        Add(lines, "Ngưỡng tuổi không cần số giấy tờ", Number(before.NoIdAgeThreshold), Number(after.NoIdAgeThreshold));
        Add(lines, "Bộ chuyển đổi định dạng", DeclarationSettingFormats.DisplayName(before.FormatCode), DeclarationSettingFormats.DisplayName(after.FormatCode));
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: dòng nhật ký của lần Lưu ĐẦU (tạo hàng): «cũ» là giá trị mặc định; không tham số nào khác mặc định ⇒ đúng MỘT dòng <see cref="CreatedWithDefaults"/> (R-07-05-19). Tham số: <paramref name="after"/> — giá trị vừa tạo. Trả về: các dòng (ít nhất một). Tác dụng phụ: không.
    /// </summary>
    /// <param name="after">Giá trị vừa tạo.</param>
    /// <returns>Các dòng nhật ký.</returns>
    public static List<string> Created(DeclarationSettingValues after)
    {
        var lines = Changed(DeclarationSettingDefaults.Values, after);
        return lines.Count == 0 ? [CreatedWithDefaults] : lines;
    }

    private static void Add(List<string> lines, string label, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
            lines.Add($"{label}: {before} → {after}");
    }

    private static string Time(TimeOnly value) => ShiftDefinitionRules.FormatTime(value);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
