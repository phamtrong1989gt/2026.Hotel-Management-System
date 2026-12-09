namespace App.Modules.PMS.Application.DTO;

/// <summary>MỘT dòng gợi ý VW-19 (R-06-12-8): phòng-đơn → phòng gợi ý + nhãn «thông nhau». Không họ tên / số giấy tờ (F-06-12 «Phạm vi dữ liệu»).</summary>
public class ReservationRoomSuggestionRowDTO
{
    /// <summary>Phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Loại phòng của phòng-đơn.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Ngày giờ nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày giờ trả.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Phòng gợi ý.</summary>
    public int RoomId { get; set; }

    /// <summary>Mã phòng gợi ý.</summary>
    public string RoomCode { get; set; } = string.Empty;

    /// <summary>Được ghép thông nhau với phòng gợi ý của phòng-đơn cùng cặp (R-06-12-6).</summary>
    public bool IsConnected { get; set; }
}
