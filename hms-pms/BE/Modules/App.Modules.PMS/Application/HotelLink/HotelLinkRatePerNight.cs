namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Giá một đêm.</summary>
public sealed class HotelLinkRatePerNight
{
    public DateOnly? Date { get; set; }

    public decimal? Rate { get; set; }
}
