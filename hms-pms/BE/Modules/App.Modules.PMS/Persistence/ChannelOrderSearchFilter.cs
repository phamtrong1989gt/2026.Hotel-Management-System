using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>Bộ lọc danh sách đơn kênh. <see cref="Statuses"/> rỗng = mọi trạng thái trừ «Đã có bản mới hơn».</summary>
public sealed record ChannelOrderSearchFilter
{
    public string? Code { get; init; }

    public string? GuestName { get; init; }

    public string? SourceName { get; init; }

    public string? ReservationCode { get; init; }

    public DateTime? ArrivalFrom { get; init; }

    public DateTime? ArrivalTo { get; init; }

    public EChannelNotificationType? NotificationType { get; init; }
    /// <summary>Cột sắp đã kiểm (rỗng = thứ tự mặc định R-16-07-20).</summary>
    public string SortBy { get; init; } = string.Empty;

    public bool Ascending { get; init; }


    public IReadOnlyCollection<EChannelOrderStatus> Statuses { get; init; } = [];
}
