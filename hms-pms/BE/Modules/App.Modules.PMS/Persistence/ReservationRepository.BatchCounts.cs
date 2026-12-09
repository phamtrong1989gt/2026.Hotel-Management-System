using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Modules.PMS.Persistence;

/// <summary>Đếm dòng theo lô bằng GROUP BY ở SQL (<see cref="IReservationBatchItemCounts"/>) — cùng DbContext của dịch vụ; chỉ gọi với Id lô đã nạp có phạm vi (BatchOperationItem không có HotelId).</summary>
public partial class ReservationRepository : IReservationBatchItemCounts
{
    /// <inheritdoc />
    public async Task<Dictionary<int, (int Total, int Processed, int Errors)>> CountBatchItemsAsync(IReadOnlyCollection<int> batchIds, CancellationToken ct = default)
    {
        if (batchIds.Count == 0)
            return [];
        var ids = batchIds.Distinct().ToList();
        var rows = await _context.Set<BatchOperationItem>().AsNoTracking()   // hotel-scope-ok: Id lô đã nạp qua IBatchOperationRepository có phạm vi
            .Where(x => ids.Contains(x.BatchId))
            .GroupBy(x => x.BatchId)
            .Select(g => new { BatchId = g.Key, Total = g.Count(), Processed = g.Count(x => x.Result == EBatchItemResult.Processed), Errors = g.Count(x => x.Result == EBatchItemResult.Error) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.BatchId, x => (x.Total, x.Processed, x.Errors));
    }
}
