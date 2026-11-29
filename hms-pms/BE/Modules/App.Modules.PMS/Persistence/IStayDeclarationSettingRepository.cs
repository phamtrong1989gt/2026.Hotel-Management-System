using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StayDeclarationSetting"/> (entity THEO KHÁCH SẠN — MỘT hàng mỗi khách sạn, R-07-05-3). Không có truy vấn riêng: «hàng của khách sạn đang mở» là hàng duy nhất mà phạm vi khách sạn nhìn thấy.
/// </summary>
public interface IStayDeclarationSettingRepository : IEntityBaseRepository<StayDeclarationSetting>, IRoutedRepository<IStayDeclarationSettingRepository>
{
}
