using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelStockQueue"/>.</summary>
public sealed class ChannelStockQueue : IChannelStockQueue
{
    public const string SourceOrder = "DON-KENH";
    public const string SourceRoomType = "LOAI-PHONG";

    private readonly ILogger<ChannelStockQueue> _logger;
    private readonly IChannelChangeRepository _changes;
    private readonly IChannelConnectionRepository _connections;
    private readonly IChannelRoomMapRepository _maps;
    private readonly IChannelOrderRepository _orders;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;

    public ChannelStockQueue(ILogger<ChannelStockQueue> logger, IChannelChangeRepository changes, IChannelConnectionRepository connections, IChannelRoomMapRepository maps,
        IChannelOrderRepository orders, IHotelRepository hotels, IHotelContext hotelContext, ITimeSystemView timeSystem)
    {
        _logger = logger;
        _changes = changes;
        _connections = connections;
        _maps = maps;
        _orders = orders;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
    }

    public Task EnqueueOrdersAsync(IReadOnlyCollection<int> orderIds, CancellationToken ct = default)
        => orderIds.Count == 0 ? Task.CompletedTask : WriteAsync(SourceOrder, async (today, _) =>
        {
            var ids = orderIds.Distinct().ToList();
            var orders = await _orders.GetAllAsync(x => ids.Contains(x.Id), ct);
            var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).GroupBy(x => x.ChannelRoomCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First().RoomTypeId, StringComparer.OrdinalIgnoreCase);
            var spans = new List<(int RoomTypeId, DateOnly From, DateOnly To)>();
            foreach (var order in orders)
            {
                var nights = ChannelChangeRules.Nights(order.ArrivalDate, order.DepartureDate);
                if (ChannelChangeRules.Clip(nights.From, nights.To, today) is not { } window)
                    continue;
                spans.AddRange(ChannelOrderNormalizer.Read(order.Content).Rooms.Where(x => maps.ContainsKey(x.RoomCode))
                    .Select(x => (maps[x.RoomCode], window.From, window.To)));
            }

            return spans;
        }, ct);

    public Task EnqueueRoomTypesAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct = default)
        => roomTypeIds.Count == 0 ? Task.CompletedTask : WriteAsync(SourceRoomType, async (today, pushDays) =>
        {
            var ids = roomTypeIds.ToHashSet();
            var until = ChannelPushRules.PushUntil(ChannelPushRules.PushStart(today.ToDateTime(TimeOnly.MinValue), AppClock.Now), pushDays);   // [giờ-thật] cùng mốc với lượt đẩy
            return (await _maps.GetAllAsync(x => x.Id > 0, ct)).Where(x => ids.Contains(x.RoomTypeId))
                .Select(x => (x.RoomTypeId, today, DateOnly.FromDateTime(until))).ToList();
        }, ct);

    private async Task WriteAsync(string source, Func<DateOnly, int, Task<List<(int RoomTypeId, DateOnly From, DateOnly To)>>> spans, CancellationToken ct)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            if ((await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct))?.ChannelSyncEnabled != true)
                return;
            if (await _connections.GetRowAsync(ct) is not { Mode: EChannelMode.Live } connection || await _timeSystem.GetAsync(ct) is not { } system)
                return;
            var now = AppClock.Now;   // [giờ-thật] mốc xếp hàng
            var rows = (await spans(DateOnly.FromDateTime(system.Date), connection.PushDays)).Distinct().Select(x => new ChannelChange
            {
                HotelId = hotelId, RoomTypeId = x.RoomTypeId, DateFrom = x.From, DateTo = x.To, SourceEventCode = source,
                Status = EChannelChangeStatus.Pending, NextAttemptAt = now, CreatedDate = now,
            }).ToList();
            if (rows.Count == 0)
                return;
            await _changes.AddRangeAsync(rows, ct);
            await _changes.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _orders.ResetTracking();
            _logger.LogError("Hàng đợi đẩy phòng ({Source}): không xếp được ({Error}) — job đối soát sẽ soát lại", source, ex.GetType().Name);
        }
    }
}
