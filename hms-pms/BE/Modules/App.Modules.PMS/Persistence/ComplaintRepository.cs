using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IComplaintRepository"/> trên database Operational — THEO KHÁCH SẠN (<see cref="HotelScopedRepository{T, TRepo}"/>; A-84): truy vấn riêng đi từ <c>ScopedQueryAsync</c> (đã lọc khách sạn), KHÔNG dùng context thô.
/// Khoá hàng ở tệp <c>ComplaintRepository.Locks.cs</c> (<see cref="IComplaintRowLock"/>).
/// </summary>
public partial class ComplaintRepository : HotelScopedRepository<Complaint, IComplaintRepository>, IComplaintRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository có phạm vi trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền; <paramref name="hotelContext"/> — khách sạn của request.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public ComplaintRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>ComplaintCategoryId</c> (chỉ mục <c>IX_Complaint_ComplaintCategoryId</c>), trên truy vấn đã lọc khách sạn và CHỈ <paramref name="hotelId"/> (R-01-06-9 / 10, A-97).</remarks>
    public async Task<Dictionary<int, int>> CountByComplaintCategoryAsync(int hotelId, IReadOnlyCollection<int> complaintCategoryIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(complaintCategoryIds);
        var ids = complaintCategoryIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking()
            .Where(x => x.HotelId == hotelId && ids.Contains(x.ComplaintCategoryId))
            .CountByKeyAsync(x => x.ComplaintCategoryId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>RoomId</c> trên truy vấn đã lọc khách sạn; hàng <c>RoomId</c> NULL bị loại.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        var query = await ScopedQueryAsync(ct);
        return await query.AsNoTracking()
            .Where(x => x.RoomId != null && ids.Contains(x.RoomId!.Value))
            .CountByKeyAsync(x => x.RoomId!.Value, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY trên <c>Status</c> (chỉ mục <c>IX_Complaint_HotelId_Status_CreatedDate</c>) trên truy vấn đã lọc khách sạn.</remarks>
    public async Task<Dictionary<EComplaintStatus, int>> CountByStatusAsync(Expression<Func<Complaint, bool>>? predicate, CancellationToken ct = default)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        if (predicate is not null)
            query = query.Where(predicate);
        return await query.CountByKeyAsync(x => x.Status, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] DISTINCT trên chỉ mục <c>IX_Complaint_ComplaintCategoryId</c>, truy vấn đã lọc khách sạn.</remarks>
    public async Task<List<int>> DistinctCategoryIdsAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking().Select(x => x.ComplaintCategoryId).Distinct().ToListAsync(ct);

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountOpenByComplaintCategoryAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var query = await ScopedQueryAsync(ct);   // ngữ cảnh rỗng ⇒ ném (fail-closed)
        if (ids.Count == 0) return [];

        return await query.AsNoTracking()
            .Where(x => (x.Status == EComplaintStatus.Open || x.Status == EComplaintStatus.InProgress) && ids.Contains(x.ComplaintCategoryId))
            .CountByKeyAsync(x => x.ComplaintCategoryId, ct);
    }
}
