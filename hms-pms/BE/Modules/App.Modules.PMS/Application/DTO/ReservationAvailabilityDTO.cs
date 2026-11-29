namespace App.Modules.PMS.Application.DTO;

/// <summary>VW-02 dạng loại phòng (R-06-03-15): <see cref="Available"/> = Tồn của cả khoảng (nhỏ nhất theo đêm; có thể ÂM).</summary>
public class ReservationAvailabilityDTO
{
    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public int GuestNumber { get; set; }
    public int TotalRooms { get; set; }
    public int HeldRooms { get; set; }
    public int Available { get; set; }
}
