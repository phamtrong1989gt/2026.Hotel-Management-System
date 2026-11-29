using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Lưu cấu hình khai báo lưu trú của khách sạn đang mở (PUT Edit; F-07-05). KHÔNG mang <c>Id</c> / <c>HotelId</c>: mỗi khách sạn một hàng, khách sạn suy từ vai trò (A-83, R-07-05-2).
/// <para>[Rule] Bốn số khai <c>int?</c> + <c>[Required]</c> (bỏ trống không âm thầm thành 0 — 0 là giá trị hợp lệ của ngưỡng tuổi; lessons #13). Hai giờ là chuỗi «HH:mm» để máy chủ tự kiểm định dạng thay vì lỗi giải mã JSON.</para>
/// </summary>
public class EditDeclarationSettingCommand
{
    /// <summary>Giờ hạn trong ngày của khách trong nước «HH:mm» (R-07-05-4).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgTimeInvalid)]
    public string DomesticCutoffTime { get; set; } = string.Empty;

    /// <summary>Giờ hạn sáng hôm sau «HH:mm»; phải sớm hơn giờ hạn trong ngày (R-07-05-9).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgTimeInvalid)]
    public string DomesticNextDayDeadlineTime { get; set; } = string.Empty;

    /// <summary>Số giờ hạn của khách nước ngoài 1..72 (R-07-05-5).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgForeignHours)]
    [Range(DeclarationSettingRules.ForeignHoursMin, DeclarationSettingRules.ForeignHoursMax, ErrorMessage = DeclarationSettingRules.MsgForeignHours)]
    public int? ForeignDeadlineHours { get; set; }

    /// <summary>Số giờ giữ file xuất 1..24 (R-07-05-6).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgRetentionHours)]
    [Range(DeclarationSettingRules.RetentionHoursMin, DeclarationSettingRules.RetentionHoursMax, ErrorMessage = DeclarationSettingRules.MsgRetentionHours)]
    public int? ExportFileRetentionHours { get; set; }

    /// <summary>Số năm lưu hồ sơ 1..30 (R-07-05-7).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgRetentionYears)]
    [Range(DeclarationSettingRules.RetentionYearsMin, DeclarationSettingRules.RetentionYearsMax, ErrorMessage = DeclarationSettingRules.MsgRetentionYears)]
    public int? RecordRetentionYears { get; set; }

    /// <summary>Ngưỡng tuổi không cần số giấy tờ 0..18 (R-07-05-8).</summary>
    [Required(ErrorMessage = DeclarationSettingRules.MsgAgeThreshold)]
    [Range(DeclarationSettingRules.AgeThresholdMin, DeclarationSettingRules.AgeThresholdMax, ErrorMessage = DeclarationSettingRules.MsgAgeThreshold)]
    public int? NoIdAgeThreshold { get; set; }

    /// <summary>Mã bộ chuyển đổi định dạng đã cài; trống = bộ mặc định (R-07-05-10).</summary>
    [MaxLength(50, ErrorMessage = DeclarationSettingRules.MsgFormatInvalid)]
    public string? FormatCode { get; set; }

    /// <summary>Mã ý định thao tác do giao diện sinh một lần mỗi ý định, ≤ 64 ký tự (R-07-05-20, DC-08).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(CommandRequestGuard.RequestIdMaxLength, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId { get; set; } = string.Empty;
}
