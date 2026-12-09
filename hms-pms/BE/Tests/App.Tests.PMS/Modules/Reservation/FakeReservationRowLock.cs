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

    /// <summary>
    /// (decisions #95) Chạy MỘT lần TRONG lần lấy khoá tồn — giả lập lệnh KHÁC đang giữ khoá tồn của khách sạn ghi xong (commit) TRƯỚC khi lệnh này được cấp khoá: thân móc chạy lệnh kia
    /// trên CÙNG giao dịch SQLite (<see cref="ReservationRig.Request"/> tham số <c>join</c>) nên dòng của nó hiện ra với mọi lần đọc SAU khoá của lệnh này — đúng như applock thật nối tiếp hai lệnh.
    /// </summary>
    public Func<Task>? OnAvailability { get; set; }

    public async Task LockAvailabilityAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"availability:{timeout.TotalSeconds}:tx={_inTransaction()}");
        if (OnAvailability is { } hook)
        {
            OnAvailability = null;
            await hook();
        }
    }

    /// <summary>(A-146) Chạy TRONG lần khoá ngày hệ thống — để test ném lỗi CSDL (bế tắc 1205, giao dịch bị huỷ) hoặc chen một request khác.</summary>
    public Func<Task>? OnSystemDate { get; set; }

    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"date:{timeout.TotalSeconds}:tx={_inTransaction()}");
        if (TimeoutOnSystemDate)
            throw new ReservationLockTimeoutException();
        if (OnSystemDate is { } hook)
            await hook();
        return await _timeSystem.GetBusinessDateAsync(ct);
    }

    public Task LockCatalogRowsAsync(int? partnerId, int? partnerGroupId, int? paymentId, int? bookingStatusId, IReadOnlyCollection<int>? roomTypeIds, TimeSpan timeout, CancellationToken ct = default)
    {
        _journal.Add($"catalog:P{partnerId}:G{partnerGroupId}:Pay{paymentId}:BS{bookingStatusId}:RT{string.Join(',', (roomTypeIds ?? []).Distinct().Order())}:tx={_inTransaction()}");
        return Task.CompletedTask;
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
