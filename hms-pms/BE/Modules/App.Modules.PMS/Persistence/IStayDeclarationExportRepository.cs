using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StayDeclarationExport"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>), module #37. Không xoá dòng (R-07-01-49); dùng hàm chuẩn của lõi.
/// </summary>
public interface IStayDeclarationExportRepository : IEntityBaseRepository<StayDeclarationExport>, IRoutedRepository<IStayDeclarationExportRepository>
{
}
