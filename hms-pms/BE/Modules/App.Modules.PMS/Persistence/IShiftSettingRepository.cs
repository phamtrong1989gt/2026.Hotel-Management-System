using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftSetting"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1): một dòng cấu hình mỗi khách sạn (R-10-06-2).</summary>
public interface IShiftSettingRepository : IEntityBaseRepository<ShiftSetting>, IRoutedRepository<IShiftSettingRepository>
{
}
