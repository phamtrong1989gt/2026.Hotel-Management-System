using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StayDeclarationHistory"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>), module #37. Chỉ THÊM và ĐỌC — không sửa, không xoá (BR-M07-002).
/// Dùng hàm chuẩn của lõi (<c>AddAsync</c>, <c>SearchPagedAsync</c>); không có hàm riêng.
/// </summary>
public interface IStayDeclarationHistoryRepository : IEntityBaseRepository<StayDeclarationHistory>, IRoutedRepository<IStayDeclarationHistoryRepository>
{
}
