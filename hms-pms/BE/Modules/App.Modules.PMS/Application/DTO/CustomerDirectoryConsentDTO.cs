using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kênh đồng ý công bố qua VW-09 (R-03-04-7); kênh chưa có dòng trả <c>IsAllowed = false</c> (R-03-04-4).</summary>
public class CustomerDirectoryConsentDTO
{
    /// <summary>Kênh.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>Đồng ý.</summary>
    public bool IsAllowed { get; set; }

    /// <summary>Nguồn ghi nhận.</summary>
    public EConsentSource? ConsentSource { get; set; }
}
