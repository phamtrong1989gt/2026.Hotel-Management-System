using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelOrderEventRepository"/> có phạm vi khách sạn.</summary>
public class ChannelOrderEventRepository : HotelScopedRepository<ChannelOrderEvent, IChannelOrderEventRepository>, IChannelOrderEventRepository
{
    public ChannelOrderEventRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }
}
