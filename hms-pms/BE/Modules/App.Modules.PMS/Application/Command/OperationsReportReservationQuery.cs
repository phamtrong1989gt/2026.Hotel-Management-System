namespace App.Modules.PMS.Application.Command;

/// <summary>Một đơn (hộp chi tiết tiền cọc M2 — R-15-05-26).</summary>
public class OperationsReportReservationQuery
{
    /// <summary>Id đơn (khách sạn khác / không Booked ⇒ NOT_FOUND).</summary>
    public int ReservationId { get; set; }
}
