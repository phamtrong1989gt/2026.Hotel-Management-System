namespace App.Modules.PMS.Application.DTO;

/// <summary>Trang M5 (F-14-05 R-14-05-1, 5, 20): ngày hệ thống, giờ hiện tại, bốn dòng loại mốc; chưa có ngày hệ thống ⇒ <see cref="CanRunNow"/> false + câu.</summary>
public class NotificationScheduleDTO
{
    /// <summary>Khách sạn đang mở.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn.</summary>
    public string? HotelName { get; set; }

    /// <summary>Ngày hệ thống.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Giờ hiện tại UTC+7.</summary>
    public DateTime ClockNow { get; set; }

    /// <summary>Chu kỳ quét của khách sạn.</summary>
    public int ScanIntervalMinutes { get; set; }

    /// <summary>Bật nút Chạy ngay.</summary>
    public bool CanRunNow { get; set; }

    /// <summary>Câu thông tin (vd «Khách sạn chưa có ngày hệ thống»).</summary>
    public string? Message { get; set; }

    /// <summary>Job quét tự động đã cấu hình tài khoản chạy (GAP G1); false ⇒ M5 hiện dải «Chưa cấu hình tài khoản chạy job…».</summary>
    public bool AutoScanConfigured { get; set; }

    /// <summary>Câu cảnh báo khi job chưa cấu hình (null khi đã cấu hình).</summary>
    public string? AutoScanMessage { get; set; }

    /// <summary>Bốn loại mốc.</summary>
    public List<NotificationScheduleRowDTO> Rows { get; set; } = [];
}
