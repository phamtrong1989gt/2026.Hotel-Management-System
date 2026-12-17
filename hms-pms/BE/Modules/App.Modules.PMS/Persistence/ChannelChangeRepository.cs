using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelChangeRepository"/> có phạm vi khách sạn.</summary>
public class ChannelChangeRepository : HotelScopedRepository<ChannelChange, IChannelChangeRepository>, IChannelChangeRepository
{
    public ChannelChangeRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}
