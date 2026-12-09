using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Khoá hàng của TX-01 / 02 / 03 / 10 (<see cref="IReservationRowLock"/>) — dùng <c>RowLockExtensions.LockRowsAsync</c> của lõi trong giao dịch đang mở (bộ lọc khách sạn trung tâm áp lên trên, nên hàng khách sạn khác
/// không bao giờ bị khoá hay lộ). Quá hạn chờ ⇒ <see cref="ReservationLockTimeoutException"/> (R-06-02-16: <c>ERR-BUSY</c>); giao dịch đã bị CSDL huỷ ⇒ <see cref="ReservationTransactionAbortedException"/> (A-146).
/// Chỉ chạy trên SQL Server thật; test dùng bản giả ghi lại thứ tự gọi.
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
        => (await LockAsync<TimeSystem>(x => true, RowLockMode.Shared, timeout, ct)).Row?.Date;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task LockRoomsAsync(IReadOnlyCollection<int> roomIds, RowLockMode mode, TimeSpan timeout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        foreach (var id in roomIds.Distinct().Order())
        {
            var roomId = id;
            await LockAsync<Room>(x => x.Id == roomId, mode, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        }
    }

    /// <inheritdoc />
    public async Task LockCatalogRowsAsync(int? partnerId, int? partnerGroupId, int? paymentId, int? bookingStatusId, IReadOnlyCollection<int>? roomTypeIds, TimeSpan timeout, CancellationToken ct = default)
    {
        // Thứ tự cố định Partner → PartnerGroup → Payment → BookingStatus → RoomType (Id tăng dần); khoá CHIA SẺ: chỉ chặn Sửa / Xoá danh mục xen vào, không chặn đơn khác cùng tham chiếu.
        if (partnerId is { } partner && partner > 0)
            await LockAsync<Partner>(x => x.Id == partner, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        if (partnerGroupId is { } group && group > 0)
            await LockAsync<PartnerGroup>(x => x.Id == group, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: như trên
        if (paymentId is { } payment && payment > 0)
            await LockAsync<Payment>(x => x.Id == payment, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: như trên
        if (bookingStatusId is { } status && status > 0)
            await LockAsync<BookingStatus>(x => x.Id == status, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: như trên
        foreach (var id in (roomTypeIds ?? []).Where(x => x > 0).Distinct().Order())
        {
            var typeId = id;
            await LockAsync<RoomType>(x => x.Id == typeId, RowLockMode.Shared, timeout, ct);   // hotel-scope-ok: như trên
        }
    }

    /// <inheritdoc />
    public async Task<bool> LockReservationAsync(int reservationId, TimeSpan timeout, CancellationToken ct = default)
        => (await LockAsync<Reservation>(x => x.Id == reservationId, RowLockMode.Exclusive, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockReservationRoomAsync(int reservationRoomId, TimeSpan timeout, CancellationToken ct = default)
        => (await LockAsync<ReservationRoom>(x => x.Id == reservationRoomId, RowLockMode.Exclusive, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <inheritdoc />
    public async Task<bool> LockCustomerAsync(int customerId, TimeSpan timeout, CancellationToken ct = default)
        => (await LockAsync<Customer>(x => x.Id == customerId, RowLockMode.Shared, timeout, ct)).Row is not null;   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn

    /// <summary>
    /// Khoá qua lõi rồi đổi kết quả: bận (quá hạn chờ) ⇒ <see cref="ReservationLockTimeoutException"/>; lõi ném <see cref="InvalidOperationException"/> khi giao dịch VẪN MỞ phía EF (không dùng <c>tracking</c> nên
    /// nguyên nhân còn lại duy nhất là giao dịch đã bị CSDL huỷ) ⇒ quá hạn khoá kèm <c>XACT_ABORT</c> vẫn là <see cref="ReservationLockTimeoutException"/>, còn lại <see cref="ReservationTransactionAbortedException"/> (A-146).
    /// Không có giao dịch mở ⇒ để nguyên lỗi lập trình nổi lên.
    /// </summary>
    private async Task<RowLockResult<T>> LockAsync<T>(Expression<Func<T, bool>> predicate, RowLockMode mode, TimeSpan timeout, CancellationToken ct) where T : class
    {
        RowLockResult<T> result;
        try
        {
            result = await _context.LockRowsAsync(predicate, mode, timeout, ct);   // hotel-scope-ok: LockRowsAsync chạy qua bộ lọc truy vấn khách sạn
        }
        catch (InvalidOperationException ex) when (_context.Database.CurrentTransaction is not null)   // hotel-scope-ok: chỉ đọc trạng thái giao dịch đang mở, không truy vấn dữ liệu
        {
            if (SqlConcurrencyErrors.IsLockTimeout(ex))
                throw new ReservationLockTimeoutException(ex);
            throw new ReservationTransactionAbortedException(ex);
        }

        return result.IsBusy ? throw new ReservationLockTimeoutException(result.Error) : result;
    }
}
