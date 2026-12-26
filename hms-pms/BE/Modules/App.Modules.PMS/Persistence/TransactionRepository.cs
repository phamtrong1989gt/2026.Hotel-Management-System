using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITransactionRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public partial class TransactionRepository : HotelScopedRepository<Transaction, ITransactionRepository>, ITransactionRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public TransactionRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) rồi <c>CountByKeyAsync</c> của lõi (một câu GROUP BY trên <c>IX_Transaction_ServiceId</c>, không nạp dòng vào bộ nhớ); danh sách Id rỗng ⇒ không truy vấn.</remarks>
    public async Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var ids = serviceIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];
        return await query.AsNoTracking().Where(x => ids.Contains(x.ServiceId)).CountByKeyAsync(x => x.ServiceId, ct);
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

    /// <inheritdoc />
    /// <remarks>[Rule] <c>Nature</c> 0 = Revenue (giao dịch Payment không đếm); <c>Page</c> 100 = trang của giao dịch đã huỷ theo R-09-05-16 — loại.</remarks>
    public async Task<Dictionary<decimal, int>> CountRevenueByTaxRateAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.Nature == 0 && x.Page != 100)
            .CountByKeyAsync(x => x.TaxRate, ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ đọc NĂM cột hẹp (Folio, Page, Nature, PaymentKind, Total) của đơn qua <c>ScopedQueryAsync</c> (đã lọc khách sạn, chỉ mục <c>IX_Transaction_HotelId_ReservationId</c>) rồi cộng theo bill ở bộ nhớ bằng MỘT hàm <c>FolioRules.MoneyOf</c> (A-232: số dư, tiền thật đã thu ròng, công nợ — định nghĩa duy nhất) — SUM decimal không dịch được trên SQLite của bộ test; một đơn có số dòng nhỏ, KHÔNG có truy vấn trả toàn bộ giao dịch ra giao diện.</remarks>
    public async Task<List<FolioBillTotal>> SumByBillAsync(int reservationId, CancellationToken ct = default)
    {
        var rows = await (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.ReservationId == reservationId)
            .Select(x => new { x.FolioReservationRoomId, x.Page, x.Nature, x.PaymentKind, x.Total })
            .ToListAsync(ct);
        return rows.GroupBy(x => new { x.FolioReservationRoomId, x.Page })
            .Select(g => new FolioBillTotal(g.Key.FolioReservationRoomId, g.Key.Page, FolioRules.MoneyOf(g.Select(x => (x.Nature, x.PaymentKind, x.Total))), g.Count()))
            .OrderBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page)
            .ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] decisions #94.6: Σ Total mọi giao dịch không trang 100, theo double, gom ở CSDL; SỬA 2026-12-04 (review độc lập — Reservation decisions #106 mục 8): điều kiện «&gt; ngưỡng» nằm
    /// TRONG câu SQL (GROUP BY … HAVING SUM &gt; ngưỡng) ⇒ chỉ trả Id đơn còn nợ, không kéo số dư MỌI đơn về bộ nhớ. Cùng phạm vi khách sạn (<c>ScopedQueryAsync</c>). [Side-effect] Chỉ đọc.</remarks>
    public async Task<List<int>> OwingReservationIdsAsync(double threshold, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking()
            .Where(x => x.Page != 100)
            .GroupBy(x => x.ReservationId)
            .Where(g => g.Sum(x => (double)x.Total) > threshold)
            .Select(g => g.Key)
            .ToListAsync(ct);
}
