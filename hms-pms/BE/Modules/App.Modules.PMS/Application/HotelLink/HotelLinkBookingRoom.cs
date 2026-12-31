namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Một dòng phòng của đơn.</summary>
public sealed class HotelLinkBookingRoom
{
    public string? RoomId { get; set; }

    public string? RoomCode { get; set; }

    public string? RoomType { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? ExtraAdults { get; set; }

    public decimal? ExtraChildren { get; set; }

    public decimal? Adults { get; set; }

    public decimal? Children { get; set; }

    public decimal? Infants { get; set; }

    public decimal? Amount { get; set; }

    public string? BookingItemStatus { get; set; }

    public HotelLinkRoomRate? RoomRate { get; set; }
}
