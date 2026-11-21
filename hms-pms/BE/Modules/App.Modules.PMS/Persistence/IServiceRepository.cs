using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Service"/> — bảng của MOD-02, ở module MeasureUnit CHỈ ĐỌC để đếm <c>Service.UnitId</c> (R-01-03-10, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-02 dùng NGUYÊN repository này (không ghi đè). Mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn — module MeasureUnit chỉ gọi <c>CountAsync</c>.
/// </summary>
public interface IServiceRepository : IEntityBaseRepository<Service>, IRoutedRepository<IServiceRepository>
{
}
