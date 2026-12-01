using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Khoá TX-05 / TX-07 giả cho SQLite (không có <c>WITH (XLOCK…)</c>): ghi lại THỨ TỰ khoá và việc có đang trong giao dịch hay không, trả ngày hệ thống cố định, và có thể giả quá hạn khoá.</summary>
public sealed class FakeFolioRowLock : IFolioRowLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;
    private readonly DateTime? _date;

    /// <summary>Tạo khoá giả ghi vào <paramref name="journal"/>.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá.</param>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    /// <param name="date">Ngày hệ thống trả khi khoá <c>TimeSystem</c>; null = khách sạn chưa có ngày.</param>
    public FakeFolioRowLock(List<string> journal, Func<bool> inTransaction, DateTime? date)
    {
        _journal = journal;
        _inTransaction = inTransaction;
        _date = date;
    }

    /// <summary>Giả quá hạn ở khoá chia sẻ <c>TimeSystem</c>.</summary>
    public bool TimeoutOnSystemDate { get; set; }

    /// <inheritdoc />
    public Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"time:{timeout.TotalSeconds}:tx={_inTransaction()}");
        return TimeoutOnSystemDate ? throw new FolioLockTimeoutException() : Task.FromResult(_date);
    }

    /// <inheritdoc />
    public Task<bool> LockReservationAsync(int reservationId, bool exclusive, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"reservation:{reservationId}:{(exclusive ? "X" : "S")}:tx={_inTransaction()}");
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<bool> LockShiftSharedAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"shift:{shiftId}:S:tx={_inTransaction()}");
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task LockTransactionsAsync(IReadOnlyCollection<int> transactionIds, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"transactions:{string.Join(',', transactionIds.Order())}:tx={_inTransaction()}");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task LockPageInfoAsync(int reservationId, int? folioReservationRoomId, int page, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"pageinfo:{reservationId}:{folioReservationRoomId?.ToString() ?? "main"}:{page}:X:tx={_inTransaction()}");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task LockSettingAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"setting:X:tx={_inTransaction()}");
        return Task.CompletedTask;
    }
}
