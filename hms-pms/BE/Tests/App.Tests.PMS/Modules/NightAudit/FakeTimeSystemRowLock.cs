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

    /// <summary>Lỗi ném ra khi khoá mọi phòng (bước hai của Đóng ngày); trống ⇒ khoá được.</summary>
    public Exception? RoomsFailure { get; set; }

    /// <summary>Lỗi ném ra khi khoá ngày hệ thống, thay cho quá hạn; trống ⇒ theo <see cref="Timeout"/>.</summary>
    public Exception? DateFailure { get; set; }

    /// <inheritdoc />
    public Task<bool> LockSystemTimeExclusiveAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        Journal.Add($"time-x:tx={_inTransaction()}");
        if (DateFailure is not null)
            throw DateFailure;
        return Timeout ? throw new TimeSystemLockTimeoutException() : Task.FromResult(_hasRow());
    }

    /// <inheritdoc />
    public Task LockHotelRoomsSharedAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        Journal.Add($"rooms-s:tx={_inTransaction()}");
        return RoomsFailure is null ? Task.CompletedTask : throw RoomsFailure;
    }
}
