using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftDayCut"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1). ĐỢT 1 (A-104): chỉ model + repository — F-10-07 hoãn; báo cáo bàn giao chỉ ĐỌC mốc đóng ngày (R-10-05-21).</summary>
public interface IShiftDayCutRepository : IEntityBaseRepository<ShiftDayCut>, IRoutedRepository<IShiftDayCutRepository>
{
}
