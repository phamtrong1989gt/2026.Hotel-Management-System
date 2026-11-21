using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ICustomerRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>). Chưa có truy vấn riêng — MOD-03 thêm khi sinh module Khách hàng (không ghi đè phần đã có).
/// </summary>
public class CustomerRepository : RoutedEntityRepository<Customer, ICustomerRepository>, ICustomerRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public CustomerRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }
}
