using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Nhận lô MOD-06 (<see cref="IReservationBatchClaim"/>) — <c>RowLockExtensions.LockRowsAsync</c> của lõi, thời hạn 0, trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên).</summary>
public partial class ReservationRepository : IReservationBatchClaim
{
    /// <inheritdoc />
    public async Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<BatchOperation>(x => x.Id == batchId, RowLockMode.Exclusive, TimeSpan.Zero, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return !result.IsBusy && result.Row is not null;
    }
}
