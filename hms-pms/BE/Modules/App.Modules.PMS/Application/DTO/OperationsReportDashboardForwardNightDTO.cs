namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một đêm của «Phòng đã đặt 14 đêm tới» (R-15-10-27): cộng mọi loại phòng đang Sử dụng; không phải dự báo công suất. Phòng trống và phòng vượt tính theo TỪNG LOẠI rồi mới cộng
/// (R-15-10-12: loại đặt vượt không bù cho loại khác) ⇒ cùng một đêm có thể vừa còn trống vừa vượt.
/// </summary>
public class OperationsReportDashboardForwardNightDTO
{
    /// <summary>Đêm (từ D+1 theo ngày hệ thống).</summary>
    public DateTime Date { get; set; }

    /// <summary>Phòng khả dụng (Σ TotalRooms của VW-02).</summary>
    public int TotalRooms { get; set; }

    /// <summary>Phòng bị giữ (Σ HeldRooms của VW-02; gồm giữ chỗ quá hạn); được lớn hơn <see cref="TotalRooms"/> (đặt vượt).</summary>
    public int HeldRooms { get; set; }

    /// <summary>Phòng còn trống = Σ theo loại phòng của max(0, TotalRooms − HeldRooms).</summary>
    public int FreeRooms { get; set; }

    /// <summary>Phòng vượt = Σ theo loại phòng của max(0, HeldRooms − TotalRooms).</summary>
    public int Overbooked { get; set; }
}
