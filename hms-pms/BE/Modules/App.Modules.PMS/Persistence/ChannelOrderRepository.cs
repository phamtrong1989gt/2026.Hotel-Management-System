using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelOrderRepository"/> có phạm vi khách sạn.</summary>
public class ChannelOrderRepository : HotelScopedRepository<ChannelOrder, IChannelOrderRepository>, IChannelOrderRepository
{
    public ChannelOrderRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    public async Task<(List<ChannelOrder> Items, int Total)> PageAsync(ChannelOrderSearchFilter filter, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var query = await FilteredAsync(filter, ct);
        query = filter.Statuses.Count > 0
            ? query.Where(x => filter.Statuses.Contains(x.Status))
            : query.Where(x => x.Status != EChannelOrderStatus.Superseded);
        var total = await query.CountAsync(ct);
        var ordered = filter.SortBy switch
        {
            nameof(ChannelOrder.ArrivalDate) => filter.Ascending ? query.OrderBy(x => x.ArrivalDate) : query.OrderByDescending(x => x.ArrivalDate),
            nameof(ChannelOrder.ReceivedAt) => filter.Ascending ? query.OrderBy(x => x.ReceivedAt) : query.OrderByDescending(x => x.ReceivedAt),
            nameof(ChannelOrder.TotalAmount) => filter.Ascending ? query.OrderBy(x => x.TotalAmount) : query.OrderByDescending(x => x.TotalAmount),
            _ => query.OrderBy(x => x.Status == EChannelOrderStatus.NeedAction || x.Status == EChannelOrderStatus.Failed ? 0 : 1).ThenByDescending(x => x.ReceivedAt),
        };
        var items = await ordered.ThenByDescending(x => x.Id)
            .Skip((pageIndex - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<Dictionary<EChannelOrderStatus, int>> CountByStatusAsync(ChannelOrderSearchFilter filter, CancellationToken ct = default)
        => await (await FilteredAsync(filter, ct)).GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
    public async Task<List<string>> SourcesAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => x.SourceName != null && x.SourceName != "").Select(x => x.SourceName!).Distinct().OrderBy(x => x).ToListAsync(ct);


    public void ResetTracking()
        => _context.ChangeTracker.Clear();   // hotel-scope-ok: chỉ bỏ theo dõi, không truy vấn

    private async Task<IQueryable<ChannelOrder>> FilteredAsync(ChannelOrderSearchFilter filter, CancellationToken ct)
    {
        var query = (await ScopedQueryAsync(ct)).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Code))
            query = query.Where(x => x.ChannelOrderCode.Contains(filter.Code));
        if (!string.IsNullOrWhiteSpace(filter.GuestName))
            query = query.Where(x => x.GuestName != null && x.GuestName.Contains(filter.GuestName));
        if (!string.IsNullOrWhiteSpace(filter.SourceName))
            query = query.Where(x => x.SourceName == filter.SourceName);
        if (filter.ArrivalFrom is { } from)
            query = query.Where(x => x.ArrivalDate >= from.Date);
        if (filter.ArrivalTo is { } to)
            query = query.Where(x => x.ArrivalDate <= to.Date);
        if (filter.NotificationType is { } type)
            query = query.Where(x => x.NotificationType == type);
        if (!string.IsNullOrWhiteSpace(filter.ReservationCode))
        {
            var reservations = _context.Set<Reservation>().Where(r => r.BookingReference.Contains(filter.ReservationCode));   // hotel-scope-ok: chỉ nối Id vào đơn kênh đã lọc theo khách sạn
            query = query.Where(x => x.ReservationId != null && reservations.Any(r => r.Id == x.ReservationId && r.HotelId == x.HotelId));
        }

        return query;
    }
}
