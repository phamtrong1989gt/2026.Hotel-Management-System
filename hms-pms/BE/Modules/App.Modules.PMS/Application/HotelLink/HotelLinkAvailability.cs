namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Số phòng của một khoảng ngày.</summary>
public sealed class HotelLinkAvailability
{
    public HotelLinkDateRange? DateRange { get; set; }

    public decimal? Quantity { get; set; }
}
