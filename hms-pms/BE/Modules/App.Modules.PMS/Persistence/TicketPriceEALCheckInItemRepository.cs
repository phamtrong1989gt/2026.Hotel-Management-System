using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITicketPriceEALCheckInItemRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/> — bảng không có <c>HotelId</c>; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public class TicketPriceEALCheckInItemRepository : RoutedEntityRepository<TicketPriceEALCheckInItem, ITicketPriceEALCheckInItemRepository>, ITicketPriceEALCheckInItemRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public TicketPriceEALCheckInItemRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên cột đứng đầu của chỉ mục duy nhất <c>(TicketPriceEALCheckInId, Type, Hour)</c>; danh sách rỗng ⇒ không truy vấn.</remarks>
    public Task<Dictionary<int, int>> CountByHeaderAsync(IReadOnlyCollection<int> headerIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(headerIds);
        var ids = headerIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<TicketPriceEALCheckInItem>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.TicketPriceEALCheckInId))
            .CountByKeyAsync(x => x.TicketPriceEALCheckInId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] <c>COUNT</c> + <c>MIN(Hour)</c> gom theo <c>Type</c>, lọc theo cột đứng đầu của chỉ mục duy nhất <c>(TicketPriceEALCheckInId, Type, Hour)</c>.</remarks>
    public async Task<Dictionary<ETicketPriceEALCheckInItemType, TicketPriceEALItemTypeSummary>> SummarizeByTypeAsync(int headerId, CancellationToken ct = default)
    {
        var rows = await _context.Set<TicketPriceEALCheckInItem>()
            .AsNoTracking()
            .Where(x => x.TicketPriceEALCheckInId == headerId)
            .GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Count = g.Count(), MinHour = g.Min(x => x.Hour) })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.Type, x => new TicketPriceEALItemTypeSummary(x.Count, x.MinHour));
    }
}
