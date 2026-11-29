using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả CMD-09 — không dữ liệu cá nhân (lưu được vào <c>CommandRequest.ResultJson</c>).</summary>
public class CustomerConsentCommandResultDTO : ICommandRequestResult
{
    /// <summary>Khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Kênh.</summary>
    public ENotificationChannel Channel { get; set; }

    /// <summary>true = lệnh này đã đổi dữ liệu (kênh chưa bật hoặc nguồn còn trống).</summary>
    public bool Changed { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
