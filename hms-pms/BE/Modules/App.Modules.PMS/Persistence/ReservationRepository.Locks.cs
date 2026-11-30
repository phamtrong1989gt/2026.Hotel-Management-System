using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của TX-01 / 02 / 03 / 10 (<see cref="IReservationRowLock"/>) — dùng <c>RowLockExtensions.LockRowsAsync</c> của lõi trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên, nên hàng khách sạn khác
/// không bao giờ bị khoá hay lộ). Quá hạn chờ ⇒ <see cref="ReservationLockTimeoutException"/> (R-06-02-16: <c>ERR-BUSY</c>). Chỉ chạy trên SQL Server thật; test dùng bản giả ghi lại thứ tự gọi.
/// </summary>
public partial class ReservationRepository : IReservationRowLock
{
    /// <inheritdoc />
    public async Task LockAvailabilityAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var hotelId = await _lockHotelContext.GetHotelIdAsync(ct) ?? throw new HotelContextRequiredException();
        await TakeApplockAsync($"PMS:ReservationAvailability:{hotelId}", timeout, ct);
    }

    /// <inheritdoc />
    public async Task<DateTime?> LockSystemDateAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _context.LockRowsAsync<TimeSystem>(x => true, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        return Acquire(result).Row?.Date;
    }

    /// <inheritdoc />
    public async Task LockRoomsAsync(IReadOnlyCollection<int> roomIds, RowLockMode mode, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        foreach (var id in roomIds.Distinct().Order())
        {
            var roomId = id;
            Acquire(await _context.LockRowsAsync<Room>(x => x.Id == roomId, mode, timeout, ct));   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        }
    }

    /// <inheritdoc />
    public async Task<bool> LockReservationAsync(int reservationId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Reservation>(x => x.Id == reservationId, RowLockMode.Exclusive, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockReservationRoomAsync(int reservationRoomId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<ReservationRoom>(x => x.Id == reservationRoomId, RowLockMode.Exclusive, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockCustomerAsync(int customerId, TimeSpan timeout, CancellationToken ct = default)
        => Acquire(await _context.LockRowsAsync<Customer>(x => x.Id == customerId, RowLockMode.Shared, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <summary>Bận (quá hạn chờ) ⇒ ném ngoại lệ riêng; còn lại trả nguyên kết quả (kể cả không có hàng).</summary>
    private static RowLockResult<T> Acquire<T>(RowLockResult<T> result) where T : class
        => result.IsBusy ? throw new ReservationLockTimeoutException(result.Error) : result;
}
