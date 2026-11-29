namespace App.Modules.PMS.Application.DTO;

/// <summary>Danh sách phòng trống của một phòng-đơn Booked; rỗng ⇒ <see cref="Message"/> «Không còn phòng trống đúng loại và khoảng ngày».</summary>
public class ReservationEmptyRoomsDTO
{
    public int ReservationRoomId { get; set; }
    public int? CurrentRoomId { get; set; }
    public List<ReservationEmptyRoomDTO> Rooms { get; set; } = [];
    public string? Message { get; set; }
}
