namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả VW-19 (F-06-12 M06-F12-SUGGEST): danh sách gợi ý + phòng-đơn còn thiếu phòng. CHỈ ĐỌC, không giữ chỗ (R-06-12-3, -10).</summary>
public class ReservationRoomSuggestionDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Ngày hệ thống lúc tính.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Dòng gợi ý (theo mã phòng-đơn tăng dần).</summary>
    public List<ReservationRoomSuggestionRowDTO> Rows { get; set; } = [];

    /// <summary>Phòng-đơn còn thiếu phòng (không còn phòng trống đúng loại và khoảng ngày).</summary>
    public List<int> MissingReservationRoomIds { get; set; } = [];

    /// <summary>Thông điệp khi gợi ý rỗng («Không còn phòng trống đúng loại và khoảng ngày»).</summary>
    public string? Message { get; set; }
}
