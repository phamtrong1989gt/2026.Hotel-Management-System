using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IShiftRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1, A-84; đăng ký bằng <c>AddRoutedRepository</c>).
/// Chỉ có truy vấn đếm theo ca định nghĩa (module #25); module sở hữu (#26) thêm khi sinh (không ghi đè phần đã có). KHÔNG ghi đè <c>AllowNewHotelWrites</c> / <c>AllowSharedWrites</c> (mặc định đóng).
/// </summary>
public partial class ShiftRepository : HotelScopedRepository<Shift, IShiftRepository>, IShiftRepository
{
    private readonly IHotelContext _lockHotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ShiftRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
        _lockHotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT câu GROUP BY trên <c>ShiftDefinitionId</c> có chỉ mục <c>IX_Shift_HotelId_ShiftDefinitionId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request) nên KHÔNG đếm được ca làm việc của khách sạn khác. Bỏ dòng <c>ShiftDefinitionId</c> trống.</remarks>
    public async Task<Dictionary<int, int>> CountByShiftDefinitionAsync(IReadOnlyCollection<int> definitionIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(definitionIds);
        var ids = definitionIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        var rows = await query.AsNoTracking()
            .Where(x => x.ShiftDefinitionId != null && ids.Contains(x.ShiftDefinitionId.Value))
            .GroupBy(x => x.ShiftDefinitionId!.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.Id, x => x.Count);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc khách sạn của request) nên không đếm người dùng của khách sạn khác.</remarks>
    public async Task<int> CountDistinctUsersAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Select(x => x.UserId).Distinct().CountAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc khách sạn của request).</remarks>
    public async Task<List<int>> GetUserIdsAsync(CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Select(x => x.UserId).Distinct().ToListAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc khách sạn của request); GROUP BY một lần.</remarks>
    public async Task<Dictionary<EShiftStatus, int>> CountByStatusAsync(Expression<Func<Shift, bool>> predicate, CancellationToken ct = default)
    {
        var query = await ScopedQueryAsync(ct);
        var rows = await query.AsNoTracking()
            .Where(predicate)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return rows.ToDictionary(x => x.Status, x => x.Count);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountOpenByShiftDefinitionAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => x.Status != EShiftStatus.Closed && x.ShiftDefinitionId != null && ids.Contains(x.ShiftDefinitionId.Value))
            .CountByKeyAsync(x => x.ShiftDefinitionId!.Value, ct);
    }
}
