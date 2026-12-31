namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Một thông báo đơn của Hotel Link (mới / sửa / huỷ). Có dữ liệu cá nhân của khách: không ghi ra log.</summary>
public sealed class HotelLinkBooking
{
    public string? NotificationType { get; set; }

    public string? BookingId { get; set; }

    /// <summary>Mã đơn trên trang bán.</summary>
    public string? ExtBookingRef { get; set; }

    public HotelLinkBookingSource? BookingSource { get; set; }

    /// <summary>Mã trang bán (R-16-06-11).</summary>
    public string? BookingSourceCode { get; set; }

    /// <summary>Ghi chú của khách — dữ liệu cá nhân (R-16-07-11).</summary>
    public string? Comments { get; set; }

    public string? BookingStatus { get; set; }

    public string? BookingDate { get; set; }

    public HotelLinkGuest? Guests { get; set; }

    public List<HotelLinkBookingRoom>? Rooms { get; set; }

    public string? CurrencyISO { get; set; }

    public DateOnly? CheckIn { get; set; }

    public DateOnly? CheckOut { get; set; }

    public decimal? Deposit { get; set; }

    public decimal? TaxFee { get; set; }

    public decimal? TaxFeeOnArrival { get; set; }

    public string? Discount { get; set; }

    public decimal? Amount { get; set; }

    public string? PayAtHotel { get; set; }

    public decimal? PaymentFee { get; set; }

    public List<HotelLinkBookingExtra>? BookingExtras { get; set; }
}
