using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng trống đúng loại và khoảng ngày (R-06-03-6): mã, tầng, khu vực, buồng phòng (chỉ đọc), nhãn «thông nhau».</summary>
public class ReservationEmptyRoomDTO
{
    public int RoomId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? FloorName { get; set; }
    public string? ZoneName { get; set; }
    public EHousekeepingStatus HousekeepingStatus { get; set; }
    public bool IsConnected { get; set; }
}
