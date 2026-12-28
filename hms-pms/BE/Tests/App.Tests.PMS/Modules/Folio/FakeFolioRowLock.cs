using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>Khoá TX-05 / TX-07 giả cho SQLite (không có <c>WITH (XLOCK…)</c>): ghi lại THỨ TỰ khoá và việc có đang trong giao dịch hay không, trả ngày hệ thống cố định, và có thể giả quá hạn khoá.</summary>
public sealed class FakeFolioRowLock : IFolioRowLock
{
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;
    /// <summary>Ngày hệ thống trả khi khoá TimeSystem — test đổi giữa chừng để giả Đóng ngày chen vào lô (ERR-DAY ở dòng sau).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Tạo khoá giả ghi vào <paramref name="journal"/>.</summary>
    /// <param name="journal">Nhật ký thứ tự khoá.</param>
    /// <param name="inTransaction">Có đang trong giao dịch không.</param>
    /// <param name="date">Ngày hệ thống trả khi khoá <c>TimeSystem</c>; null = khách sạn chưa có ngày.</param>
    public FakeFolioRowLock(List<string> journal, Func<bool> inTransaction, DateTime? date)
    {
        _journal = journal;
        _inTransaction = inTransaction;
        SystemDate = date;
    }

    /// <summary>Giả quá hạn ở khoá chia sẻ <c>TimeSystem</c>.</summary>
    public bool TimeoutOnSystemDate { get; set; }

    /// <inheritdoc />
    public Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"time:{timeout.TotalSeconds}:tx={_inTransaction()}");
        return TimeoutOnSystemDate ? throw new FolioLockTimeoutException() : Task.FromResult(SystemDate);
    }

    /// <summary>Móc chạy KHI dịch vụ xin khoá đơn (giả bế tắc ở lệnh không khoá phòng-đơn).</summary>
    public Action<int>? OnReservationLock { get; set; }

    /// <inheritdoc />
    public Task<bool> LockReservationAsync(int reservationId, bool exclusive, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"reservation:{reservationId}:{(exclusive ? "X" : "S")}:tx={_inTransaction()}");
        OnReservationLock?.Invoke(reservationId);
        return Task.FromResult(true);
    }

    /// <summary>
    /// ĐỢT 3 (A-136): các lần khoá CHIA SẺ phòng-đơn của đơn, dạng «rooms:{đơn}:S:tx=…@{vị trí trong nhật ký}» — ghi RIÊNG (không vào nhật ký chung) để test nhật ký khoá của module khác (Complaint) giữ nguyên;
    /// vị trí = số mục của nhật ký chung lúc gọi (2 = ngay sau time + reservation).
    /// </summary>
    public List<string> RoomLocks { get; } = [];

    /// <summary>Móc chạy KHI dịch vụ xin khoá phòng-đơn (giả một giao dịch khác — vd. hoàn tác Check-in — vừa commit ngay trước khi khoá được cấp).</summary>
    public Action<int>? OnRoomsLock { get; set; }

    /// <inheritdoc />
    public Task<int> LockReservationRoomsSharedAsync(int reservationId, TimeSpan timeout, CancellationToken ct = default)
    {
        RoomLocks.Add($"rooms:{reservationId}:S:tx={_inTransaction()}@{_journal.Count}");
        OnRoomsLock?.Invoke(reservationId);
        return Task.FromResult(1);
    }

    /// <summary>Các lần khoá dòng lô (bước «nhận lô» — review đợt 3 · major 2), ghi riêng như <see cref="RoomLocks"/>.</summary>
    public List<string> BatchLocks { get; } = [];

    /// <summary>Móc chạy KHI dịch vụ xin khoá dòng lô (giả lần gửi khác vừa chạy xong lô ngay trước khi khoá được cấp).</summary>
    public Action? OnBatchesLock { get; set; }

    /// <inheritdoc />
    public Task LockBatchesAsync(IReadOnlyCollection<int> batchIds, TimeSpan timeout, CancellationToken ct = default)
    {
        BatchLocks.Add($"batches:{string.Join(',', batchIds.Order())}:X:tx={_inTransaction()}");
        OnBatchesLock?.Invoke();
        return Task.CompletedTask;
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
