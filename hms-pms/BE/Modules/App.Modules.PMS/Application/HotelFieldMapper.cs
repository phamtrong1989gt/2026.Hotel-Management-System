using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ GHI các trường nghiệp vụ chung từ <see cref="HotelInput"/> lên entity <see cref="Hotel"/> (dùng cho cả Thêm và Sửa) — viết TAY thay vì ánh xạ Mapster để kiểm soát từng cột:
/// (1) sáu cột NOT NULL có DEFAULT mà ô trống ⇒ lưu MẶC ĐỊNH (R-02-01-13) — Mapster sẽ lặng lẽ gán 0 khi nguồn null; (2) KHÔNG bao giờ chạm <c>Id</c>, <c>DepartmentMappingId</c>, <c>Status</c>, <c>DefaultServiceCharge</c>/<c>DefaultTaxRate</c>,
/// <c>ChannelSyncEnabled</c>/<c>ChannelSyncChangedAt</c> (máy chủ / action riêng ghi — R-02-01-40) và cột kiểm toán; (3) mười ba tham số khác lưu NGUYÊN giá trị gửi lên (trống ⇒ NULL, «trống đọc là X» là việc của nơi đọc — R-02-01-15, 17…21, 23).
/// </summary>
public static class HotelFieldMapper
{
    /// <summary>
    /// Hàm làm gì: ghi các trường chung lên entity. Tham số: <paramref name="input"/> — trường đã chuẩn hoá; <paramref name="hotel"/> — entity đích (mới hoặc đang theo dõi). Trả về: không. Tác dụng phụ: đổi thuộc tính của <paramref name="hotel"/> (chưa lưu).
    /// </summary>
    /// <param name="input">Các trường chung đã chuẩn hoá.</param>
    /// <param name="hotel">Entity đích.</param>
    public static void Apply(HotelInput input, Hotel hotel)
    {
        hotel.Code = input.Code;
        hotel.Name = input.Name;
        hotel.TaxCode = input.TaxCode;
        hotel.Address = input.Address;
        hotel.Phone = input.Phone;
        hotel.Email = input.Email;
        hotel.Fax = input.Fax;
        hotel.CompanyName = input.CompanyName;
        hotel.CompanyReportTitle1 = input.CompanyReportTitle1;
        hotel.CompanyReportTitle2 = input.CompanyReportTitle2;
        hotel.Logo = input.Logo;
        hotel.SettingCheckInTime = input.SettingCheckInTime;
        hotel.SettingCheckOutTime = input.SettingCheckOutTime;
        hotel.MinutesBlock = input.MinutesBlock;

        // Sáu cột NOT NULL có DEFAULT: ô trống ⇒ lưu mặc định (R-02-01-13).
        hotel.MaxRoomsPerReservation = input.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation;
        hotel.BatchChunkSize = input.BatchChunkSize ?? HotelDefaults.BatchChunkSize;
        hotel.GateCheckTimeoutSeconds = input.GateCheckTimeoutSeconds ?? HotelDefaults.GateCheckTimeoutSeconds;
        hotel.GuestImportFileRetentionHours = input.GuestImportFileRetentionHours ?? HotelDefaults.GuestImportFileRetentionHours;
        hotel.CleaningBufferMinutes = input.CleaningBufferMinutes ?? HotelDefaults.CleaningBufferMinutes;
        hotel.ResetHousekeepingOnDayClose = input.ResetHousekeepingOnDayClose ?? HotelDefaults.ResetHousekeepingOnDayClose;

        // Các cột còn lại cho phép NULL: lưu đúng giá trị gửi lên (trống ⇒ NULL).
        hotel.OverbookingLimit = input.OverbookingLimit;
        hotel.CompensationRequiresComplaint = input.CompensationRequiresComplaint;
        hotel.ReopenDayWithinHours = input.ReopenDayWithinHours;
        hotel.GateRunTimeoutSeconds = input.GateRunTimeoutSeconds;
        hotel.DataScanMaxDays = input.DataScanMaxDays;
        hotel.CheckInUndoWithinMinutes = input.CheckInUndoWithinMinutes;
        hotel.BookingTerms = input.BookingTerms;
        hotel.ReservationRetentionYears = input.ReservationRetentionYears;
    }
}
