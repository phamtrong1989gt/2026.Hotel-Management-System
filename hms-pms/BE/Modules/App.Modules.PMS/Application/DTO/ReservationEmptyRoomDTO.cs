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

    /// <summary>Loại phòng của phòng trống (dev 2026-12-03, review vệ tinh A — G3): hộp Đổi phòng hiện «Cách tính giá» CHỈ khi phòng mới khác loại phòng hiện tại (F-06-06 M2). Chỉ đọc.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Tên loại phòng của phòng trống (G3). Chỉ đọc.</summary>
    public string? RoomTypeName { get; set; }
}
