namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại phòng của bảng phòng trống đêm D+1 (R-15-10-12).</summary>
public class OperationsReportTomorrowRowDTO
{
    /// <summary>Id loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Phòng khả dụng.</summary>
    public int TotalRooms { get; set; }

    /// <summary>Phòng bị giữ.</summary>
    public int HeldRooms { get; set; }

    /// <summary>Phòng trống = max(0, Total − Held).</summary>
    public int FreeRooms { get; set; }

    /// <summary>Vượt N phòng (Held − Total khi > 0).</summary>
    public int Overbooked { get; set; }
}
