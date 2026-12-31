namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Dữ liệu của <c>pms/getRatePlans</c> (thực chất là danh sách loại phòng).</summary>
public sealed class HotelLinkRoomList
{
    public List<HotelLinkRoom>? Rooms { get; set; }
}
