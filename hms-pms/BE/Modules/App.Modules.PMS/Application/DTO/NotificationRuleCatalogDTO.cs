using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại thông báo cho hộp thêm / sửa quy tắc: kênh cho phép, luật số nhắc và giờ gửi (R-14-02-4, -7, -8). Dữ liệu cố định ở mã.</summary>
public class NotificationRuleCatalogDTO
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
    public List<ENotificationChannel> Channels { get; set; } = [];

    /// <summary>Đơn vị số nhắc; <c>None</c> ⇒ ô khoá và trống.</summary>
    public ENotificationLeadUnit LeadUnit { get; set; }

    /// <summary>Số nhắc nhỏ nhất.</summary>
    public int LeadMin { get; set; }

    /// <summary>Số nhắc lớn nhất.</summary>
    public int LeadMax { get; set; }

    /// <summary>Số nhắc điền sẵn khi chọn loại.</summary>
    public int? LeadDefault { get; set; }

    /// <summary>Bắt buộc giờ gửi.</summary>
    public bool SendAtRequired { get; set; }

    /// <summary>Giờ gửi điền sẵn (chỉ loại bắt buộc).</summary>
    public string? SendAtDefault { get; set; }
}
