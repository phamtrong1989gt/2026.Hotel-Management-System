namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đêm hiệu lực của lược đồ giá (R-06-01-16): ngày 00:00 và giá chốt.</summary>
public class ReservationRoomPriceDTO
{
    public DateTime Date { get; set; }
    public decimal Price { get; set; }
    public bool? IsNET { get; set; }
}
