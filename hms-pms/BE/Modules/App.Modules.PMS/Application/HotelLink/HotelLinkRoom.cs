namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Một loại phòng trên Hotel Link; mã ghép là <see cref="RoomId"/>.</summary>
public sealed class HotelLinkRoom
{
    public string? RoomId { get; set; }

    public string? RoomCode { get; set; }

    public string? Name { get; set; }
}
