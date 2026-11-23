namespace App.Modules.PMS.Application.Command;

/// <summary>Tham số xem bảng sáu dòng / bỏ gán (query string): <see cref="HotelId"/> chỉ là LỰA CHỌN (A-88) — trống = khách sạn của vai trò; ngoài tập được phép ⇒ 403.</summary>
public class HotelServiceBindingBoardCommand
{
    /// <summary>Khách sạn đã chọn ở ô lọc (tuỳ chọn).</summary>
    public int? HotelId { get; set; }
}
