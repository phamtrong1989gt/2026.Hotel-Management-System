using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="FolioPageInfo"/> (Operational, gắn route; THEO KHÁCH SẠN — H1, A-84): thông tin khách của bill (R-08-01-21). Module Folio (#31, MOD-08).</summary>
public interface IFolioPageInfoRepository : IEntityBaseRepository<FolioPageInfo>, IRoutedRepository<IFolioPageInfoRepository>
{
}
