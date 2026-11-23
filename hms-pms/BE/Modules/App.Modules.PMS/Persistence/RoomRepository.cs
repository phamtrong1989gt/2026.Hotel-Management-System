using PTCore.Persistence.Base;
using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IRoomRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo khu vực —
/// module Loại phòng (#10) / Phòng (#11) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class RoomRepository : HotelScopedRepository<Room, IRoomRepository>, IRoomRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public RoomRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ZoneId</c> có chỉ mục <c>IX_Room_ZoneId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); <c>Active</c> đếm dòng <c>Status = true</c>.</remarks>
    public async Task<Dictionary<int, ZoneChildCount>> CountByZoneAsync(IReadOnlyCollection<int> zoneIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(zoneIds);
        var ids = zoneIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query
            .AsNoTracking()
            .Where(x => ids.Contains(x.ZoneId))
            .GroupBy(x => x.ZoneId)
            .Select(g => new { ZoneId = g.Key, Total = g.Count(), Active = g.Count(x => x.Status) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.ZoneId, x => new ZoneChildCount(x.Total, x.Active));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>RoomTypeId</c> có chỉ mục <c>IX_Room_RoomTypeId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); <c>Active</c> đếm dòng <c>Status = true</c>.</remarks>
    public async Task<Dictionary<int, RoomTypeRoomCount>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomTypeIds);
        var ids = roomTypeIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query
            .AsNoTracking()
            .Where(x => ids.Contains(x.RoomTypeId))
            .GroupBy(x => x.RoomTypeId)
            .Select(g => new { RoomTypeId = g.Key, Total = g.Count(), Active = g.Count(x => x.Status) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.RoomTypeId, x => new RoomTypeRoomCount(x.Total, x.Active));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>FloorId</c> có chỉ mục <c>IX_Room_FloorId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); <c>Active</c> đếm dòng <c>Status = true</c>.</remarks>
    public async Task<Dictionary<int, FloorRoomCount>> CountByFloorAsync(IReadOnlyCollection<int> floorIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(floorIds);
        var ids = floorIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query
            .AsNoTracking()
            .Where(x => ids.Contains(x.FloorId))
            .GroupBy(x => x.FloorId)
            .Select(g => new { FloorId = g.Key, Total = g.Count(), Active = g.Count(x => x.Status) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.FloorId, x => new FloorRoomCount(x.Total, x.Active));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>Status</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Room, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu MAX trên <c>FloorId</c> có chỉ mục <c>IX_Room_FloorId</c>, xuất phát từ <c>ScopedQueryAsync</c>; <c>null</c> khi tầng chưa có phòng.</remarks>
    public async Task<int?> GetMaxOrderByFloorAsync(int floorId, CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(x => x.FloorId == floorId).MaxAsync(x => (int?)x.Order, ct);
    }
}
