namespace App.Modules.PMS.Application.DTO;

/// <summary>Giá của một đêm khi tra VW-08 (R-06-02-9); <see cref="Price"/> null và <see cref="Reason"/> = THIEU_GIA khi thiếu.</summary>
public class ReservationPriceNightDTO
{
    public DateTime Date { get; set; }
    public decimal? Price { get; set; }
    public bool? IsNET { get; set; }
    public string? Reason { get; set; }
}
