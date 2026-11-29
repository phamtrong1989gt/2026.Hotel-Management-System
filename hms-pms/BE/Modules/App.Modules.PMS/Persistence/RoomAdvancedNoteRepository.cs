using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IRoomAdvancedNoteRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>; bảng không có <c>HotelId</c> ⇒ không dùng repository có phạm vi). Chỉ có truy vấn đếm theo ghi chú nâng cao —
/// MOD-02 thêm khi sinh module Phòng / Ghi chú nâng cao gắn phòng (không ghi đè phần đã có).
/// </summary>
public class RoomAdvancedNoteRepository : RoutedEntityRepository<RoomAdvancedNote, IRoomAdvancedNoteRepository>, IRoomAdvancedNoteRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public RoomAdvancedNoteRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu GROUP BY (<c>CountByKeyAsync</c> của lõi) trên <c>AdvancedNoteId</c> có chỉ mục <c>IX_RoomAdvancedNote_AdvancedNoteId</c>; cột int NOT NULL nên khoá không NULL. Bảng nối không có <c>HotelId</c> — phạm vi khách sạn đi theo Id ghi chú bên gọi đã kiểm (R-01-05-11, DC-12, A-97).</remarks>
    public Task<Dictionary<int, int>> CountByAdvancedNoteAsync(IReadOnlyCollection<int> advancedNoteIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(advancedNoteIds);
        var ids = advancedNoteIds.Distinct().ToList();
        if (ids.Count == 0) return Task.FromResult(new Dictionary<int, int>());

        return _context.Set<RoomAdvancedNote>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.AdvancedNoteId))
            .CountByKeyAsync(x => x.AdvancedNoteId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu SELECT theo khoá chính ghép (<c>RoomId</c> đứng đầu); không lọc khách sạn — phạm vi do dịch vụ bảo đảm qua <c>IRoomRepository</c> (R-02-08-7).</remarks>
    public Task<List<RoomAdvancedNote>> GetByRoomAsync(int roomId, CancellationToken ct = default)
        => _context.Set<RoomAdvancedNote>().AsNoTracking().Where(x => x.RoomId == roomId).OrderBy(x => x.AdvancedNoteId).ToListAsync(ct);

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu SELECT trên khoá chính ghép; chỉ lấy cột <c>RoomId</c>.</remarks>
    public async Task<HashSet<int>> GetRoomIdsWithNoteAsync(IReadOnlyCollection<int> roomIds, int advancedNoteId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        var found = await _context.Set<RoomAdvancedNote>().AsNoTracking()
            .Where(x => x.AdvancedNoteId == advancedNoteId && ids.Contains(x.RoomId))
            .Select(x => x.RoomId)
            .ToListAsync(ct);
        return [.. found];
    }
}
