using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh xem trước chữ đang nhập (R-14-01-18) — không đọc dữ liệu thật, không ghi.</summary>
public class PreviewNotificationTemplateCommand
{
    /// <summary>Loại thông báo.</summary>
    [Required(ErrorMessage = "Loại thông báo không được để trống")]
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Kênh.</summary>
    [Required(ErrorMessage = "Kênh không được để trống")]
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Tiêu đề đang nhập (kênh SMS bị bỏ qua).</summary>
    public string? Subject { get; set; }

    /// <summary>Nội dung đang nhập.</summary>
    [Required(ErrorMessage = "Nội dung không được để trống")]
    public string BodyTemplate { get; set; } = string.Empty;
}
