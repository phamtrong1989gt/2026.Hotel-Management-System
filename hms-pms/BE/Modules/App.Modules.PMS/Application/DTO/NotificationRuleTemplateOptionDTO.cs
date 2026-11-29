namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mẫu chọn được trong ô «Mẫu» của hộp quy tắc (R-14-02-6).</summary>
public class NotificationRuleTemplateOptionDTO
{
    /// <summary>Id mẫu.</summary>
    public int Id { get; set; }

    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đang hoạt động; false chỉ ở mẫu đang gắn của quy tắc đang sửa.</summary>
    public bool IsActive { get; set; }
}
