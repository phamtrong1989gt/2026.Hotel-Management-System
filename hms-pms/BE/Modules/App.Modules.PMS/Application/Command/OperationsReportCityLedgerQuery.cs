namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc thẻ City Ledger (F-15-05, LedgerType 1 — R-15-05-31, 35).</summary>
public class OperationsReportCityLedgerQuery : OperationsReportPagedQuery
{
    /// <summary>Đến ngày (trống = D; sau D ⇒ tính như D).</summary>
    public DateTime? AsOfDate { get; set; }

    /// <summary>Đối tác (trống = mọi đối tác của khách sạn).</summary>
    public int? PartnerId { get; set; }
}
