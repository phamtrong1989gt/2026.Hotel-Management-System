namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ô của hàng công suất (R-05-01-23): Giữ / Tổng từ VW-02, phần trăm một chữ số; Tổng 0 hoặc ngày trước D ⇒ Percent null («-»).</summary>
public class RoomPlanDayDTO
{
    /// <summary>Ngày (đêm) d.</summary>
    public DateTime Date { get; set; }

    /// <summary>Giữ(d) = tổng HeldRooms của các loại đã chọn.</summary>
    public int HeldRooms { get; set; }

    /// <summary>Tổng(d) = tổng TotalRooms.</summary>
    public int TotalRooms { get; set; }

    /// <summary>Giữ / Tổng × 100 (một chữ số; có thể > 100).</summary>
    public decimal? Percent { get; set; }

    /// <summary>Ngày d nhỏ hơn D.</summary>
    public bool IsPast { get; set; }
}
