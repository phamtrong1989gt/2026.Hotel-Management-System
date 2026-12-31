namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Giá của một dòng phòng.</summary>
public sealed class HotelLinkRoomRate
{
    public List<HotelLinkRatePerNight>? RatePerNights { get; set; }
}
