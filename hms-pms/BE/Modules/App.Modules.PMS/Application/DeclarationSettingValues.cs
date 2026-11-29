using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bảy tham số khai báo lưu trú đã ở dạng chuẩn (giờ <see cref="TimeOnly"/>, mã bộ chuyển đổi đã cắt khoảng trắng) — đơn vị so «cũ → mới» của nhật ký (R-07-05-18) và giá trị đem ghi.
/// </summary>
/// <param name="DomesticCutoffTime">Giờ hạn trong ngày của khách trong nước.</param>
/// <param name="DomesticNextDayDeadlineTime">Giờ hạn sáng hôm sau.</param>
/// <param name="ForeignDeadlineHours">Số giờ hạn của khách nước ngoài.</param>
/// <param name="ExportFileRetentionHours">Số giờ giữ file xuất.</param>
/// <param name="RecordRetentionYears">Số năm lưu hồ sơ.</param>
/// <param name="NoIdAgeThreshold">Ngưỡng tuổi không cần số giấy tờ.</param>
/// <param name="FormatCode">Mã bộ chuyển đổi; trống = bộ mặc định.</param>
public sealed record DeclarationSettingValues(
    TimeOnly DomesticCutoffTime,
    TimeOnly DomesticNextDayDeadlineTime,
    int ForeignDeadlineHours,
    int ExportFileRetentionHours,
    int RecordRetentionYears,
    int NoIdAgeThreshold,
    string? FormatCode)
{
    /// <summary>Hàm làm gì: bảy giá trị đang lưu của một hàng cấu hình. Tham số: <paramref name="row"/> — hàng. Trả về: bộ giá trị. Tác dụng phụ: không.</summary>
    /// <param name="row">Hàng cấu hình.</param>
    /// <returns>Bộ giá trị.</returns>
    public static DeclarationSettingValues From(StayDeclarationSetting row) => new(
        row.DomesticCutoffTime, row.DomesticNextDayDeadlineTime, row.ForeignDeadlineHours,
        row.ExportFileRetentionHours, row.RecordRetentionYears, row.NoIdAgeThreshold, row.FormatCode);

    /// <summary>Hàm làm gì: chép bảy giá trị vào hàng cấu hình (KHÔNG đụng <c>HotelId</c> và cột kiểm toán). Tham số: <paramref name="row"/> — hàng đích. Trả về: không. Tác dụng phụ: sửa <paramref name="row"/>.</summary>
    /// <param name="row">Hàng đích.</param>
    public void ApplyTo(StayDeclarationSetting row)
    {
        row.DomesticCutoffTime = DomesticCutoffTime;
        row.DomesticNextDayDeadlineTime = DomesticNextDayDeadlineTime;
        row.ForeignDeadlineHours = ForeignDeadlineHours;
        row.ExportFileRetentionHours = ExportFileRetentionHours;
        row.RecordRetentionYears = RecordRetentionYears;
        row.NoIdAgeThreshold = NoIdAgeThreshold;
        row.FormatCode = FormatCode;
    }
}
