using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Cài đặt <see cref="IShiftCloseRequestRepository"/>: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn — H1, A-84); KHÔNG ghi đè <c>AllowNewHotelWrites</c> / <c>AllowSharedWrites</c>.</summary>
public class ShiftCloseRequestRepository : HotelScopedRepository<ShiftCloseRequest, IShiftCloseRequestRepository>, IShiftCloseRequestRepository
{
    /// <summary>Khởi tạo repository trên context Operational.</summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ShiftCloseRequestRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc khách sạn của request); GROUP BY một lần.</remarks>
    public async Task<Dictionary<EShiftCloseRequestStatus, int>> CountByStatusAsync(Expression<Func<ShiftCloseRequest, bool>> predicate, CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        var rows = await query.AsNoTracking()
            .Where(predicate)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.Status, x => x.Count);
    }
}
