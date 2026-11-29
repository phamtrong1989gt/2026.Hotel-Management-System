using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IFloorRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo khu vực — module Tầng (#9) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class FloorRepository : HotelScopedRepository<Floor, IFloorRepository>, IFloorRepository
{
    /// <inheritdoc />
    /// <remarks>[Rule] Bên nhận EV-18 <c>HotelDefaultsHotelCreatedHandler</c> nạp bộ danh mục chuẩn cho khách sạn MỚI trong giao dịch K77 — mặc định đóng ở lớp nền, mở riêng ở đây (H1b, A-107; gate HotelScopeArchitectureTests ràng theo cặp người gọi → đích).</remarks>
    protected override bool AllowNewHotelWrites => true;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public FloorRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ZoneId</c> có chỉ mục <c>IX_Floor_ZoneId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); <c>Active</c> đếm dòng <c>Status = true</c>.</remarks>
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
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>Status</c> là bit NOT NULL nên khoá không NULL.</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Floor, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request), lọc theo <c>ZoneId</c> (chỉ mục <c>IX_Floor_ZoneId</c>), KHÔNG lọc theo Status (kể cả Ngừng sử dụng — R-02-03-9); ép kiểu <c>int?</c> để khu vực chưa có tầng trả <c>null</c> thay vì ném lỗi.</remarks>
    public async Task<int?> GetMaxOrderByZoneAsync(int zoneId, CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(x => x.ZoneId == zoneId).MaxAsync(x => (int?)x.Order, ct);
    }
}
