namespace App.Modules.PMS.Application.DTO;

/// <summary>Bảy tham số khai báo lưu trú dạng trả cho giao diện (giờ là chuỗi «HH:mm») — dùng cho giá trị mặc định (R-07-05-11).</summary>
public class DeclarationSettingValuesDTO
{
    /// <summary>Giờ hạn trong ngày của khách trong nước «HH:mm».</summary>
    public string DomesticCutoffTime { get; set; } = string.Empty;

    /// <summary>Giờ hạn sáng hôm sau «HH:mm».</summary>
    public string DomesticNextDayDeadlineTime { get; set; } = string.Empty;

    /// <summary>Số giờ hạn của khách nước ngoài.</summary>
    public int ForeignDeadlineHours { get; set; }

    /// <summary>Số giờ giữ file xuất.</summary>
    public int ExportFileRetentionHours { get; set; }

    /// <summary>Số năm lưu hồ sơ.</summary>
    public int RecordRetentionYears { get; set; }

    /// <summary>Ngưỡng tuổi không cần số giấy tờ.</summary>
    public int NoIdAgeThreshold { get; set; }

    /// <summary>Mã bộ chuyển đổi định dạng; trống = bộ mặc định.</summary>
    public string? FormatCode { get; set; }
}
