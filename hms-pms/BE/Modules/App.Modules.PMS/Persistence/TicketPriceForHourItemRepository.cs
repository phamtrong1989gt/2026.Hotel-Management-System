using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="ITicketPriceForHourItemRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/> — bảng không có <c>HotelId</c>; đăng ký bằng <c>AddRoutedRepository</c>).
/// </summary>
public class TicketPriceForHourItemRepository : RoutedEntityRepository<TicketPriceForHourItem, ITicketPriceForHourItemRepository>, ITicketPriceForHourItemRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public TicketPriceForHourItemRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên cột đứng đầu của chỉ mục duy nhất <c>(TicketPriceForHourId, Hour)</c>; danh sách rỗng ⇒ không truy vấn.</remarks>
    public Task<Dictionary<int, int>> CountByHeaderAsync(IReadOnlyCollection<int> headerIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(headerIds);
        var ids = headerIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<TicketPriceForHourItem>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.TicketPriceForHourId))
            .CountByKeyAsync(x => x.TicketPriceForHourId, ct);
    }
}
