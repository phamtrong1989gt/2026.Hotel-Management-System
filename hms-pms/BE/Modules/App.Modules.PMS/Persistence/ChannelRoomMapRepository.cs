using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelRoomMapRepository"/> có phạm vi khách sạn.</summary>
public class ChannelRoomMapRepository : HotelScopedRepository<ChannelRoomMap, IChannelRoomMapRepository>, IChannelRoomMapRepository
{
    public ChannelRoomMapRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    public async Task<Dictionary<int, int>> CountByRoomTypeAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => roomTypeIds.Contains(x.RoomTypeId))
            .GroupBy(x => x.RoomTypeId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
}
