namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối Danh sách khách hàng của một phòng-đơn (R-06-09-21/28): dòng chưa rời trước, dòng nhắc (chỉ báo), cảnh báo sức chứa mềm.</summary>
public class ReservationRoomGuestsDTO
{
    public int ReservationRoomId { get; set; }
    public List<ReservationGuestDTO> Guests { get; set; } = [];
    public string? Hint { get; set; }
    public string? CapacityWarning { get; set; }

    /// <summary>Sức chứa của loại phòng (<c>RoomType.GuestNumber</c>) — FE hộp chi tiết đọc số này thay vì bóc từ câu <see cref="CapacityWarning"/> (2026-12-03); null khi loại phòng không còn.</summary>
    public int? Capacity { get; set; }
    public bool CanWrite { get; set; }
}
