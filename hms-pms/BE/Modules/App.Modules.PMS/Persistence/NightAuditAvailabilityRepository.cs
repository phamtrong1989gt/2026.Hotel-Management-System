using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="INightAuditAvailabilityRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>; bảng không có <c>HotelId</c> ⇒ không dùng repository có phạm vi). Chỉ có truy vấn đếm theo loại phòng —
/// module Đóng ngày (MOD-11) thêm khi sinh (không ghi đè phần đã có).
/// </summary>
public class NightAuditAvailabilityRepository : RoutedEntityRepository<NightAuditAvailability, INightAuditAvailabilityRepository>, INightAuditAvailabilityRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public NightAuditAvailabilityRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>RoomTypeId</c> có chỉ mục <c>IX_NightAuditAvailability_RoomTypeId</c>; không lọc khách sạn vì bảng không có <c>HotelId</c> (R-02-04-20) — Id loại phòng duy nhất toàn hệ thống. [Guard] CHỈ nhận <c>RoomTypeId</c> ĐÃ nạp qua repository có phạm vi (bảng không HotelId nên đếm trần; Id chưa kiểm phạm vi sẽ lộ số của khách sạn khác) — <c>RoomTypeService</c> kiểm <c>ExistsAsync</c> / <c>GetByIdsAsync</c> trước khi gọi.</remarks>
    public Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomTypeIds);
        var ids = roomTypeIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<NightAuditAvailability>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.RoomTypeId))
            .CountByKeyAsync(x => x.RoomTypeId, ct);
    }
}
