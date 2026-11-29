using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của cấu hình khai báo lưu trú (F-07-05): miền bảy tham số, cặp giờ, mã bộ chuyển đổi và cách xếp khách vào ba loại. Không đọc / ghi CSDL.
/// </summary>
public static class DeclarationSettingRules
{
    /// <summary>Biên dưới / trên của số giờ hạn khách nước ngoài (R-07-05-5).</summary>
    public const int ForeignHoursMin = 1, ForeignHoursMax = 72;

    /// <summary>Biên của số giờ giữ file xuất (R-07-05-6).</summary>
    public const int RetentionHoursMin = 1, RetentionHoursMax = 24;

    /// <summary>Biên của số năm lưu hồ sơ (R-07-05-7).</summary>
    public const int RetentionYearsMin = 1, RetentionYearsMax = 30;

    /// <summary>Biên của ngưỡng tuổi không cần số giấy tờ (R-07-05-8).</summary>
    public const int AgeThresholdMin = 0, AgeThresholdMax = 18;

    /// <summary>Câu lỗi giờ trống / sai (R-07-05-4).</summary>
    public const string MsgTimeInvalid = "Giờ phải từ 00:00 đến 23:59.";

    /// <summary>Câu lỗi cặp giờ — nguyên văn F-07-05 (R-07-05-9).</summary>
    public const string MsgNextDayNotBeforeCutoff = "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày";

    /// <summary>Câu lỗi số giờ hạn khách nước ngoài (R-07-05-5).</summary>
    public const string MsgForeignHours = "Số giờ hạn khách nước ngoài phải từ 1 đến 72.";

    /// <summary>Câu lỗi số giờ giữ file (R-07-05-6).</summary>
    public const string MsgRetentionHours = "Số giờ giữ file xuất phải từ 1 đến 24.";

    /// <summary>Câu lỗi số năm lưu hồ sơ (R-07-05-7).</summary>
    public const string MsgRetentionYears = "Số năm lưu hồ sơ phải từ 1 đến 30.";

    /// <summary>Câu lỗi ngưỡng tuổi (R-07-05-8).</summary>
    public const string MsgAgeThreshold = "Ngưỡng tuổi phải từ 0 đến 18.";

    /// <summary>Câu lỗi mã bộ chuyển đổi ngoài danh sách đã cài (R-07-05-10).</summary>
    public const string MsgFormatInvalid = "Bộ chuyển đổi định dạng không hợp lệ.";

    /// <summary>
    /// Hàm làm gì: kiểm lệnh Lưu theo thứ tự miền từng tham số → cặp giờ → mã bộ chuyển đổi và dựng bộ giá trị chuẩn. Tham số: <paramref name="command"/> — lệnh; <paramref name="values"/> — bộ giá trị (chỉ có nghĩa khi không lỗi).
    /// Trả về: lỗi ĐẦU TIÊN hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh Lưu.</param>
    /// <param name="values">Bộ giá trị chuẩn.</param>
    /// <returns>Lỗi hoặc null.</returns>
    /// <remarks>[Rule] Giờ đọc bằng <see cref="ShiftDefinitionRules.TryParseTime"/> («HH:mm», không giây — CHECK giây bằng 0); giờ hôm sau BẰNG giờ trong ngày cũng bị từ chối (R-07-05-9).</remarks>
    public static DeclarationSettingInputError? Validate(EditDeclarationSettingCommand command, out DeclarationSettingValues values)
    {
        values = DeclarationSettingDefaults.Values;
        if (!ShiftDefinitionRules.TryParseTime(command.DomesticCutoffTime, out var cutoff))
            return new(nameof(command.DomesticCutoffTime), MsgTimeInvalid);
        if (!ShiftDefinitionRules.TryParseTime(command.DomesticNextDayDeadlineTime, out var nextDay))
            return new(nameof(command.DomesticNextDayDeadlineTime), MsgTimeInvalid);
        if (command.ForeignDeadlineHours is not { } foreignHours || foreignHours is < ForeignHoursMin or > ForeignHoursMax)
            return new(nameof(command.ForeignDeadlineHours), MsgForeignHours);
        if (command.ExportFileRetentionHours is not { } retentionHours || retentionHours is < RetentionHoursMin or > RetentionHoursMax)
            return new(nameof(command.ExportFileRetentionHours), MsgRetentionHours);
        if (command.RecordRetentionYears is not { } years || years is < RetentionYearsMin or > RetentionYearsMax)
            return new(nameof(command.RecordRetentionYears), MsgRetentionYears);
        if (command.NoIdAgeThreshold is not { } age || age is < AgeThresholdMin or > AgeThresholdMax)
            return new(nameof(command.NoIdAgeThreshold), MsgAgeThreshold);
        if (nextDay >= cutoff)
            return new(nameof(command.DomesticNextDayDeadlineTime), MsgNextDayNotBeforeCutoff);

        var format = DeclarationSettingFormats.Normalize(command.FormatCode);
        if (!DeclarationSettingFormats.IsInstalled(format))
            return new(nameof(command.FormatCode), MsgFormatInvalid);

        values = new DeclarationSettingValues(cutoff, nextDay, foreignHours, retentionHours, years, age, format);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: xếp số khách theo quốc tịch vào ba loại (R-07-05-16): quốc tịch nội tệ ⇒ Việt Nam; quốc tịch khác ⇒ nước ngoài; trống hoặc không tra được ⇒ chưa xác định.
    /// Tham số: <paramref name="counts"/> — số khách theo quốc tịch; <paramref name="isMainCurrency"/> — «Id quốc tịch → cờ nội tệ» của các quốc tịch tra được (kể cả ngừng dùng).
    /// Trả về: ba số (Việt Nam, nước ngoài, chưa xác định). Tác dụng phụ: không.
    /// </summary>
    /// <param name="counts">Số khách theo quốc tịch.</param>
    /// <param name="isMainCurrency">Cờ nội tệ theo Id quốc tịch.</param>
    /// <returns>Ba số khách.</returns>
    public static (int Vietnam, int Foreign, int Unknown) ClassifyGuests(IEnumerable<StayGuestNationalityCount> counts, IReadOnlyDictionary<int, bool> isMainCurrency)
    {
        int vietnam = 0, foreign = 0, unknown = 0;
        foreach (var row in counts)
        {
            if (row.NationalityId is not { } id || !isMainCurrency.TryGetValue(id, out var domestic))
                unknown += row.GuestCount;
            else if (domestic)
                vietnam += row.GuestCount;
            else
                foreign += row.GuestCount;
        }
        return (vietnam, foreign, unknown);
    }
}
