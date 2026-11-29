using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kênh của hộp đồng ý; kênh chưa có dòng đọc là không đồng ý (R-03-04-4).</summary>
public class CustomerConsentDTO
{
    /// <summary>Kênh.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Tên kênh.</summary>
    public string ChannelName { get; set; } = string.Empty;

    /// <summary>Đồng ý.</summary>
    public bool IsAllowed { get; set; }

    /// <summary>Nguồn ghi nhận.</summary>
    public EConsentSource? ConsentSource { get; set; }

    /// <summary>Chữ của nguồn.</summary>
    public string? ConsentSourceName { get; set; }

    /// <summary>Người đổi gần nhất (người tạo khi chưa đổi; 0 = Hệ thống); trống khi chưa có dòng.</summary>
    public int? ChangedUser { get; set; }

    /// <summary>Tên người đổi gần nhất.</summary>
    public string? ChangedUserName { get; set; }

    /// <summary>Thời điểm đổi gần nhất (thời điểm tạo khi chưa đổi).</summary>
    public DateTime? ChangedDate { get; set; }

    /// <summary>true = chưa từng đổi (dòng mặc định hoặc chưa có dòng).</summary>
    public bool IsDefaultRow { get; set; }
}
