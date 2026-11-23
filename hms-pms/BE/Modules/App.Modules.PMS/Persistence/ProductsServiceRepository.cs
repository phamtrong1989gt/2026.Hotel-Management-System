using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IProductsServiceRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>). Bảng không có <c>HotelId</c> nên repository thường; cách ly khách sạn nằm ở dịch vụ cha đã nạp bằng repository có phạm vi.
/// </summary>
public class ProductsServiceRepository : RoutedEntityRepository<ProductsService, IProductsServiceRepository>, IProductsServiceRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public ProductsServiceRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ServiceId</c> (chỉ mục <c>IX_ProductsService_ServiceId</c>); danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        return await _context.Set<ProductsService>().AsNoTracking().Where(x => ids.Contains(x.ServiceId)).CountByKeyAsync(x => x.ServiceId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Nạp THEO DÕI (không AsNoTracking) để người gọi <c>Delete</c> từng dòng rồi lưu cùng giao dịch — KHÔNG <c>ExecuteDelete</c> (A-85).</remarks>
    public async Task<List<ProductsService>> GetTrackedByServiceAsync(int serviceId, CancellationToken ct = default)
        => await _context.Set<ProductsService>().Where(x => x.ServiceId == serviceId).ToListAsync(ct);

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT truy vấn <c>ServiceId IN (…)</c> (chỉ mục <c>IX_ProductsService_ServiceId</c>), nạp THEO DÕI — KHÔNG <c>ExecuteDelete</c> (A-85); danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<List<ProductsService>> GetTrackedByServicesAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        return await _context.Set<ProductsService>().Where(x => ids.Contains(x.ServiceId)).ToListAsync(ct);
    }
}
