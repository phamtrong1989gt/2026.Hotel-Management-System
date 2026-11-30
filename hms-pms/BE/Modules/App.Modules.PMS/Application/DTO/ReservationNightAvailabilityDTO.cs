namespace App.Modules.PMS.Application.DTO;

/// <summary>Tồn của MỘT loại phòng cho MỘT đêm (VW-02 dạng loại phòng, R-06-03-15): <see cref="Available"/> có thể ÂM; dùng để cộng dồn nhu cầu của nhiều dòng cùng loại khi tạo đơn.</summary>
public class ReservationNightAvailabilityDTO
{
    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public int GuestNumber { get; set; }
    public DateTime Night { get; set; }
    public int TotalRooms { get; set; }
    public int HeldRooms { get; set; }
    public int Available { get; set; }
}
