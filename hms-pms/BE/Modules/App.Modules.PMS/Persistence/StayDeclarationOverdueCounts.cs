namespace App.Modules.PMS.Persistence;

/// <summary>Số đếm quá hạn toàn khách sạn tính tại CSDL (R-07-04-15, 21): quá hạn khách Việt Nam / nước ngoài / chưa có khách và số chưa xác định hạn.</summary>
/// <param name="OverdueVietnam">Quá hạn — khách Việt Nam.</param>
/// <param name="OverdueForeign">Quá hạn — khách nước ngoài.</param>
/// <param name="OverdueNoGuest">Quá hạn — dòng thiếu khách.</param>
/// <param name="Undetermined">Chưa xác định hạn.</param>
public sealed record StayDeclarationOverdueCounts(int OverdueVietnam, int OverdueForeign, int OverdueNoGuest, int Undetermined)
{
    /// <summary>Tổng hồ sơ quá hạn.</summary>
    public int Overdue => OverdueVietnam + OverdueForeign + OverdueNoGuest;
}
