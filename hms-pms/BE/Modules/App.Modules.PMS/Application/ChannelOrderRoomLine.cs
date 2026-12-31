namespace App.Modules.PMS.Application;

/// <summary>Một dòng phòng của đơn kênh: <see cref="Quantity"/> phòng cùng loại, người lớn / trẻ em TÍNH CHO MỘT PHÒNG, giá MỘT phòng theo đêm.</summary>
public sealed class ChannelOrderRoomLine
{
    public string RoomCode { get; set; } = string.Empty;

    public string? RoomName { get; set; }

    public int Quantity { get; set; }

    public int Adults { get; set; }

    public int Children { get; set; }

    public int Babies { get; set; }

    public decimal? Amount { get; set; }

    public List<ChannelOrderNight> Nights { get; set; } = [];
}
