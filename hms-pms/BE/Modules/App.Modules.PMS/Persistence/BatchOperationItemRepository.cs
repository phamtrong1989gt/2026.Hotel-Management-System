using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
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

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Một câu GROUP BY trên <c>TargetId</c> (bigint ⇒ so sánh với danh sách <c>long</c>), chỉ tính dòng có lô cùng <c>BatchId</c> mang <c>OperationType</c> bắt đầu bằng <paramref name="operationTypePrefix"/>;
    /// dòng của lô loại khác (Folio / Xoá khách / Nhập danh sách khách…) có <c>TargetId</c> trùng Id phòng KHÔNG được tính. Tiền tố null / rỗng / chỉ khoảng trắng ⇒ <see cref="ArgumentException"/> (kiểm TRƯỚC khi xét tập rỗng).
    /// Không nhận tham số HotelId; phần nối <c>BatchOperation</c> vẫn chịu bộ lọc khách sạn của DbContext (xem XML-doc của interface). Dòng <c>return []</c> khi tập rỗng chỉ là lối tắt rõ nghĩa (EF Core tự cắt <c>IN</c> rỗng).
    /// </remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, string operationTypePrefix, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationTypePrefix);
        var ids = roomIds.Distinct().Select(x => (long)x).ToList();
        if (ids.Count == 0) return [];

        var counts = await _context.Set<BatchOperationItem>().AsNoTracking()
            .Where(x => ids.Contains(x.TargetId)
                && _context.Set<BatchOperation>().Any(b => b.Id == x.BatchId && b.OperationType.StartsWith(operationTypePrefix)))
            .CountByKeyAsync(x => x.TargetId, ct);
        return counts.ToDictionary(x => checked((int)x.Key), x => x.Value);
    }
}
