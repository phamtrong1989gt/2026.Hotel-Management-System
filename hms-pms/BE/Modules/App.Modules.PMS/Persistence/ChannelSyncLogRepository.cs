using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelSyncLogRepository"/> có phạm vi khách sạn.</summary>
public class ChannelSyncLogRepository : HotelScopedRepository<ChannelSyncLog, IChannelSyncLogRepository>, IChannelSyncLogRepository
{
    public ChannelSyncLogRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    public async Task<List<int>> GetActorIdsAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Select(x => x.CreatedUser).Distinct().ToListAsync(ct);

    public void Forget(ChannelSyncLog entity)
        => _context.Entry(entity).State = EntityState.Detached;   // hotel-scope-ok: chỉ bỏ theo dõi thực thể đã nạp qua repository, không truy vấn
}
