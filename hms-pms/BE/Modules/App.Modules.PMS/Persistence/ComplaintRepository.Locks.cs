using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng <see cref="Complaint"/> (<see cref="IComplaintRowLock"/>) — cùng cách <c>TransactionRepository.Locks</c>: <c>LockRowsAsync</c> của lõi chạy qua bộ lọc truy vấn khách sạn.</summary>
public partial class ComplaintRepository : IComplaintRowLock
{
    /// <inheritdoc />
    public async Task<bool> LockComplaintAsync(int complaintId, TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<Complaint>(x => x.Id == complaintId, RowLockMode.Exclusive, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return result.IsBusy ? throw new ComplaintLockTimeoutException(result.Error) : result.Row is not null;
    }

    /// <inheritdoc />
    public async Task<ComplaintCategory?> LockCategoryAsync(int categoryId, TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<ComplaintCategory>(x => x.Id == categoryId, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return result.IsBusy ? throw new ComplaintLockTimeoutException(result.Error) : result.Row;
    }
}
