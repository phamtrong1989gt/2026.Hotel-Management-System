namespace App.Modules.PMS.Application;

/// <summary>
/// Giá trị MẶC ĐỊNH của khách sạn do MÁY CHỦ đặt (K77 + ô trống của sáu cột NOT NULL có DEFAULT — R-02-01-13, 14, 16, 31) — MỘT chỗ duy nhất, khớp DDL <c>Hotel.sql</c> (DEFAULT) và PRD Hotel §5.4. Số liệu mức thuế phí do kế toán thuế xác nhận (OQ-M02-005 mở).
/// </summary>
public static class HotelDefaults
{
    /// <summary>CF-10 — số phòng tối đa mỗi đơn (DDL <c>DF_Hotel_MaxRoomsPerReservation</c>).</summary>
    public const int MaxRoomsPerReservation = 100;

    /// <summary>CF-11 — cỡ lô (DDL <c>DF_Hotel_BatchChunkSize</c>).</summary>
    public const int BatchChunkSize = 50;

    /// <summary>CF-12 — thời hạn mỗi kiểm tra, giây (DDL <c>DF_Hotel_GateCheckTimeoutSeconds</c>); cũng là giá trị HIỆU LỰC khi ô trống (R-02-01-19).</summary>
    public const int GateCheckTimeoutSeconds = 15;

    /// <summary>CF-15 — số giờ giữ tệp nhập khách (DDL <c>DF_Hotel_GuestImportFileRetentionHours</c>).</summary>
    public const int GuestImportFileRetentionHours = 24;

    /// <summary>CF-17 — phút đệm dọn phòng (DDL <c>DF_Hotel_CleaningBufferMinutes</c>).</summary>
    public const int CleaningBufferMinutes = 0;

    /// <summary>CF-27 — đặt lại buồng phòng khi chốt ngày: mặc định Bật (D93; DDL <c>DF_Hotel_ResetHousekeepingOnDayClose</c>).</summary>
    public const bool ResetHousekeepingOnDayClose = true;

    /// <summary>CF-31 — thời hạn cả lần chạy, giây; giá trị HIỆU LỰC khi ô trống (R-02-01-19).</summary>
    public const int GateRunTimeoutSeconds = 60;

    /// <summary>Phí dịch vụ mặc định K77 đặt (%) và mức ServiceCharge sao vào <c>TaxAndServiceCharge</c> (R-02-01-31).</summary>
    public const decimal ServiceChargePercentage = 5m;

    /// <summary>Thuế mặc định K77 đặt (%) (R-02-01-31).</summary>
    public const decimal DefaultTaxPercentage = 10m;

    /// <summary>Các mức Tax K77 sao vào <c>TaxAndServiceCharge</c> — 8 và 10 (R-02-01-31).</summary>
    public static readonly decimal[] TaxPercentages = [8m, 10m];

    /// <summary>Các mức thuế suất hợp lệ của <c>DefaultTaxRate</c> / <c>TaxAndServiceCharge.Percentage</c> loại Tax — 0, 5, 8, 10 (D92, R-02-01-46).</summary>
    public static readonly decimal[] AllowedTaxRates = [0m, 5m, 8m, 10m];
}
