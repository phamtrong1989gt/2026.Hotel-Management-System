using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelOrderCleaner"/>.</summary>
public sealed class ChannelOrderCleaner : IChannelOrderCleaner
{
    private const int BatchSize = 500;

    private readonly IChannelOrderRepository _orders;
    private readonly ITimeSystemView _timeSystem;

    public ChannelOrderCleaner(IChannelOrderRepository orders, ITimeSystemView timeSystem)
    {
        _orders = orders;
        _timeSystem = timeSystem;
    }

    public async Task<int> ClearExpiredAsync(CancellationToken ct = default)
    {
        _orders.ResetTracking();
        var today = (await _timeSystem.GetAsync(ct))?.Date ?? AppClock.Now.Date;
        var limit = today.Date.AddDays(-ChannelOrderRules.PersonalDataDays);
        var ids = (await _orders.GetAllAsync(x => x.PersonalDataClearedAt == null && x.DepartureDate < limit, ct)).Select(x => x.Id).Take(BatchSize).ToList();
        var now = AppClock.Now;
        foreach (var id in ids)
        {
            var row = (await _orders.FirstOrDefaultAsync(x => x.Id == id, false, ct))!;
            var content = ChannelOrderNormalizer.Read(row.Content);
            content.GuestName = null;
            content.Phone = null;
            content.Email = null;
            content.Note = null;
            row.Content = ChannelOrderNormalizer.Write(content);
            row.GuestName = null;
            row.PersonalDataClearedAt = now;
            row.UpdatedDate = now;
            row.UpdatedUser = 0;
        }

        if (ids.Count > 0)
            await _orders.SaveChangesAsync(ct);
        _orders.ResetTracking();
        return ids.Count;
    }
}
