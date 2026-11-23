using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IReservationRoomRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo loại phòng —
/// module Đặt phòng (MOD-06) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class ReservationRoomRepository : HotelScopedRepository<ReservationRoom, IReservationRoomRepository>, IReservationRoomRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ReservationRoomRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomTypeId</c> có chỉ mục <c>IX_ReservationRoom_RoomTypeId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); cột NOT NULL nên khoá không NULL.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomTypeIds);
        var ids = roomTypeIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.RoomTypeId)).CountByKeyAsync(x => x.RoomTypeId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); hàng <c>RoomId</c> NULL bị loại.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.RoomId != null && ids.Contains(x.RoomId!.Value))
            .CountByKeyAsync(x => x.RoomId!.Value, ct);
    }
}
