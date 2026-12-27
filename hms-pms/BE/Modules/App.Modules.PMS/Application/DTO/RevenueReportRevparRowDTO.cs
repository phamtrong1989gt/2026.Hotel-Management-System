namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng RevPAR (F-15-03): theo ngày / tháng (R-15-03-14, 20, 23, 24, 28); hàng Tổng cùng kiểu.</summary>
public class RevenueReportRevparRowDTO
{
    /// <summary>Kỳ hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Ngày / ngày đầu tháng.</summary>
    public DateTime? Period { get; set; }

    /// <summary>Doanh thu phòng (null ⇒ «-»).</summary>
    public decimal? RoomRevenue { get; set; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — không vào Doanh thu phòng, ADR, RevPAR; vẫn nằm trong tổng doanh thu.</summary>
    public decimal NonLodgingRevenue { get; set; }

    /// <summary>Phòng-đêm khả dụng.</summary>
    public int AvailableNights { get; set; }

    /// <summary>RevPAR (null ⇒ «-»).</summary>
    public decimal? Revpar { get; set; }

    /// <summary>Phòng-đêm bán (tham chiếu).</summary>
    public int SoldNights { get; set; }

    /// <summary>Công suất % (tham chiếu).</summary>
    public decimal? OccupancyPercent { get; set; }

    /// <summary>ADR (tham chiếu).</summary>
    public decimal? Adr { get; set; }

    /// <summary>Giảm giá toàn đơn (không trừ vào RevPAR).</summary>
    public decimal Discount { get; set; }

    /// <summary>Tạm tính.</summary>
    public bool Provisional { get; set; }

    /// <summary>Có ngày đã mở lại chưa đóng lại.</summary>
    public bool Reopened { get; set; }
}
