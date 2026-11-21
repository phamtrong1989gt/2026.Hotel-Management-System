using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IProductRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>). Chưa có truy vấn riêng — MOD-02 thêm khi sinh module Sản phẩm (không ghi đè phần đã có).
/// </summary>
public class ProductRepository : RoutedEntityRepository<Product, IProductRepository>, IProductRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public ProductRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }
}
