using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="StockSetting"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; module #38 tạo, F-12-06 #39 dùng). Chỉ các hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> (đã lọc theo khách sạn của request).
/// </summary>
public interface IStockSettingRepository : IEntityBaseRepository<StockSetting>, IRoutedRepository<IStockSettingRepository>
{
}
