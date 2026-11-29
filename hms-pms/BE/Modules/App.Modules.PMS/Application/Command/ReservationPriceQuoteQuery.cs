using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn giá tham khảo cho MỘT (loại phòng, nhóm nguồn khách) trong [ngày nhận, ngày trả) (R-06-02-9…11). Không ghi gì.</summary>
public class ReservationPriceQuoteQuery
{
    /// <summary>Loại phòng.</summary>
    public int RoomTypeId { get; set; }

    /// <summary>Nhóm nguồn khách (khoá tra giá).</summary>
    public int PartnerGroupId { get; set; }

    /// <summary>Hình thức thuê.</summary>
    public ERentalType? RentalType { get; set; }

    /// <summary>Ngày nhận.</summary>
    public DateTime? From { get; set; }

    /// <summary>Ngày trả.</summary>
    public DateTime? To { get; set; }
}
