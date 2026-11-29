using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IComplaintRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>). Chỉ có truy vấn đếm theo loại khiếu nại — MOD-13 thêm khi sinh module Khiếu nại và đền bù (không ghi đè phần đã có).
/// </summary>
public class ComplaintRepository : RoutedEntityRepository<Complaint, IComplaintRepository>, IComplaintRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public ComplaintRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>ComplaintCategoryId</c> có chỉ mục <c>IX_Complaint_ComplaintCategoryId</c>; CHỈ khiếu nại của <paramref name="hotelId"/> (R-01-06-9, R-01-06-10, A-97) — lọc tường minh vì <see cref="Complaint"/> chưa <c>IHotelScoped</c>; cột int NOT NULL nên khoá không NULL.</remarks>
    public Task<Dictionary<int, int>> CountByComplaintCategoryAsync(int hotelId, IReadOnlyCollection<int> complaintCategoryIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(complaintCategoryIds);
        var ids = complaintCategoryIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<Complaint>()
            .Where(x => x.HotelId == hotelId && ids.Contains(x.ComplaintCategoryId))
            .CountByKeyAsync(x => x.ComplaintCategoryId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomId</c>; hàng <c>RoomId</c> NULL bị loại.</remarks>
    public async Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await _context.Set<Complaint>().AsNoTracking()
            .Where(x => x.RoomId != null && ids.Contains(x.RoomId!.Value))
            .CountByKeyAsync(x => x.RoomId!.Value, ct);
    }
}
