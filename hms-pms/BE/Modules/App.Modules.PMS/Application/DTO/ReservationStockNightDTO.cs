namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Tồn MỘT đêm của một loại phòng, gắn vào <see cref="ReservationAvailabilityDTO.Nights"/> (ĐỔI 2026-12-04 theo dev, Reservation decisions #102 mục 1): nguồn cho tooltip
/// «số trống từng đêm» của cột «Còn trống» form Tạo đơn — đêm có <see cref="Available"/> nhỏ nhất là đêm «thắt cổ chai». <see cref="Available"/> có thể ÂM (dữ liệu đặt vượt cũ).
/// </summary>
public class ReservationStockNightDTO
{
    /// <summary>Đêm (00:00).</summary>
    public DateTime Night { get; set; }

    /// <summary>Phòng dùng được của loại trong đêm (đã trừ khoá phòng hiệu lực).</summary>
    public int TotalRooms { get; set; }

    /// <summary>Tồn = TotalRooms − phòng-đơn thuê ngày giữ đêm đó (VW-02).</summary>
    public int Available { get; set; }
}
