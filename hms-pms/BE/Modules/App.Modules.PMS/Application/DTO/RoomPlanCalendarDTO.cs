namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần theo ngày của Lịch phòng (GET GetCalendar): hàng công suất + khối Chưa gán phòng (R-05-01-21…24).</summary>
public class RoomPlanCalendarDTO
{
    /// <summary>Ngày hệ thống D.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Ngày đầu đã áp.</summary>
    public DateTime FromDate { get; set; }

    /// <summary>Khoảng xem đã áp.</summary>
    public int Days { get; set; }

    /// <summary>Hàng công suất.</summary>
    public List<RoomPlanDayDTO> Occupancy { get; set; } = [];

    /// <summary>Khối Chưa gán phòng.</summary>
    public List<RoomPlanUnassignedRowDTO> Unassigned { get; set; } = [];
}
