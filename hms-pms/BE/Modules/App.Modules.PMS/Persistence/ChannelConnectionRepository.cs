using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Modules.PMS.Persistence;

/// <summary>Bản cài <see cref="IChannelConnectionRepository"/> có phạm vi khách sạn.</summary>
public class ChannelConnectionRepository : HotelScopedRepository<ChannelConnection, IChannelConnectionRepository>, IChannelConnectionRepository
{
    public ChannelConnectionRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    public async Task<ChannelConnectionRow?> GetRowAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking()
            .Select(x => new ChannelConnectionRow
            {
                PropertyCode = x.PropertyCode, HasAuthKey = x.AuthKey != null, Mode = x.Mode,
                BookingStatusId = x.BookingStatusId, PartnerId = x.PartnerId, PaymentId = x.PaymentId,
                PushEnabled = x.PushEnabled, PushIntervalMinutes = x.PushIntervalMinutes, PushDays = x.PushDays,
                PullEnabled = x.PullEnabled, PullIntervalMinutes = x.PullIntervalMinutes, PullLookbackDays = x.PullLookbackDays,
                WebhookKey = x.WebhookKey, CreatedDate = x.CreatedDate, UpdatedDate = x.UpdatedDate,
            })
            .FirstOrDefaultAsync(ct);

    public async Task<ChannelConnection?> LoadForWriteAsync(CancellationToken ct = default)
        => await LoadWithoutEncryptedColumnsAsync(await ScopedQueryAsync(ct), ct);

    public void OverwriteAuthKey(ChannelConnection entity, string authKey)
        => OverwriteEncryptedColumn(entity, x => x.AuthKey, authKey);

    public async Task<string?> ReadAuthKeyAsync(CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).AsNoTracking().Select(x => x.AuthKey).FirstOrDefaultAsync(ct);

    public async Task<Dictionary<int, int>> CountByBookingStatusAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => x.BookingStatusId != null && ids.Contains(x.BookingStatusId.Value))
            .GroupBy(x => x.BookingStatusId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public async Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => x.PartnerId != null && ids.Contains(x.PartnerId.Value))
            .GroupBy(x => x.PartnerId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public async Task<Dictionary<int, int>> CountByPaymentAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => await (await ScopedQueryAsync(ct)).Where(x => x.PaymentId != null && ids.Contains(x.PaymentId.Value))
            .GroupBy(x => x.PaymentId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
}
