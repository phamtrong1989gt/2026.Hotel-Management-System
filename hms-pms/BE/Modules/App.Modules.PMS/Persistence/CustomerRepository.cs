using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ICustomerRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1, A-84; đăng ký bằng <c>AddRoutedRepository</c>).
/// KHÔNG ghi đè <c>AllowNewHotelWrites</c> / <c>AllowSharedWrites</c> (mặc định đóng). Truy vấn riêng duy nhất: đếm theo hạng khách cho hàng chip.
/// </summary>
public partial class CustomerRepository : HotelScopedRepository<Customer, ICustomerRepository>, ICustomerRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền;
    /// <paramref name="hotelContext"/> — khách sạn của request. Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public CustomerRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountByGuestClassAsync(Expression<Func<Customer, bool>> predicate, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(predicate).CountByKeyAsync(x => x.GuestClassId ?? 0, ct);
}
