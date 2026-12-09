namespace App.Modules.PMS.Application.DTO;

/// <summary>Một kết quả của ô Tìm phòng (R-05-01-39, R-05-02-15) kèm vị trí để FE mở nhóm và cuộn tới phòng.</summary>
public class RoomPlanRoomHitDTO
{
    /// <summary>Phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Khu vực.</summary>
    public int ZoneId { get; set; }

    /// <summary>Tên khu vực.</summary>
    public string? ZoneName { get; set; }

    /// <summary>Tầng.</summary>
    public int FloorId { get; set; }

    /// <summary>Tên tầng.</summary>
    public string? FloorName { get; set; }

    /// <summary>Thuộc nhóm ngoài tập cho thuê còn đơn mở.</summary>
    public bool OutOfSet { get; set; }

    /// <summary>Trang (cỡ 50) chứa phòng trong nhóm tầng khi chưa áp hộp chọn.</summary>
    public int PageIndex { get; set; }
}
