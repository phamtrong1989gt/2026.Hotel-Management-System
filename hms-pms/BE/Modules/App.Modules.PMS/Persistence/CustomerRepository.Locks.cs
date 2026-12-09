using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng của MOD-03 đợt 2 (<see cref="ICustomerRowLock"/>) — <c>RowLockExtensions.LockRowsAsync</c> của lõi trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên nên hàng khách sạn khác không bao giờ bị khoá / lộ).</summary>
public partial class CustomerRepository : ICustomerRowLock
{
    /// <inheritdoc />
    public async Task<bool> LockCustomersAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(customerIds);
        foreach (var id in customerIds.Distinct().Order())
        {
            var customerId = id;
            var result = await _context.LockRowsAsync<Customer>(x => x.Id == customerId, RowLockMode.Exclusive, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
            if (result.IsBusy)
                throw new CustomerLockTimeoutException(result.Error);
            if (result.Row is null)
                return false;
        }
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<BatchOperation>(x => x.Id == batchId, RowLockMode.Exclusive, TimeSpan.Zero, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return !result.IsBusy && result.Row is not null;
    }
}
