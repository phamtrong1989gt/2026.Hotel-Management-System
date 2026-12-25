using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Customer"/> — bảng của MOD-03, module Customer (#20) sở hữu; entity THEO KHÁCH SẠN (mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request).
/// Khai thêm <see cref="ICrossHotelReadRepository{T}"/> cho đúng một nhu cầu: XEM CHỈ ĐỌC khách của khách sạn khác (R-03-03-4/5, D76).
/// <para>Module GuestClass (#1) dùng <c>CountAsync</c> để đếm <c>Customer.GuestClassId</c> — chỉ thấy khách sạn của request, đúng vì hạng khách là danh mục theo khách sạn (A-97).</para>
/// </summary>
public interface ICustomerRepository : IEntityBaseRepository<Customer>, IRoutedRepository<ICustomerRepository>, ICrossHotelReadRepository<Customer>
{
    /// <summary>Đếm khách của khách sạn của request theo hạng khách (một câu GROUP BY); khoá 0 = chưa gán hạng.</summary>
    Task<Dictionary<int, int>> CountByGuestClassAsync(Expression<Func<Customer, bool>> predicate, CancellationToken ct = default);
}
