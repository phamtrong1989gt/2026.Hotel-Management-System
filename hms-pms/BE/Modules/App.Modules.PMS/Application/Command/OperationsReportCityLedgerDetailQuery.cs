namespace App.Modules.PMS.Application.Command;

/// <summary>Hộp chi tiết công nợ đối tác M3 (R-15-05-37).</summary>
public class OperationsReportCityLedgerDetailQuery : OperationsReportPagedQuery
{
    /// <summary>Đối tác (khách sạn khác ⇒ NOT_FOUND).</summary>
    public int PartnerId { get; set; }

    /// <summary>Đến ngày của thẻ City Ledger (trống = D).</summary>
    public DateTime? AsOfDate { get; set; }
}
