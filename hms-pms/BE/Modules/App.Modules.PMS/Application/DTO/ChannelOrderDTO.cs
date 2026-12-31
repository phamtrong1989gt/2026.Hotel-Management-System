using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng đơn kênh bán trên danh sách.</summary>
public class ChannelOrderDTO
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string? OtaReference { get; set; }

    public string? Source { get; set; }

    public string? GuestName { get; set; }

    public EChannelOrderStatus Status { get; set; }

    public EChannelNotificationType Type { get; set; }

    public string? ReasonCode { get; set; }

    /// <summary>Lý do ngắn cạnh chip trạng thái.</summary>
    public string? ReasonShort { get; set; }

    public string? ReasonMessage { get; set; }

    public DateTime ArrivalDate { get; set; }

    public DateTime DepartureDate { get; set; }

    public int RoomCount { get; set; }

    public string? RoomsText { get; set; }

    public decimal TotalAmount { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public int? ReservationId { get; set; }

    public string? ReservationCode { get; set; }

    public DateTime ReceivedAt { get; set; }

    public bool CanOverbook { get; set; }
}
