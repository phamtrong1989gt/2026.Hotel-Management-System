namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đơn khi bật Gom theo đơn (R-15-06-23).</summary>
public class OperationsReportArrivalGroupRowDTO
{
    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Số phòng-đơn khớp.</summary>
    public int RoomCount { get; set; }

    /// <summary>Số khách khác nhau của các phòng-đơn khớp.</summary>
    public int GuestCount { get; set; }

    /// <summary>Ngày nhận sớm nhất (Khách đến) hoặc ngày trả muộn nhất (Khách đi).</summary>
    public DateTime Date { get; set; }

    /// <summary>Trạng thái tổng hợp («Chưa đến 30; Đã nhận phòng 10»).</summary>
    public string StatusSummary { get; set; } = string.Empty;

    /// <summary>Σ số dư Folio của phòng-đơn khớp (Khách đi).</summary>
    public decimal? FolioBalance { get; set; }
}
