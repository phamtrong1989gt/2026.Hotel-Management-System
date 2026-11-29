using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Quy tắc thông báo trả cho giao diện (KHÔNG có <c>HotelId</c> — client không cần / không gửi).</summary>
public class NotificationRuleDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Loại thông báo; null ở dòng đăng ký loại mốc của module khác (R-14-02-16).</summary>
    public ENotificationTriggerCode? TriggerCode { get; set; }

    /// <summary>Chuỗi mã loại đang lưu (vd <c>EV-01</c>).</summary>
    public string TriggerCodeText { get; set; } = string.Empty;

    /// <summary>Kênh; null ở dòng đăng ký.</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Mẫu; null ở dòng đăng ký.</summary>
    public int? TemplateId { get; set; }

    /// <summary>Mã mẫu (dịch vụ gắn); null khi không có mẫu.</summary>
    public string? TemplateCode { get; set; }

    /// <summary>Tên mẫu (dịch vụ gắn).</summary>
    public string? TemplateName { get; set; }

    /// <summary>Mẫu đang hoạt động (dịch vụ gắn); false ⇒ nhãn «ngừng hoạt động» (R-14-02-6); null khi không có mẫu.</summary>
    public bool? TemplateIsActive { get; set; }

    /// <summary>Số nhắc trước.</summary>
    public int? LeadOffset { get; set; }

    /// <summary>Giờ gửi HH:mm.</summary>
    public string? SendAtTime { get; set; }

    /// <summary>Hoạt động.</summary>
    public bool IsActive { get; set; }

    /// <summary>Dòng đăng ký của module khác — chỉ đọc (R-14-02-16).</summary>
    public bool IsRegistered { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thông tin người tạo.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Thông tin người sửa.</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
