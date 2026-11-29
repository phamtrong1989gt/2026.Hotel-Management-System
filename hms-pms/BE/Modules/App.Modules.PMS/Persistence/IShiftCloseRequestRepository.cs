using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftCloseRequest"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1): yêu cầu đóng ca chờ duyệt (R-10-02-27, F-10-03).</summary>
public interface IShiftCloseRequestRepository : IEntityBaseRepository<ShiftCloseRequest>, IRoutedRepository<IShiftCloseRequestRepository>
{
}
