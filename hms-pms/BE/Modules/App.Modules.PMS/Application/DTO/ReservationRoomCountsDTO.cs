namespace App.Modules.PMS.Application.DTO;

/// <summary>Ô đếm đầu bảng Danh sách phòng + tổng số khách của đơn (R-06-01-13).</summary>
public class ReservationRoomCountsDTO
{
    public int Total { get; set; }
    public int Booked { get; set; }
    public int Checkin { get; set; }
    public int Checkout { get; set; }
    public int CancelOrNoShow { get; set; }
    public int Unassigned { get; set; }
    public int NoGuest { get; set; }
    public int Adults { get; set; }
    public int Childrens { get; set; }
    public int Babies { get; set; }
}
