using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IRoomStockLock"/> bằng khoá hàng SẴN CÓ của Đặt phòng (<see cref="IReservationRowLock"/> — cùng thể hiện <c>ReservationRepository</c>, cùng DbContext / giao dịch với Phòng, Loại phòng, Khoá phòng) theo ĐÚNG thứ tự khoá của Đặt phòng:
/// ngày hệ thống (CHIA SẺ) → khoá Tồn của khách sạn → các hàng <c>Room</c> (ĐỘC QUYỀN). Không lấy ngày hệ thống TRƯỚC thì thành vòng chờ (deadlock) với Đóng ngày — Đóng ngày giữ độc quyền <c>TimeSystem</c> rồi mới khoá <c>Room</c>.
/// Thời hạn chờ = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>, trống = 60) cộng 5 giây — như <c>ReservationService</c>.
/// </summary>
public sealed class RoomStockLock : IRoomStockLock
{
    private readonly IReservationRowLock _rowLock;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;

    /// <summary>Hàm làm gì: khởi tạo. Tham số: khoá hàng của Đặt phòng, repository khách sạn (đọc CF-31), ngữ cảnh khách sạn của request. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rowLock">Khoá hàng của Đặt phòng.</param>
    /// <param name="hotels">Repository khách sạn.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public RoomStockLock(IReservationRowLock rowLock, IHotelRepository hotels, IHotelContext hotelContext)
    {
        _rowLock = rowLock;
        _hotels = hotels;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    public async Task<DateTime?> LockAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        var timeout = ReservationRules.LockTimeout(hotel?.GateRunTimeoutSeconds);

        var systemDate = await _rowLock.LockSystemDateAsync(timeout, ct);   // chia sẻ; chưa có dòng ngày hệ thống ⇒ null, đi tiếp (hàm kiểm tồn sẽ tự chặn fail-closed)
        await _rowLock.LockAvailabilityAsync(timeout, ct);
        if (roomIds.Count > 0)
            await _rowLock.LockRoomsAsync(roomIds, RowLockMode.Exclusive, timeout, ct);
        return systemDate;
    }
}
