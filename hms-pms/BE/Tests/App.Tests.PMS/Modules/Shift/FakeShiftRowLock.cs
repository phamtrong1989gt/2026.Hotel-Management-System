using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Khoá TX-14 giả cho SQLite (không có <c>WITH (XLOCK…)</c>): ghi lại THỨ TỰ và việc có đang trong giao dịch hay không, và có thể giả quá hạn khoá.</summary>
public sealed class FakeShiftRowLock : IShiftRowLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    /// <summary>Tạo khoá giả ghi vào <paramref name="journal"/>.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá.</param>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    public FakeShiftRowLock(List<string> journal, Func<bool> inTransaction)
    {
        _journal = journal;
        _inTransaction = inTransaction;
    }

    /// <summary>Giả quá hạn ở khoá chia sẻ <c>TimeSystem</c>.</summary>
    public bool TimeoutOnSystemTime { get; set; }

    /// <summary>Giả quá hạn ở khoá hàng ca.</summary>
    public bool TimeoutOnShift { get; set; }

    /// <inheritdoc />
    public Task<bool> LockSystemTimeSharedAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"time:{timeout.TotalSeconds}:tx={_inTransaction()}");
        return TimeoutOnSystemTime ? throw new ShiftLockTimeoutException() : Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<bool> LockShiftAsync(int shiftId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"shift:{shiftId}:tx={_inTransaction()}");
        return TimeoutOnShift ? throw new ShiftLockTimeoutException() : Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task LockHotelShiftsAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"hotel-shifts:tx={_inTransaction()}");
        return Task.CompletedTask;
    }
}
