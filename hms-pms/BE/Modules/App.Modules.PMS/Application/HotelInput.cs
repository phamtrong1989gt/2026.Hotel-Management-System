using App.Modules.PMS.Application.Command;

namespace App.Modules.PMS.Application;

/// <summary>
/// Các trường CHUNG của lệnh Thêm và lệnh Sửa khách sạn sau khi CHUẨN HOÁ (bỏ khoảng trắng đầu / cuối; ô chữ chỉ có khoảng trắng ⇒ null; <c>BookingTerms</c> chỉ có khoảng trắng / xuống dòng ⇒ null nhưng GIỮ NGUYÊN xuống dòng của văn bản — R-02-01-22).
/// Một chỗ để luật kiểm (<see cref="HotelRules"/>), bộ ghi (<see cref="HotelFieldMapper"/>) dùng chung cho cả hai lệnh mà không nhân đôi. KHÔNG chứa cờ xác nhận / ngày hệ thống / mức mặc định (riêng từng lệnh).
/// </summary>
public sealed class HotelInput
{
    /// <summary>Mã (đã bỏ khoảng trắng).</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Tên (đã bỏ khoảng trắng).</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Mã số thuế.</summary>
    public string TaxCode { get; init; } = string.Empty;

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; init; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; init; }

    /// <summary>Email.</summary>
    public string? Email { get; init; }

    /// <summary>Fax.</summary>
    public string? Fax { get; init; }

    /// <summary>Tên công ty.</summary>
    public string? CompanyName { get; init; }

    /// <summary>Tiêu đề báo cáo dòng 1.</summary>
    public string? CompanyReportTitle1 { get; init; }

    /// <summary>Tiêu đề báo cáo dòng 2.</summary>
    public string? CompanyReportTitle2 { get; init; }

    /// <summary>Đường dẫn logo (cột cũ — giữ nguyên giá trị gửi lên).</summary>
    public string? Logo { get; init; }

    /// <summary>Ảnh logo nhúng đã chuẩn hoá (bỏ khoảng trắng / xuống dòng; trống ⇒ null) — chưa kiểm luật, xem <see cref="HotelLogoImageRules"/>.</summary>
    public string? LogoImage { get; init; }

    /// <summary>Giờ chuẩn nhận phòng.</summary>
    public string SettingCheckInTime { get; init; } = string.Empty;

    /// <summary>Giờ chuẩn trả phòng.</summary>
    public string SettingCheckOutTime { get; init; } = string.Empty;

    /// <summary>Phút ân hạn.</summary>
    public int MinutesBlock { get; init; }

    /// <summary>CF-10 (trống ⇒ mặc định).</summary>
    public int? MaxRoomsPerReservation { get; init; }

    /// <summary>CF-11 (trống ⇒ mặc định).</summary>
    public int? BatchChunkSize { get; init; }

    /// <summary>CF-12 (trống ⇒ mặc định).</summary>
    public int? GateCheckTimeoutSeconds { get; init; }

    /// <summary>CF-15 (trống ⇒ mặc định).</summary>
    public int? GuestImportFileRetentionHours { get; init; }

    /// <summary>CF-16 (trống = không giới hạn).</summary>
    public int? OverbookingLimit { get; init; }

    /// <summary>CF-17 (trống ⇒ mặc định).</summary>
    public int? CleaningBufferMinutes { get; init; }

    /// <summary>CF-27 (trống ⇒ mặc định Bật).</summary>
    public bool? ResetHousekeepingOnDayClose { get; init; }

    /// <summary>CF-29 (trống đọc là Tắt).</summary>
    public bool? CompensationRequiresComplaint { get; init; }

    /// <summary>CF-30 (trống = không giới hạn).</summary>
    public int? ReopenDayWithinHours { get; init; }

    /// <summary>CF-31 (trống đọc là 60).</summary>
    public int? GateRunTimeoutSeconds { get; init; }

    /// <summary>CF-32 (trống đọc là 31).</summary>
    public int? DataScanMaxDays { get; init; }

    /// <summary>CF-48 (trống đọc là 15).</summary>
    public int? CheckInUndoWithinMinutes { get; init; }

    /// <summary>CF-49 — văn bản điều khoản (giữ nguyên xuống dòng); null khi chỉ có khoảng trắng / xuống dòng.</summary>
    public string? BookingTerms { get; init; }

    /// <summary>CF-28 (trống đọc là 10).</summary>
    public int? ReservationRetentionYears { get; init; }

    /// <summary>GateCheckTimeoutSeconds HIỆU LỰC (trống tính 15) — R-02-01-19.</summary>
    public int EffectiveGateCheckTimeoutSeconds => GateCheckTimeoutSeconds ?? HotelDefaults.GateCheckTimeoutSeconds;

    /// <summary>GateRunTimeoutSeconds HIỆU LỰC (trống tính 60) — R-02-01-19.</summary>
    public int EffectiveGateRunTimeoutSeconds => GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds;

    /// <summary>Hàm làm gì: chuẩn hoá lệnh THÊM. Tham số: <paramref name="c"/> — lệnh. Trả về: các trường đã chuẩn hoá. Tác dụng phụ: không.</summary>
    /// <param name="c">Lệnh thêm khách sạn.</param>
    /// <returns>Các trường chung đã chuẩn hoá.</returns>
    public static HotelInput From(CreateHotelCommand c) => new()
    {
        Code = c.Code, Name = c.Name, TaxCode = c.TaxCode.Trim(),
        Address = Text(c.Address), Phone = Text(c.Phone), Email = Text(c.Email), Fax = Text(c.Fax),
        CompanyName = Text(c.CompanyName), CompanyReportTitle1 = Text(c.CompanyReportTitle1), CompanyReportTitle2 = Text(c.CompanyReportTitle2), Logo = Text(c.Logo), LogoImage = HotelLogoImageRules.Normalize(c.LogoImage),
        SettingCheckInTime = c.SettingCheckInTime, SettingCheckOutTime = c.SettingCheckOutTime, MinutesBlock = c.MinutesBlock,
        MaxRoomsPerReservation = c.MaxRoomsPerReservation, BatchChunkSize = c.BatchChunkSize, GateCheckTimeoutSeconds = c.GateCheckTimeoutSeconds,
        GuestImportFileRetentionHours = c.GuestImportFileRetentionHours, OverbookingLimit = c.OverbookingLimit, CleaningBufferMinutes = c.CleaningBufferMinutes,
        ResetHousekeepingOnDayClose = c.ResetHousekeepingOnDayClose, CompensationRequiresComplaint = c.CompensationRequiresComplaint,
        ReopenDayWithinHours = c.ReopenDayWithinHours, GateRunTimeoutSeconds = c.GateRunTimeoutSeconds, DataScanMaxDays = c.DataScanMaxDays,
        CheckInUndoWithinMinutes = c.CheckInUndoWithinMinutes, BookingTerms = Terms(c.BookingTerms), ReservationRetentionYears = c.ReservationRetentionYears,
    };

    /// <summary>
    /// Hàm làm gì: chuẩn hoá lệnh SỬA. Tham số: <paramref name="c"/> — lệnh (<c>MinutesBlock</c> đã được kiểm khác null ở dịch vụ trước khi gọi). Trả về: các trường đã chuẩn hoá. Tác dụng phụ: không.
    /// </summary>
    /// <param name="c">Lệnh sửa khách sạn.</param>
    /// <returns>Các trường chung đã chuẩn hoá.</returns>
    public static HotelInput From(EditHotelCommand c) => new()
    {
        Code = c.Code, Name = c.Name, TaxCode = c.TaxCode.Trim(),
        Address = Text(c.Address), Phone = Text(c.Phone), Email = Text(c.Email), Fax = Text(c.Fax),
        CompanyName = Text(c.CompanyName), CompanyReportTitle1 = Text(c.CompanyReportTitle1), CompanyReportTitle2 = Text(c.CompanyReportTitle2), Logo = Text(c.Logo), LogoImage = HotelLogoImageRules.Normalize(c.LogoImage),
        SettingCheckInTime = c.SettingCheckInTime, SettingCheckOutTime = c.SettingCheckOutTime, MinutesBlock = c.MinutesBlock ?? 0,
        MaxRoomsPerReservation = c.MaxRoomsPerReservation, BatchChunkSize = c.BatchChunkSize, GateCheckTimeoutSeconds = c.GateCheckTimeoutSeconds,
        GuestImportFileRetentionHours = c.GuestImportFileRetentionHours, OverbookingLimit = c.OverbookingLimit, CleaningBufferMinutes = c.CleaningBufferMinutes,
        ResetHousekeepingOnDayClose = c.ResetHousekeepingOnDayClose, CompensationRequiresComplaint = c.CompensationRequiresComplaint,
        ReopenDayWithinHours = c.ReopenDayWithinHours, GateRunTimeoutSeconds = c.GateRunTimeoutSeconds, DataScanMaxDays = c.DataScanMaxDays,
        CheckInUndoWithinMinutes = c.CheckInUndoWithinMinutes, BookingTerms = Terms(c.BookingTerms), ReservationRetentionYears = c.ReservationRetentionYears,
    };

    /// <summary>Ô chữ không bắt buộc: bỏ khoảng trắng đầu / cuối; chỉ có khoảng trắng ⇒ null (lưu NULL, không lưu chuỗi rỗng) [AI-PROPOSED: cùng quy ước «"" → NULL» của các module trước].</summary>
    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Điều khoản chung: chỉ có khoảng trắng / xuống dòng ⇒ null; ngược lại GIỮ NGUYÊN văn bản kể cả xuống dòng (R-02-01-22).</summary>
    private static string? Terms(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
