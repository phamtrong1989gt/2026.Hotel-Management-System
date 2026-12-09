using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>Khoá hàng TX-15 của hoá đơn (<see cref="IEInvoiceRowLock"/>) — cùng thể hiện <see cref="EInvoiceRepository"/> (cùng DbContext / giao dịch); mẫu <c>TransactionRepository.Locks.cs</c>.</summary>
public partial class EInvoiceRepository : IEInvoiceRowLock
{
    private const int LockChunk = 500;

    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<TimeSystem>(x => true, RowLockMode.Shared, timeout, ct)).Row?.Date;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<int> LockReservationsAsync(IReadOnlyCollection<int> reservationIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationIds);
        var locked = 0;
        foreach (var id in reservationIds.Distinct().Order())
        {
            var reservationId = id;
            if (Acquire(await _context.LockRowsAsync<Reservation>(x => x.Id == reservationId, RowLockMode.Exclusive, timeout, ct)).Row is not null)   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
                locked++;
        }
        return locked;
    }

    /// <inheritdoc />
    public async Task LockTransactionsSharedAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        foreach (var chunk in transactionIds.Distinct().Order().Chunk(LockChunk))
        {
            var ids = chunk.ToList();
            Acquire(await _context.LockRowsAsync<Transaction>(x => ids.Contains(x.Id), RowLockMode.Shared, timeout, ct));   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn; theo khoá chính tăng dần
        }
    }

    /// <inheritdoc />
    public async Task<int> LockInvoicesAsync(IReadOnlyCollection<int> invoiceIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(invoiceIds);
        var locked = 0;
        foreach (var id in invoiceIds.Distinct().Order())
        {
            var invoiceId = id;
            if (Acquire(await _context.LockRowsAsync<EInvoice>(x => x.Id == invoiceId, RowLockMode.Exclusive, timeout, ct)).Row is not null)   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
                locked++;
        }
        return locked;
    }

    /// <inheritdoc />
    public async Task<bool> LockCustomerSharedAsync(int customerId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Customer>(x => x.Id == customerId, RowLockMode.Shared, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <summary>Trả kết quả khoá dòng; hết thời gian chờ ⇒ ném lỗi khoá.</summary>
    private static RowLockResult<T> Acquire<T>(RowLockResult<T> result) where T : class
        => result.IsBusy ? throw new EInvoiceLockTimeoutException(result.Error) : result;
}
