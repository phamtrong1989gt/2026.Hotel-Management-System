namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ngày kinh doanh đã đóng của ô Ngày kinh doanh M7 (R-15-08-6).</summary>
public class RevenueReportClosedDayDTO
{
    /// <summary>Ngày có ít nhất một dòng Close.</summary>
    public DateTime Date { get; set; }

    /// <summary>Dòng Close / Reopen mới nhất là Reopen (đã mở lại, chưa đóng lại).</summary>
    public bool Reopened { get; set; }
}
