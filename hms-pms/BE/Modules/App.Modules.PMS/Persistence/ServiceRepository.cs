using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IServiceRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// Module Dịch vụ (#15) chuyển <c>Service</c> sang entity THEO KHÁCH SẠN nên ba hàm gom nhóm đều xuất phát từ <c>ScopedQueryAsync</c> (không còn <c>_context</c> trực tiếp — gate HotelScopeArchitectureTests).
/// </summary>
public class ServiceRepository : HotelScopedRepository<Service, IServiceRepository>, IServiceRepository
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
    public ServiceRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ServiceTypeId</c> (chỉ mục <c>IX_Service_ServiceTypeId</c>) cho cả tổng lẫn <c>Status</c> = true — một ảnh chụp duy nhất nên hai số luôn khớp nhau; xuất phát từ <c>ScopedQueryAsync</c> (CHỈ khách sạn của request); danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<Dictionary<int, (int Total, int Active)>> CountByServiceTypeAsync(IReadOnlyCollection<int> serviceTypeIds, CancellationToken ct = default)
    {
        var ids = serviceTypeIds.ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query
            .AsNoTracking()
            .Where(x => ids.Contains(x.ServiceTypeId))
            .GroupBy(x => x.ServiceTypeId)
            .Select(g => new { ServiceTypeId = g.Key, Total = g.Count(), Active = g.Count(x => x.Status) })
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.ServiceTypeId, r => (r.Total, r.Active));
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Một câu GROUP BY trên <c>WarehouseId</c> (chỉ mục <c>IX_Service_WarehouseId</c>) cho cả tổng lẫn <c>Status</c> = true; hàng <c>WarehouseId</c> NULL bị loại bởi điều kiện <c>IN</c>; xuất phát từ <c>ScopedQueryAsync</c> (CHỈ khách sạn của request); danh sách Id rỗng ⇒ không truy vấn.
    /// Mã dịch vụ lấy bằng một truy vấn <c>ORDER BY Code TAKE maxCodes</c> cho MỖI kho có dịch vụ đang Sử dụng (chỉ các kho bị chặn nên số truy vấn nhỏ; mỗi truy vấn bị chặn ở <paramref name="maxCodes"/> dòng — không nạp cả bảng).
    /// </remarks>
    public async Task<Dictionary<int, WarehouseServiceUsage>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, int maxCodes, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        ArgumentOutOfRangeException.ThrowIfNegative(maxCodes);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query
            .AsNoTracking()
            .Where(x => x.WarehouseId != null && ids.Contains(x.WarehouseId.Value))
            .GroupBy(x => x.WarehouseId!.Value)
            .Select(g => new { WarehouseId = g.Key, Total = g.Count(), Active = g.Count(x => x.Status) })
            .ToListAsync(ct);

        var result = new Dictionary<int, WarehouseServiceUsage>(rows.Count);
        foreach (var row in rows)
        {
            IReadOnlyList<string> codes = [];
            if (maxCodes > 0 && row.Active > 0)
            {
                var warehouseId = row.WarehouseId;
                codes = await query
                    .AsNoTracking()
                    .Where(x => x.WarehouseId == warehouseId && x.Status)
                    .OrderBy(x => x.Code)
                    .Select(x => x.Code)
                    .Take(maxCodes)
                    .ToListAsync(ct);
            }
            result[row.WarehouseId] = new WarehouseServiceUsage(row.Total, row.Active, codes);
        }
        return result;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi dùng <c>CountByKeyAsync</c> của lõi (một câu GROUP BY, không nạp dòng vào bộ nhớ); cột <c>Status</c> là bit NOT NULL nên khoá không NULL.</remarks>
    public async Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Service, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.Status, ct);
    }
}
