namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp phòng-đơn của MỘT đơn khi Gom theo đơn (M5 — R-15-06-23).</summary>
public class OperationsReportArrivalRoomsQuery : OperationsReportArrivalQuery
{
    /// <summary>Id đơn (khách sạn khác ⇒ NOT_FOUND).</summary>
    public int ReservationId { get; set; }
}
