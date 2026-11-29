using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh thêm mẫu thông báo (R-14-01-2 … -13). KHÔNG có <c>HotelId</c> (máy chủ gán từ vai trò — R-14-01-1).</summary>
public class CreateNotificationTemplateCommand
{
    private string _code = string.Empty;
    private string _name = string.Empty;

    /// <summary>Mã — máy chủ bỏ khoảng trắng hai đầu và đổi chữ hoa trước khi kiểm (R-14-01-2).</summary>
    [Required(ErrorMessage = NotificationTemplateRules.CodeMessage)]
    [MaxLength(NotificationTemplateRules.CodeMaxLength, ErrorMessage = NotificationTemplateRules.CodeMessage)]
    public string Code
    {
        get => _code;
        set => _code = NotificationTemplateRules.NormalizeCode(value);
    }

    /// <summary>Tên — cắt khoảng trắng hai đầu (R-14-01-4).</summary>
    [Required(ErrorMessage = NotificationTemplateRules.NameRequiredMessage)]
    [MaxLength(NotificationTemplateRules.NameMaxLength, ErrorMessage = NotificationTemplateRules.NameLengthMessage)]
    public string Name
    {
        get => _name;
        set => _name = value?.Trim() ?? string.Empty;
    }

    /// <summary>Loại thông báo (R-14-01-5).</summary>
    [Required(ErrorMessage = "Loại thông báo không được để trống")]
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh (R-14-01-6).</summary>
    [Required(ErrorMessage = "Kênh không được để trống")]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Tiêu đề — bắt buộc khi Email / nội bộ, trống khi SMS (R-14-01-7).</summary>
    public string? Subject { get; set; }

    /// <summary>Nội dung (R-14-01-8).</summary>
    [Required(ErrorMessage = "Nội dung không được để trống")]
    public string BodyTemplate { get; set; } = string.Empty;

    /// <summary>Hoạt động; bỏ trống = true (R-14-01-13).</summary>
    public bool? IsActive { get; set; }

    /// <summary>Đã xác nhận cảnh báo thiếu <c>{{OptOutText}}</c> (R-14-01-12).</summary>
    public bool ConfirmMissingOptOut { get; set; }
}
