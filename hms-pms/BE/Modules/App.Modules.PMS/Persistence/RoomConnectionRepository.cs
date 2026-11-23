using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Cài đặt <see cref="IRoomConnectionRepository"/> trên database Operational (<see cref="RoutedEntityRepository{T, TRepo}"/>; bảng không có <c>HotelId</c> ⇒ không dùng repository có phạm vi — phạm vi thừa hưởng từ <c>Room</c>, R-02-07-4).
/// </summary>
public class RoomConnectionRepository : RoutedEntityRepository<RoomConnection, IRoomConnectionRepository>, IRoomConnectionRepository
{
    /// <summary>
    /// Hàm làm gì: khởi tạo repository trên context Operational. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="cache"/> — bộ nhớ đệm của lớp nền.
    /// Trả về: không. Tác dụng phụ: không (chưa mở kết nối).
    /// </summary>
    /// <param name="context">DbContext của vai trò Operational.</param>
    /// <param name="cache">Bộ nhớ đệm dùng chung.</param>
    public RoomConnectionRepository(DbContext context, IMemoryCache cache) : base(context, cache)
    {
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Một câu SELECT với điều kiện <c>RoomId = X OR ConnectedRoomId = X</c> — dùng khoá chính (RoomId, …) và <c>IX_RoomConnection_ConnectedRoomId</c> (R-02-07-9).</remarks>
    public Task<List<RoomConnection>> GetByRoomAsync(int roomId, CancellationToken ct = default)
        => _context.Set<RoomConnection>().AsNoTracking()
            .Where(x => x.RoomId == roomId || x.ConnectedRoomId == roomId)
            .OrderBy(x => x.RoomId).ThenBy(x => x.ConnectedRoomId)
            .ToListAsync(ct);
}
