using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Khoá hàng giả cho SQLite (LockRowsAsync của lõi chỉ chạy SQL Server): ghi lại thứ tự khoá, giả lập bận (ERR-BUSY) và lô đang bị lần chạy khác giữ; khách không tồn tại ⇒ false như bản thật.
/// </summary>
public sealed class FakeCustomerRowLock : ICustomerRowLock
{
    private readonly Func<int, Task<bool>> _exists;

    public FakeCustomerRowLock(Func<int, Task<bool>> exists) => _exists = exists;

    /// <summary>Thứ tự Id khách đã khoá (mỗi lời gọi).</summary>
    public List<int[]> Locked { get; } = [];

    /// <summary>Khách đang bị giữ bởi phiên khác ⇒ ném <see cref="CustomerLockTimeoutException"/>.</summary>
    public HashSet<int> BusyCustomers { get; } = [];

    /// <summary>Lô đang bị lần chạy khác giữ ⇒ <see cref="TryClaimBatchAsync"/> trả false.</summary>
    public HashSet<int> BusyBatches { get; } = [];

    /// <summary>Gọi mỗi lần «nhận» lô (giả lập lần chạy khác chen vào giữa hai giao dịch).</summary>
    public Action<int>? OnClaim { get; set; }

    public int Claims { get; private set; }

    public async Task<bool> LockCustomersAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default)
    {
        var ordered = customerIds.Distinct().Order().ToArray();
        Locked.Add(ordered);
        if (ordered.Any(BusyCustomers.Contains))
            throw new CustomerLockTimeoutException();
        foreach (var id in ordered)
        {
            if (!await _exists(id))
                return false;
        }
        return true;
    }

    public Task<bool> TryClaimBatchAsync(int batchId, CancellationToken ct = default)
    {
        Claims++;
        OnClaim?.Invoke(batchId);
        return Task.FromResult(!BusyBatches.Contains(batchId));
    }
}
