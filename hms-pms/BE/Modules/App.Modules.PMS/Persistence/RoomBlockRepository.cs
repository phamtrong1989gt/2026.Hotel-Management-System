using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IRoomBlockRepository"/> trên database Operational: kế thừa <see cref="HotelScopedRepository{T, TRepo}"/> (lọc / từ chối theo khách sạn của request — H1; đăng ký bằng <c>AddRoutedRepository</c>).
/// Chỉ có truy vấn đếm theo phòng; module sở hữu thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class RoomBlockRepository : HotelScopedRepository<RoomBlock, IRoomBlockRepository>, IRoomBlockRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public RoomBlockRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomId</c> có chỉ mục <c>IX_RoomBlock_RoomId</c>, xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request).</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => ids.Contains(x.RoomId))
            .CountByKeyAsync(x => x.RoomId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Xuất phát từ <c>ScopedQueryAsync</c> (đã lọc theo khách sạn của request); chỉ mục <c>IX_RoomBlock_RoomId</c> phục vụ lọc theo phòng. Đọc, không theo dõi.</remarks>
    public async Task<List<RoomBlock>> GetOpenByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed) kể cả khi không có Id nào
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => ids.Contains(x.RoomId) && x.ActualEndDate == null)
            .ToListAsync(ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên «<c>ActualEndDate</c> có giá trị»; xuất phát từ <c>ScopedQueryAsync</c>.</remarks>
    public async Task<Dictionary<bool, int>> CountByClosedAsync(Expression<Func<RoomBlock, bool>> predicate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking().Where(predicate).CountByKeyAsync(x => x.ActualEndDate != null, ct);
    }
}
