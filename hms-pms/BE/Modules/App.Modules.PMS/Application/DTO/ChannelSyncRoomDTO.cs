namespace App.Modules.PMS.Application.DTO;

public class ChannelSyncRoomDTO
{
    public int RoomTypeId { get; set; }

    public string RoomTypeName { get; set; } = string.Empty;

    public string ChannelName { get; set; } = string.Empty;

    /// <summary>Quỹ phòng.</summary>
    public int Total { get; set; }

    public int Reserve { get; set; }

    /// <summary>Loại đã ngừng dùng: chỉ đẩy 0.</summary>
    public bool Inactive { get; set; }

    public List<ChannelSyncCellDTO> Cells { get; set; } = [];
}
