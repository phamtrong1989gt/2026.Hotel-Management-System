namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng ADR (F-15-02): theo ngày / tháng (R-15-02-12, 15, 25, 27, 29); hàng Tổng cùng kiểu.</summary>
public class RevenueReportAdrRowDTO
{
    /// <summary>Kỳ (dd/MM/yyyy | MM/yyyy) hoặc «Tổng».</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Ngày / ngày đầu tháng.</summary>
    public DateTime? Period { get; set; }

    /// <summary>Tiền phòng theo ngày (ROOM_DAY).</summary>
    public decimal RoomDay { get; set; }

    /// <summary>Phụ phí đến sớm (EAL_IN).</summary>
    public decimal EarlyIn { get; set; }

    /// <summary>Phụ phí về muộn (EAL_OUT).</summary>
    public decimal LateOut { get; set; }

    /// <summary>Doanh thu phòng (null ⇒ «-» khi chưa cấu hình ROOM_DAY).</summary>
    public decimal? RoomRevenue { get; set; }

    /// <summary>Tiền phòng của loại phòng Không lưu trú (A-238) — không vào Doanh thu phòng, ADR, RevPAR; vẫn nằm trong tổng doanh thu.</summary>
    public decimal NonLodgingRevenue { get; set; }

    /// <summary>Phòng-đêm bán.</summary>
    public int SoldNights { get; set; }

    /// <summary>ADR (null ⇒ «-»).</summary>
    public decimal? Adr { get; set; }

    /// <summary>Doanh thu thuê giờ (ROOM_HOUR).</summary>
    public decimal HourRevenue { get; set; }

    /// <summary>Giảm giá toàn đơn.</summary>
    public decimal Discount { get; set; }

    /// <summary>Tạm tính.</summary>
    public bool Provisional { get; set; }

    /// <summary>Có ngày đã mở lại chưa đóng lại.</summary>
    public bool Reopened { get; set; }
}
