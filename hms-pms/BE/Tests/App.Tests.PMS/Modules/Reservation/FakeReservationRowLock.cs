using App.Modules.PMS.Persistence;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Khoá hàng GIẢ của test (SQLite không có khoá hàng): ghi lại THỨ TỰ gọi và việc có đang trong giao dịch hay không (R-06-05-17: TimeSystem → Room → Reservation → ReservationRoom), đọc ngày hệ thống từ repository thật.</summary>
public sealed class FakeReservationRowLock : IReservationRowLock
{
    private readonly ITimeSystemRepository _timeSystem;
    private readonly List<string> _journal;
    private readonly Func<bool> _inTransaction;

    public FakeReservationRowLock(ITimeSystemRepository timeSystem, List<string> journal, Func<bool> inTransaction)
    {
        _timeSystem = timeSystem;
        _journal = journal;
        _inTransaction = inTransaction;
    }

    public bool TimeoutOnSystemDate { get; set; }

    public Task LockAvailabilityAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"availability:{timeout.TotalSeconds}:tx={_inTransaction()}");
        return Task.CompletedTask;
    }

    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"date:{timeout.TotalSeconds}:tx={_inTransaction()}");
        if (TimeoutOnSystemDate)
            throw new ReservationLockTimeoutException();
        return await _timeSystem.GetBusinessDateAsync(ct);
    }

    public Task LockRoomsAsync(IReadOnlyCollection<int> roomIds, RowLockMode mode, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"rooms:{string.Join(',', roomIds.Distinct().Order())}:{mode}");
        return Task.CompletedTask;
    }

    public Task<bool> LockReservationAsync(int reservationId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"reservation:{reservationId}");
        return Task.FromResult(true);
    }

    public Task<bool> LockReservationRoomAsync(int reservationRoomId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"reservationRoom:{reservationRoomId}");
        return Task.FromResult(true);
    }

    public Task<bool> LockCustomerAsync(int customerId, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"customer:{customerId}");
        return Task.FromResult(true);
    }
}
