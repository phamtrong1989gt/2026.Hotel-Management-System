namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng nhật ký xử lý đơn kênh.</summary>
public class ChannelOrderEventDTO
{
    public DateTime CreatedDate { get; set; }

    public string Action { get; set; } = string.Empty;

    /// <summary>Tên đọc được của việc.</summary>
    public string ActionName { get; set; } = string.Empty;

    public string? Note { get; set; }

    public string? UserName { get; set; }
}
