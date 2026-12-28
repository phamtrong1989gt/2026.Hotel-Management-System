using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITransactionItemRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>). Chỉ có truy vấn đếm theo kho —
/// module Giao dịch / Folio (MOD-08) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class TransactionItemRepository : HotelScopedRepository<TransactionItem, ITransactionItemRepository>, ITransactionItemRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TransactionItemRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>WarehouseId</c> có chỉ mục <c>IX_TransactionItem_WarehouseId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); hàng <c>WarehouseId</c> NULL bị loại bởi điều kiện <c>IN</c>; danh sách Id rỗng ⇒ không truy vấn (vẫn kiểm ngữ cảnh khách sạn).</remarks>
    public async Task<Dictionary<int, int>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warehouseIds);
        var ids = warehouseIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.WarehouseId != null && ids.Contains(x.WarehouseId.Value))
            .CountByKeyAsync(x => x.WarehouseId!.Value, ct);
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
    public async Task<Dictionary<int, int>> CountOpenByProductAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        var openOrders = _context.Set<Reservation>().Where(r => r.Status == EReservationRoomStatus.Booked || r.Status == EReservationRoomStatus.Checkin).Select(r => r.Id);   // hotel-scope-ok: bộ lọc truy vấn chung của DbContext + nối qua giao dịch của khách sạn đang mở
        var openTransactions = _context.Set<Transaction>().Where(t => openOrders.Contains(t.ReservationId)).Select(t => t.Id);   // hotel-scope-ok: như trên
        return await query.AsNoTracking()
            .Where(x => ids.Contains(x.ProductId) && openTransactions.Contains(x.TransactionId))
            .CountByKeyAsync(x => x.ProductId, ct);
    }
}
