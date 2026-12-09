namespace App.Modules.PMS.Application.DTO;

/// <summary>Danh sách phòng trống của một phòng-đơn Booked; rỗng ⇒ <see cref="Message"/> «Không còn phòng trống đúng loại và khoảng ngày».</summary>
public class ReservationEmptyRoomsDTO
{
    public int ReservationRoomId { get; set; }
    public int? CurrentRoomId { get; set; }
    public List<ReservationEmptyRoomDTO> Rooms { get; set; } = [];
    public string? Message { get; set; }

    /// <summary>Tên loại phòng của phòng-đơn (dev 2026-12-03, review vệ tinh A — khối ngữ cảnh hộp Xếp phòng). Chỉ đọc.</summary>
    public string? RoomTypeName { get; set; }

    /// <summary>Tồn VW-02 của loại phòng cho [ngày nhận, ngày trả) của phòng-đơn (có thể ÂM = vượt) — G2, chỉ hộp Xếp phòng (GetEmptyRooms) điền; trống ở hộp Đổi phòng. Chỉ tham khảo.</summary>
    public int? Available { get; set; }
}
