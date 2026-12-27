using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IStockReceiptRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// Truy vấn riêng duy nhất: người lập / người huỷ khác nhau (DISTINCT ở CSDL) cho ô lọc; danh sách, đếm, đọc lại dưới khoá dùng hàm chuẩn của lớp nền.
/// </summary>
public class StockReceiptRepository : HotelScopedRepository<StockReceipt, IStockReceiptRepository>, IStockReceiptRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public StockReceiptRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hai DISTINCT (người lập, người huỷ) trên truy vấn đã lọc khách sạn, hợp lại ở bộ nhớ (chỉ vài giá trị).</remarks>
    public async Task<List<int>> DistinctUserIdsAsync(CancellationToken ct = default)
    {
        var creators = await (await ScopedQueryAsync(ct)).AsNoTracking().Select(x => x.CreatedUser).Distinct().ToListAsync(ct);
        var cancellers = await (await ScopedQueryAsync(ct)).AsNoTracking().Where(x => x.CancelledUser != null).Select(x => x.CancelledUser!.Value).Distinct().ToListAsync(ct);
        return creators.Concat(cancellers).Distinct().Order().ToList();
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        return await query.AsNoTracking().Where(x => ids.Contains(x.WarehouseId)).CountByKeyAsync(x => x.WarehouseId, ct);
    }
}
