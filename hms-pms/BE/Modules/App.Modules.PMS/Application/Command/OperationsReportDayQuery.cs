namespace App.Modules.PMS.Application.Command;

/// <summary>Một ngày kinh doanh (F-15-07 / F-15-10 — R-15-07-6, R-15-10-6).</summary>
public class OperationsReportDayQuery
{
    /// <summary>Ngày (trống = mặc định; > D ⇒ DATE_AFTER_SYSTEM).</summary>
    public DateTime? Date { get; set; }
}
