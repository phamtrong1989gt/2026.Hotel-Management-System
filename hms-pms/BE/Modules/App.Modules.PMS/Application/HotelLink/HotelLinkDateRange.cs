namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Khoảng ngày (tính cả hai đầu).</summary>
public sealed class HotelLinkDateRange
{
    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }
}
