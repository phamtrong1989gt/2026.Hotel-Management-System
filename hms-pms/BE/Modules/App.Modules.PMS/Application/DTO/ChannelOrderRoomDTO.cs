namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng phòng của đơn kênh và loại phòng PMS đã ghép.</summary>
public class ChannelOrderRoomDTO
{
    public string ChannelRoom { get; set; } = string.Empty;

    public string? RoomTypeName { get; set; }

    public int Quantity { get; set; }

    public int Adults { get; set; }

    public int Children { get; set; }

    public int Babies { get; set; }

    public decimal? Amount { get; set; }
}
