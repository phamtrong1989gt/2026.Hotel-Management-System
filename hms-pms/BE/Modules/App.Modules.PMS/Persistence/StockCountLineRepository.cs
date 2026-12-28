using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IStockCountLineRepository"/> trên database Operational, có phạm vi khách sạn (<see cref="HotelScopedRepository{T, TRepo}"/>). Mặc định đóng ghi hẹp khách sạn mới.
/// </summary>
public class StockCountLineRepository : HotelScopedRepository<StockCountLine, IStockCountLineRepository>, IStockCountLineRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public StockCountLineRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ProductId</c> (chỉ mục <c>IX_StockCountLine_ProductId</c>) trên truy vấn đã lọc theo khách sạn.</remarks>
    public async Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var ids = productIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.ProductId)).CountByKeyAsync(x => x.ProductId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] #39: một câu GROUP BY trên <c>StockCountId</c> trên truy vấn đã lọc theo khách sạn; danh sách rỗng ⇒ không truy vấn.</remarks>
    public async Task<List<StockCountLineStat>> StatsByCountAsync(IReadOnlyCollection<int> stockCountIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(stockCountIds);
        var ids = stockCountIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => ids.Contains(x.StockCountId))
            .GroupBy(x => x.StockCountId)
            .Select(g => new StockCountLineStat(g.Key, g.Count(), g.Count(x => x.CountedQuantity != null && x.CountedQuantity != x.ExpectedStock)))
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountOpenByProductAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        var openCounts = _context.Set<StockCount>().Where(c => c.Status == EStockCountStatus.Draft || c.Status == EStockCountStatus.PendingApproval).Select(c => c.Id);   // hotel-scope-ok: bộ lọc truy vấn chung của DbContext + nối qua dòng của khách sạn đang mở
        return await query.AsNoTracking()
            .Where(x => ids.Contains(x.ProductId) && openCounts.Contains(x.StockCountId))
            .CountByKeyAsync(x => x.ProductId, ct);
    }
}
