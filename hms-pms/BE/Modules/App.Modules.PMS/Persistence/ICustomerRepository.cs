using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Customer"/> — bảng của MOD-03, ở module GuestClass CHỈ ĐỌC để đếm <c>Customer.GuestClassId</c> (R-01-02-13, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-03 dùng NGUYÊN repository này (không ghi đè). Mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn — module GuestClass chỉ gọi <c>CountAsync</c>.
/// </summary>
public interface ICustomerRepository : IEntityBaseRepository<Customer>, IRoutedRepository<ICustomerRepository>
{
}
