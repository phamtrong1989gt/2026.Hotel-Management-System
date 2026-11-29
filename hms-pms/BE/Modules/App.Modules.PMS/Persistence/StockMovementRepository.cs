using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IStockMovementRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo kho —
/// module Kho tối thiểu (MOD-12) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class StockMovementRepository : HotelScopedRepository<StockMovement, IStockMovementRepository>, IStockMovementRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public StockMovementRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>WarehouseId</c> có chỉ mục <c>IX_StockMovement_WarehouseId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); danh sách Id rỗng ⇒ không truy vấn (vẫn kiểm ngữ cảnh khách sạn).</remarks>
    public async Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.WarehouseId)).CountByKeyAsync(x => x.WarehouseId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>ProductId</c> của truy vấn đã lọc theo khách sạn (R-02-11-19).</remarks>
    public async Task<Dictionary<int, int>> CountByProductAsync(IReadOnlyCollection<int> productIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var ids = productIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.ProductId)).CountByKeyAsync(x => x.ProductId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ dòng <c>Export</c> đổi dấu; <c>Adjustment</c> lưu số có dấu nên cộng thẳng (BR-M12-004). Chỉ mục <c>IX_StockMovement_HotelId_WarehouseId_ProductId_Date</c>.</remarks>
    public async Task<Dictionary<int, decimal>> GetStockByWarehouseAsync(int productId, IReadOnlyCollection<int> warehouseIds, DateTime asOf, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var day = asOf.Date;
        var rows = await query.AsNoTracking()
            .Where(x => x.ProductId == productId && ids.Contains(x.WarehouseId) && x.Date <= day)
            .GroupBy(x => x.WarehouseId)
            .Select(g => new { WarehouseId = g.Key, Stock = g.Sum(x => x.Type == EStockMovementType.Export ? -x.Quantity : x.Quantity) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.WarehouseId, x => x.Stock);
    }
}
