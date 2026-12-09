namespace App.Modules.PMS.Application;

/// <summary>
/// Trạng thái MỘT ngày kinh doanh X &lt; D theo dòng Close / Reopen có <c>Id</c> lớn nhất của X (bỏ dòng SetDate — VW-14; R-15-01-13, R-15-08-8): đã đóng hay đã mở lại chưa đóng lại.
/// </summary>
/// <param name="LatestId">Id dòng Close / Reopen mới nhất của ngày.</param>
/// <param name="Closed">Dòng mới nhất là Close.</param>
public sealed record RevenueReportDayState(int LatestId, bool Closed)
{
    /// <summary>Đã mở lại, chưa đóng lại (dòng mới nhất là Reopen).</summary>
    public bool Reopened => !Closed;
}
