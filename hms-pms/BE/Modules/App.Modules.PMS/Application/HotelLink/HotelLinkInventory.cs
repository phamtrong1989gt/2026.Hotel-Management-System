namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Số phòng Hotel Link đang giữ của một loại. Ngày KHÔNG có trong danh sách khác với số 0.</summary>
public sealed class HotelLinkInventory
{
    public string? RoomId { get; set; }

    public List<HotelLinkAvailability>? Availabilities { get; set; }
}
