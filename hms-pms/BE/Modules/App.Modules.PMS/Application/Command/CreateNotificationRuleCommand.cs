using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm quy tắc thông báo cho khách sạn đang mở. Ô chọn là kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>) nên thiếu trường không lặng lẽ nhận giá trị 0. KHÔNG có <c>HotelId</c> (R-14-02-1).
/// </summary>
public class CreateNotificationRuleCommand
{
    /// <summary>Loại thông báo (R-14-02-3).</summary>
    [Required(ErrorMessage = NotificationRuleRules.TriggerMessage)]
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh (R-14-02-4).</summary>
    [Required(ErrorMessage = NotificationRuleRules.ChannelRequiredMessage)]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mẫu được dùng (R-14-02-5).</summary>
    [Required(ErrorMessage = NotificationRuleRules.TemplateRequiredMessage)]
    public int? TemplateId { get; set; }

    /// <summary>Số nhắc trước — chỉ bốn loại mốc (R-14-02-7).</summary>
    public int? LeadOffset { get; set; }

    /// <summary>Giờ gửi HH:mm — chỉ hai loại bắt buộc (R-14-02-8).</summary>
    public string? SendAtTime { get; set; }

    /// <summary>Hoạt động; bỏ trống = true (R-14-02-10).</summary>
    public bool? IsActive { get; set; }

    /// <summary>Đã xác nhận các cảnh báo của R-14-02-9 và R-14-02-18.</summary>
    public bool ConfirmWarnings { get; set; }
}
