using System.Linq.Expressions;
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
    /// <remarks>[Rule] Như <see cref="GetStockByWarehouseAsync"/> nhưng gom theo SẢN PHẨM của một kho: một câu GROUP BY trên <c>ProductId</c> (chỉ mục <c>IX_StockMovement_HotelId_WarehouseId_ProductId_Date</c>), danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<Dictionary<int, decimal>> GetStockByProductsAsync(IReadOnlyCollection<int> productIds, int warehouseId, DateTime asOf, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var ids = productIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var day = asOf.Date;
        var rows = await query.AsNoTracking()
            .Where(x => x.WarehouseId == warehouseId && ids.Contains(x.ProductId) && x.Date <= day)
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Stock = g.Sum(x => x.Type == EStockMovementType.Export ? -x.Quantity : x.Quantity) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.ProductId, x => x.Stock);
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

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (R-12-01-16, 22): chỉ mục <c>IX_StockMovement_HotelId_ProductId_Date</c> (cộng các kho) / <c>IX_StockMovement_HotelId_WarehouseId_ProductId_Date</c> (theo kho). <c>Export</c> đổi dấu, <c>Adjustment</c> cộng thẳng (BR-M12-004).</remarks>
    public async Task<List<StockTotalRow>> GetStockTotalsAsync(IReadOnlyCollection<int>? warehouseIds, DateTime? asOf, bool byWarehouse, CancellationToken ct = default)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (asOf is { } value)
        {
            var day = value.Date;
            query = query.Where(x => x.Date <= day);
        }

        if (warehouseIds is { Count: > 0 })
        {
            var ids = warehouseIds.Distinct().ToList();
            query = query.Where(x => ids.Contains(x.WarehouseId));
        }

        if (byWarehouse)
        {
            var split = await query
                .GroupBy(x => new { x.ProductId, x.WarehouseId })
                .Select(g => new { g.Key.ProductId, g.Key.WarehouseId, Stock = g.Sum(x => x.Type == EStockMovementType.Export ? -x.Quantity : x.Quantity) })
                .ToListAsync(ct);
            return split.Select(x => new StockTotalRow(x.ProductId, x.WarehouseId, x.Stock)).ToList();
        }

        var merged = await query
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Stock = g.Sum(x => x.Type == EStockMovementType.Export ? -x.Quantity : x.Quantity) })
            .ToListAsync(ct);
        return merged.Select(x => new StockTotalRow(x.ProductId, null, x.Stock)).ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>Type</c> của truy vấn đã lọc theo khách sạn (thay ba lần đếm).</remarks>
    public async Task<Dictionary<(bool IsAuto, bool IsTransfer, bool IsReceipt, EStockMovementType Type), int>> CountByOriginAsync(Expression<Func<StockMovement, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        var rows = await query.AsNoTracking().Where(predicate)
            .GroupBy(x => new { IsAuto = x.ReferenceTransactionItemId != null, IsTransfer = x.TransferId != null, IsReceipt = x.StockReceiptId != null, x.Type })
            .Select(g => new { g.Key.IsAuto, g.Key.IsTransfer, g.Key.IsReceipt, g.Key.Type, Count = g.Count() })
            .ToListAsync(ct);
        return rows.ToDictionary(x => (x.IsAuto, x.IsTransfer, x.IsReceipt, x.Type), x => x.Count);
    }

    /// <inheritdoc />
    public async Task<List<int>> GetCreatorIdsAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        return await query.AsNoTracking().Select(x => x.CreatedUser).Distinct().OrderBy(x => x).ToListAsync(ct);
    }
}
