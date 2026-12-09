namespace App.Modules.PMS.Application.DTO;

/// <summary>Một phòng-đơn của Khách đến / Khách đi (R-15-06-13…20).</summary>
public class OperationsReportArrivalRowDTO
{
    /// <summary>Id phòng-đơn.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Id đơn (Mở đơn).</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Phòng (Room.Code) hoặc «Chưa xếp».</summary>
    public string RoomCode { get; set; } = string.Empty;

    /// <summary>Loại phòng.</summary>
    public string RoomTypeName { get; set; } = string.Empty;

    /// <summary>Ngày nhận.</summary>
    public DateTime CheckInTime { get; set; }

    /// <summary>Ngày trả.</summary>
    public DateTime CheckOutTime { get; set; }

    /// <summary>Số đêm («-» khi thuê giờ).</summary>
    public int? Nights { get; set; }

    /// <summary>Hình thức thuê: 0 Ngày · 1 Giờ.</summary>
    public byte RentalType { get; set; }

    /// <summary>Trạng thái phòng-đơn.</summary>
    public byte Status { get; set; }

    /// <summary>Nhãn trạng thái theo thẻ (R-15-06-13).</summary>
    public string StatusLabel { get; set; } = string.Empty;

    /// <summary>Khách ở (≤ 3 tên rồi «và N khách khác»; «-» khi chưa gán).</summary>
    public string Guests { get; set; } = string.Empty;

    /// <summary>Số khách đã gán còn ở tại Ngày.</summary>
    public int GuestCount { get; set; }

    /// <summary>«dự kiến N» cho dòng Booked chưa gán khách (R-15-06-16).</summary>
    public int? ExpectedGuests { get; set; }

    /// <summary>Buồng phòng (chỉ Khách đến, dòng Chưa đến đã xếp phòng, Ngày = D — R-15-06-19).</summary>
    public string? Housekeeping { get; set; }

    /// <summary>Số dư Folio (chỉ Khách đi — VW-06).</summary>
    public decimal? FolioBalance { get; set; }

    /// <summary>Số bill khác 0 (chỉ Khách đi — VW-22).</summary>
    public int? NonZeroBills { get; set; }

    /// <summary>Tô nổi (Chưa đến, Chờ trả phòng, số dư ≠ 0).</summary>
    public bool Highlight { get; set; }
}
