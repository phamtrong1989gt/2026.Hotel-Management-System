using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng của module khai báo (<see cref="IDeclarationRowLock"/>) — <c>LockRowsAsync</c> của lõi chạy qua bộ lọc truy vấn khách sạn (cùng cách <c>ComplaintRepository.Locks</c>).</summary>
public partial class StayDeclarationRepository : IDeclarationRowLock
{
    /// <inheritdoc />
    public async Task<bool> LockDeclarationAsync(int stayDeclarationId, TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<StayDeclaration>(x => x.Id == stayDeclarationId, RowLockMode.Exclusive, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return !result.IsBusy;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Khoá TỪNG khách theo mã tăng dần (thứ tự cố định ⇒ không khoá chéo giữa hai lần làm mới).</remarks>
    public async Task<bool> LockCustomersSharedAsync(IReadOnlyCollection<int> customerIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(customerIds);
        foreach (var id in customerIds.Distinct().OrderBy(x => x))
        {
            var result = await _context.LockRowsAsync<Customer>(x => x.Id == id, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
            if (result.IsBusy) return false;
        }

        return true;
    }
}
