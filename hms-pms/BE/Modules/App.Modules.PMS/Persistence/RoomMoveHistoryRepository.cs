using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IRoomMoveHistoryRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo loại phòng —
/// module Đặt phòng (MOD-06) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class RoomMoveHistoryRepository : HotelScopedRepository<RoomMoveHistory, IRoomMoveHistoryRepository>, IRoomMoveHistoryRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public RoomMoveHistoryRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Đếm theo HÀNG (dev chốt 2026-11-22; PRD Q4): HAI câu GROUP BY có chỉ mục — (1) theo <c>FromRoomTypeId</c>; (2) theo <c>ToRoomTypeId</c> nhưng BỎ dòng có <c>From = To</c> (dòng đó đã được tính ở (1)) — rồi cộng theo Id.
    /// Hàng NULL bị loại bởi điều kiện <c>IN</c>; mọi truy vấn xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).
    /// </remarks>
    public async Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomTypeIds);
        var ids = roomTypeIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var fromRows = await query.AsNoTracking()
            .Where(x => x.FromRoomTypeId != null && ids.Contains(x.FromRoomTypeId.Value))
            .CountByKeyAsync(x => x.FromRoomTypeId!.Value, ct);
        var toRows = await query.AsNoTracking()
            .Where(x => x.ToRoomTypeId != null && ids.Contains(x.ToRoomTypeId.Value) && x.FromRoomTypeId != x.ToRoomTypeId)
            .CountByKeyAsync(x => x.ToRoomTypeId!.Value, ct);

        var total = new Dictionary<int, int>(fromRows);
        foreach (var (id, count) in toRows)
            total[id] = total.TryGetValue(id, out var existing) ? existing + count : count;
        return total;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] HAI câu GROUP BY — (1) theo <c>FromRoomId</c>; (2) theo <c>ToRoomId</c> nhưng BỎ dòng có <c>From = To</c> (đã tính ở (1)) — rồi cộng theo Id; xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var fromRows = await query.AsNoTracking().Where(x => ids.Contains(x.FromRoomId)).CountByKeyAsync(x => x.FromRoomId, ct);
        var toRows = await query.AsNoTracking().Where(x => ids.Contains(x.ToRoomId) && x.FromRoomId != x.ToRoomId).CountByKeyAsync(x => x.ToRoomId, ct);

        var total = new Dictionary<int, int>(fromRows);
        foreach (var (id, count) in toRows)
            total[id] = total.TryGetValue(id, out var existing) ? existing + count : count;
        return total;
    }
}
