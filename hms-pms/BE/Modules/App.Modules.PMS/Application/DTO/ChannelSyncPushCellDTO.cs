namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả một ô: <c>pushed</c> đã đẩy, <c>matched</c> đã khớp, <c>rejected</c> bị từ chối, <c>notSent</c> chưa gửi.</summary>
public class ChannelSyncPushCellDTO
{
    public int RoomTypeId { get; set; }

    public DateTime Date { get; set; }

    public string State { get; set; } = string.Empty;

    /// <summary>Số Hotel Link đang giữ SAU lượt này; trống = chưa biết.</summary>
    public int? Channel { get; set; }

    public string? Message { get; set; }
}
