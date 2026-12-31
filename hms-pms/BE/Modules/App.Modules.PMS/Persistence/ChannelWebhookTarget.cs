namespace App.Modules.PMS.Persistence;

/// <summary>Khách sạn mà một mã webhook trỏ tới.</summary>
public sealed class ChannelWebhookTarget
{
    public int HotelId { get; set; }

    public int DepartmentId { get; set; }

    /// <summary>Mã đọc từ CSDL — để so lại đúng hoa / thường (bảng mã SQL không phân biệt).</summary>
    public string WebhookKey { get; set; } = string.Empty;
}
