using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của TX-05 / TX-07 (<see cref="IFolioRowLock"/>) — dùng <c>RowLockExtensions.LockRowsAsync</c> của lõi trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên). Quá hạn chờ ⇒ <see cref="FolioLockTimeoutException"/> (<c>ERR-BUSY</c>).
/// Chỉ chạy trên SQL Server thật; test dùng bản giả ghi lại thứ tự gọi.
/// </summary>
public partial class TransactionRepository : IFolioRowLock
{
    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<TimeSystem>(x => true, RowLockMode.Shared, timeout, ct)).Row?.Date;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockReservationAsync(int reservationId, bool exclusive, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Reservation>(x => x.Id == reservationId, exclusive ? RowLockMode.Exclusive : RowLockMode.Shared, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockShiftSharedAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Shift>(x => x.Id == shiftId, RowLockMode.Shared, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task LockTransactionsAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transactionIds);
        foreach (var id in transactionIds.Distinct().Order())
        {
            var transactionId = id;
            Acquire(await _context.LockRowsAsync<Transaction>(x => x.Id == transactionId, RowLockMode.Exclusive, timeout, ct));   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        }
    }

    /// <inheritdoc />
    public async Task LockPageInfoAsync(int reservationId, int? folioReservationRoomId, int page, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<FolioPageInfo>(x => x.ReservationId == reservationId && x.FolioReservationRoomId == folioReservationRoomId && x.Page == page, RowLockMode.Exclusive, timeout, ct));   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task LockSettingAsync(TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<FolioSetting>(x => true, RowLockMode.Exclusive, timeout, ct));   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <summary>Bận (quá hạn chờ) ⇒ ném ngoại lệ riêng; còn lại trả nguyên kết quả (kể cả không có hàng).</summary>
    private static RowLockResult<T> Acquire<T>(RowLockResult<T> result) where T : class
        => result.IsBusy ? throw new FolioLockTimeoutException(result.Error) : result;
}
