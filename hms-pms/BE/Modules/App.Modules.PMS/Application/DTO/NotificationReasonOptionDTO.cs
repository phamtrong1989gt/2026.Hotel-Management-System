namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mã lý do cho ô lọc (chuỗi mã + tên).</summary>
public class NotificationReasonOptionDTO
{
    /// <summary>Mã.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên.</summary>
    public string Name { get; set; } = string.Empty;
}
