using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelConnectionStateRepository"/> có phạm vi khách sạn.</summary>
public class ChannelConnectionStateRepository : HotelScopedRepository<ChannelConnectionState, IChannelConnectionStateRepository>, IChannelConnectionStateRepository
{
    public ChannelConnectionStateRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    public void Forget(ChannelConnectionState entity)
        => _context.Entry(entity).State = EntityState.Detached;   // hotel-scope-ok: chỉ bỏ theo dõi thực thể đã nạp qua repository, không truy vấn
}
