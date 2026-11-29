using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại thông báo của danh mục cố định (R-14-01-5, R-14-01-6, R-14-01-9) cho hộp thêm / sửa và lưới.</summary>
public class NotificationTriggerCatalogDTO
{
    /// <summary>Loại thông báo.</summary>
    public ENotificationTriggerCode TriggerCode { get; set; }

    /// <summary>Chuỗi mã của SRS (vd <c>EV-01</c>).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên tiếng Việt.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhóm.</summary>
    public ENotificationTriggerGroup Group { get; set; }

    /// <summary>Tên nhóm.</summary>
    public string GroupName { get; set; } = string.Empty;

    /// <summary>Kênh cho phép.</summary>
    public List<NotificationChannelRuleDTO> Channels { get; set; } = [];

    /// <summary>Biến cho phép.</summary>
    public List<NotificationVariableDTO> Variables { get; set; } = [];
}
