namespace App.Modules.PMS.Application.DTO;

/// <summary>VW-02 dạng loại phòng (R-06-03-15): <see cref="Available"/> = Tồn của cả khoảng (nhỏ nhất theo đêm; có thể ÂM).</summary>
public class ReservationAvailabilityDTO
{
    public int RoomTypeId { get; set; }
    public string? RoomTypeName { get; set; }
    public int GuestNumber { get; set; }
    public int TotalRooms { get; set; }
    public int HeldRooms { get; set; }
    public int Available { get; set; }

    /// <summary>Loại «Không lưu trú» (R-02-04-22): hộp Đổi loại phòng chỉ liệt kê loại cùng kiểu (R-06-04-34). Do <c>GetByWindowAsync</c> (API GetAvailability) điền.</summary>
    public bool IsNonLodging { get; set; }

    /// <summary>Tồn TỪNG ĐÊM của khoảng [nhận, trả), đêm tăng dần (THÊM 2026-12-04 theo dev, decisions #102 mục 1 — tooltip cột «Còn trống»); <see cref="Available"/> = nhỏ nhất của danh sách này.</summary>
    public List<ReservationStockNightDTO> Nights { get; set; } = [];
}
