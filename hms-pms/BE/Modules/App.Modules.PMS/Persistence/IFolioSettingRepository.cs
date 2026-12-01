using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="FolioSetting"/> (Operational, gắn route; THEO KHÁCH SẠN — H1, A-84): một dòng cấu hình mỗi khách sạn (R-08-10-2). Module Folio (#31, MOD-08).</summary>
public interface IFolioSettingRepository : IEntityBaseRepository<FolioSetting>, IRoutedRepository<IFolioSettingRepository>
{
}
