using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IStockTransferRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo kho —
/// module Kho tối thiểu (MOD-12) thêm khi sinh (không ghi đè phần đã có). Module Chuyển kho (#40) thêm câu khoá hàng TX-28 ở tệp <c>StockTransferRepository.Locks.cs</c>.
/// </summary>
public partial class StockTransferRepository : HotelScopedRepository<StockTransfer, IStockTransferRepository>, IStockTransferRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public StockTransferRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
        _lockHotelContext = hotelContext;
    }

    private readonly IHotelContext _lockHotelContext;

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Đếm theo HÀNG (F-02-16 «Tác động bảng», R-02-16-12/14): HAI câu GROUP BY có chỉ mục — (1) theo <c>FromWarehouseId</c>; (2) theo <c>ToWarehouseId</c> nhưng BỎ phiếu có <c>From = To</c> (phiếu đó đã được tính ở (1); <c>CK_StockTransfer_Warehouses</c> vốn cấm, giữ để không đếm đôi
    /// nếu dữ liệu nạp sai) — rồi cộng theo Id. Cả hai cột đều NOT NULL. Mọi truy vấn xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).
    /// </remarks>
    public async Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var fromRows = await query.AsNoTracking()
            .Where(x => ids.Contains(x.FromWarehouseId))
            .CountByKeyAsync(x => x.FromWarehouseId, ct);
        var toRows = await query.AsNoTracking()
            .Where(x => ids.Contains(x.ToWarehouseId) && x.FromWarehouseId != x.ToWarehouseId)
            .CountByKeyAsync(x => x.ToWarehouseId, ct);

        var total = new Dictionary<int, int>(fromRows);
        foreach (var (id, count) in toRows)
            total[id] = total.TryGetValue(id, out var existing) ? existing + count : count;
        return total;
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
}
