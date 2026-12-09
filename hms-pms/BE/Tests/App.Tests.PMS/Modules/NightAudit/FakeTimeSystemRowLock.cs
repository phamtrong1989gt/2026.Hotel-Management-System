using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Khoá TX-08 giả cho SQLite (không có <c>WITH (XLOCK…)</c>): ghi THỨ TỰ khoá + có đang trong giao dịch không, trả «có dòng» theo CSDL thật, giả được quá hạn khoá.</summary>
public sealed class FakeTimeSystemRowLock : ITimeSystemRowLock
{
    private readonly Func<bool> _inTransaction;
    private readonly Func<bool> _hasRow;

    /// <summary>Tạo khoá giả.</summary>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    /// <param name="hasRow">Khách sạn có dòng TimeSystem không.</param>
    public FakeTimeSystemRowLock(Func<bool> inTransaction, Func<bool> hasRow)
    {
        _inTransaction = inTransaction;
        _hasRow = hasRow;
    }

    /// <summary>Nhật ký thứ tự khoá.</summary>
    public List<string> Journal { get; } = [];

    /// <summary>Giả quá hạn khoá độc quyền.</summary>
    public bool Timeout { get; set; }

    /// <inheritdoc />
    public Task<bool> LockSystemTimeExclusiveAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        Journal.Add($"time-x:tx={_inTransaction()}");
        return Timeout ? throw new TimeSystemLockTimeoutException() : Task.FromResult(_hasRow());
    }

    /// <inheritdoc />
    public Task LockHotelRoomsSharedAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        Journal.Add($"rooms-s:tx={_inTransaction()}");
        return Task.CompletedTask;
    }
}
