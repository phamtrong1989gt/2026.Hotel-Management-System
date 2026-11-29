namespace App.Modules.PMS.Application.DTO;

/// <summary>Một khách hạng cao của banner (R-06-01-18, R-06-05-15): họ tên, tên hạng, phòng-đơn; không chặn, không ảnh hưởng giá.</summary>
public class ReservationVipGuestDTO
{
    public int CustomerId { get; set; }
    public string? FullName { get; set; }
    public string? GuestClassName { get; set; }
    public int? ReservationRoomId { get; set; }
    public bool IsOrderer { get; set; }
}
