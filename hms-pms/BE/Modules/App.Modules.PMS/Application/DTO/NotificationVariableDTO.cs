using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một biến được dùng ở một loại thông báo (chip chèn biến — R-14-01-9, R-14-01-11).</summary>
public class NotificationVariableDTO
{
    /// <summary>Tên biến, không kèm ngoặc.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nghĩa.</summary>
    public string Meaning { get; set; } = string.Empty;

    /// <summary>Kênh được dùng biến này (kênh cho phép của loại, thu hẹp theo giới hạn của biến).</summary>
    public List<ENotificationChannel> Channels { get; set; } = [];

    /// <summary>Chỉ dùng trong nội dung.</summary>
    public bool BodyOnly { get; set; }
}
