namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT nơi giữ giá trị mặc định của cấu hình khai báo lưu trú (R-07-05-3 / 11: CF-04, CF-25, CF-47) — khớp <c>DEFAULT</c> của cột ở <c>sql-table/StayDeclarationSetting.sql</c>; chờ pháp chế xác nhận (OQ-M07-002, OQ-M07-007).
/// Module đọc cấu hình về sau (F-07-01 / 02 / 04 / 06) dùng đúng lớp này khi khách sạn chưa có hàng.
/// </summary>
public static class DeclarationSettingDefaults
{
    /// <summary>Bảy giá trị mặc định: 23:00 · 08:00 · 12 giờ · 4 giờ · 10 năm · 12 tuổi · bộ chuyển đổi mặc định.</summary>
    public static DeclarationSettingValues Values { get; } = new(
        DomesticCutoffTime: new TimeOnly(23, 0),
        DomesticNextDayDeadlineTime: new TimeOnly(8, 0),
        ForeignDeadlineHours: 12,
        ExportFileRetentionHours: 4,
        RecordRetentionYears: 10,
        NoIdAgeThreshold: 12,
        FormatCode: null);
}
