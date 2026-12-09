namespace App.Modules.PMS.Application.DTO;

/// <summary>Danh mục ô lọc M1 / M7: mã lý do + loại cảnh báo (chuỗi mã).</summary>
public class NotificationLogCatalogDTO
{
    /// <summary>Mã lý do.</summary>
    public List<NotificationReasonOptionDTO> ReasonCodes { get; set; } = [];

    /// <summary>Sáu loại cảnh báo (R-14-06-3).</summary>
    public List<string> AlertTriggerCodes { get; set; } = [];
}
