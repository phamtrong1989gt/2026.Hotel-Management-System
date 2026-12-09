using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Dòng lưới M1 (F-14-04 R-14-04-51) — KHÔNG DedupKey / RenderContext.</summary>
public class NotificationLogDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Giờ ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Mã loại.</summary>
    public string TriggerCode { get; set; } = string.Empty;

    /// <summary>Tên loại.</summary>
    public string? TriggerName { get; set; }

    /// <summary>Kênh.</summary>
    public ENotificationChannel? Channel { get; set; }

    /// <summary>Trạng thái.</summary>
    public ENotificationLogStatus Status { get; set; }

    /// <summary>Mã lý do.</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Tên lý do.</summary>
    public string? ReasonName { get; set; }

    /// <summary>Địa chỉ nhận (*** khi đã che).</summary>
    public string? RecipientAddress { get; set; }

    /// <summary>Đã che.</summary>
    public bool IsAddressMasked { get; set; }

    /// <summary>Mã đặt phòng (đọc từ đơn).</summary>
    public string? BookingReference { get; set; }

    /// <summary>Đơn.</summary>
    public int? ReservationId { get; set; }

    /// <summary>Lần gửi.</summary>
    public int AttemptNo { get; set; }

    /// <summary>Gửi lại bằng tay.</summary>
    public bool IsManualResend { get; set; }

    /// <summary>Giờ gửi.</summary>
    public DateTime? SentDate { get; set; }
}
