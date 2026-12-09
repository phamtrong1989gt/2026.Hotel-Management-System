namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ô ngày của khối Chưa gán phòng (R-05-01-21, 22): «DayCount + HourCount g».</summary>
public class RoomPlanUnassignedCellDTO
{
    /// <summary>Ngày.</summary>
    public DateTime Date { get; set; }

    /// <summary>Phòng-đơn Booked thuê ngày chưa có RoomId giữ đêm này.</summary>
    public int DayCount { get; set; }

    /// <summary>Phòng-đơn Booked thuê giờ chưa có RoomId nhận ngày này.</summary>
    public int HourCount { get; set; }
}
