namespace App.Modules.PMS.Application.DTO;

/// <summary>Khối Danh sách khách hàng của một phòng-đơn (R-06-09-21/28): dòng chưa rời trước, dòng nhắc (chỉ báo), cảnh báo sức chứa mềm.</summary>
public class ReservationRoomGuestsDTO
{
    public int ReservationRoomId { get; set; }
    public List<ReservationGuestDTO> Guests { get; set; } = [];
    public string? Hint { get; set; }
    public string? CapacityWarning { get; set; }
    public bool CanWrite { get; set; }
}
