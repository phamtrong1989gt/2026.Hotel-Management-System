namespace App.Modules.PMS.Application;

/// <summary>Trạng thái đóng ngày của một ngày X theo dòng Close / Reopen có Id lớn nhất (VW-14; bỏ SetDate — R-15-07-7).</summary>
/// <param name="LatestId">Id dòng Close / Reopen mới nhất.</param>
/// <param name="Closed">Dòng mới nhất là Close.</param>
public sealed record OperationsReportDayState(int LatestId, bool Closed);
