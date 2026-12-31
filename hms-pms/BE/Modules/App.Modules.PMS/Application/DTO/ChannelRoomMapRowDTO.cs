namespace App.Modules.PMS.Application.DTO;

/// <summary>Một loại phòng của bảng ghép.</summary>
public class ChannelRoomMapRowDTO
{
    public int RoomTypeId { get; set; }

    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Quỹ phòng: phòng cho thuê đang Sử dụng.</summary>
    public int RoomCount { get; set; }

    /// <summary>Trống = không đồng bộ.</summary>
    public string? ChannelRoomCode { get; set; }

    public string? ChannelRoomName { get; set; }

    public int ReserveRooms { get; set; }
}
