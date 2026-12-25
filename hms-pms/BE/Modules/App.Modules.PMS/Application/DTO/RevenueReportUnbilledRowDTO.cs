namespace App.Modules.PMS.Application.DTO;

/// <summary>Một bill của đơn hoàn tất chưa nằm trong hoá đơn còn hiệu lực (F-15-11, R-15-11-19…21). Không mang thông tin khách nhập tay hay người mua.</summary>
public class RevenueReportUnbilledRowDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Folio phòng-đơn; trống = Sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang.</summary>
    public int Page { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string? PartnerName { get; set; }

    /// <summary>Ngày hoàn tất đơn (R-15-11-20).</summary>
    public DateTime CompletedDate { get; set; }

    /// <summary>Mã phòng của Folio hoặc «Sổ quỹ chung».</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Số giao dịch doanh thu hiệu lực.</summary>
    public int TransactionCount { get; set; }

    /// <summary>Tổng doanh thu của bill.</summary>
    public decimal RevenueTotal { get; set; }
}
