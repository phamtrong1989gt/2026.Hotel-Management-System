using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản chiếu cấu hình kết nối KHÔNG đọc khoá (chỉ biết đã có khoá hay chưa) — đường đọc của màn và của các luật.</summary>
public sealed record ChannelConnectionRow
{
    public string? PropertyCode { get; init; }

    public bool HasAuthKey { get; init; }

    public EChannelMode Mode { get; init; }

    public int? BookingStatusId { get; init; }

    public int? PartnerId { get; init; }

    public int? PaymentId { get; init; }

    public bool PushEnabled { get; init; }

    public int PushIntervalMinutes { get; init; }

    public int PushDays { get; init; }

    public bool PullEnabled { get; init; }

    public int PullIntervalMinutes { get; init; }

    public int PullLookbackDays { get; init; }

    public string WebhookKey { get; init; } = string.Empty;

    public DateTime CreatedDate { get; init; }

    public DateTime? UpdatedDate { get; init; }
}
