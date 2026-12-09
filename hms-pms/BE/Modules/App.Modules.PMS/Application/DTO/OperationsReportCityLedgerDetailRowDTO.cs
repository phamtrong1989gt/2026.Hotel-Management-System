namespace App.Modules.PMS.Application.DTO;

/// <summary>Một đơn còn nợ của đối tác (hộp M3 — R-15-05-37).</summary>
public class OperationsReportCityLedgerDetailRowDTO
{
    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Số giao dịch còn nợ.</summary>
    public int TransactionCount { get; set; }

    /// <summary>Phần còn nợ của đơn.</summary>
    public decimal Outstanding { get; set; }

    /// <summary>Ngày công nợ cũ nhất.</summary>
    public DateTime? OldestDate { get; set; }
}
