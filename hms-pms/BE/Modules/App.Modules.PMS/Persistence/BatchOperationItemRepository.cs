using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IBatchOperationItemRepository"/> trên database Operational (repository THƯỜNG — bảng không có <c>HotelId</c>; phạm vi do dịch vụ kiểm lô trước, mẫu <see cref="RoomConnectionRepository"/>).
/// </summary>
public class BatchOperationItemRepository : RoutedEntityRepository<BatchOperationItem, IBatchOperationItemRepository>, IBatchOperationItemRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public BatchOperationItemRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    public async Task<List<BatchOperationItem>> GetByBatchIdsAsync(IReadOnlyCollection<int> batchIds, bool tracking, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(batchIds);
        var ids = batchIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        var query = _context.Set<BatchOperationItem>().Where(x => ids.Contains(x.BatchId));
        return await (tracking ? query.AsTracking() : query.AsNoTracking()).OrderBy(x => x.BatchId).ThenBy(x => x.ItemNo).ToListAsync(ct);
    }
}
