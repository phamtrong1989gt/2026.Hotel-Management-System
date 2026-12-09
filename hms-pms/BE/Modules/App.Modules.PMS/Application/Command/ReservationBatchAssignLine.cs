namespace App.Modules.PMS.Application.Command;

/// <summary>Một dòng gợi ý xếp phòng được áp dụng (F-06-12 R-06-12-11 / 12): phòng-đơn → phòng (có thể đã sửa tay).</summary>
public class ReservationBatchAssignLine
{
    /// <summary>Phòng-đơn (Booked, chưa có phòng).</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Phòng gán.</summary>
    public int RoomId { get; set; }
}
