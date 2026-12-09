using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftDayCut"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1). Ghi: <c>ShiftDayCutRecorder</c> (F-10-07, A-126, chỉ INSERT); đọc: báo cáo bàn giao (R-10-05-21), kiểm GATE-06 <c>ShiftDayCutReopenCheck</c>.</summary>
public interface IShiftDayCutRepository : IEntityBaseRepository<ShiftDayCut>, IRoutedRepository<IShiftDayCutRepository>
{
}
