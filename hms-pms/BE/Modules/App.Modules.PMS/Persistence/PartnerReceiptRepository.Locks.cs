using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Phần khoá hàng TX-19 của <see cref="PartnerReceiptRepository"/> (R-08-11-29): dùng <c>LockRowsAsync</c> của lõi, chạy qua bộ lọc truy vấn khách sạn của ngữ cảnh.</summary>
public partial class PartnerReceiptRepository : IPartnerReceiptRowLock
{
    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<TimeSystem>(x => true, RowLockMode.Shared, timeout, ct)).Row?.Date;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockPartnerAsync(int partnerId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Partner>(x => x.Id == partnerId, RowLockMode.Exclusive, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <summary>Hết hạn chờ ⇒ <see cref="FolioLockTimeoutException"/> (ERR-BUSY).</summary>
    private static RowLockResult<T> Acquire<T>(RowLockResult<T> result) where T : class
        => result.IsBusy ? throw new FolioLockTimeoutException(result.Error) : result;
}
