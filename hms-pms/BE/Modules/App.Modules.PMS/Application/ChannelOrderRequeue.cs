using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelOrderRequeue"/> (R-16-02-7): đơn vướng vì cấu hình thiếu nay đủ thì về «Chờ áp», nhịp kéo kế áp.</summary>
public sealed class ChannelOrderRequeue : IChannelOrderRequeue
{
    private readonly IChannelOrderRepository _orders;
    private readonly IChannelOrderEventRepository _events;
    private readonly IChannelRoomMapRepository _maps;
    private readonly IChannelConnectionRepository _connections;

    public ChannelOrderRequeue(IChannelOrderRepository orders, IChannelOrderEventRepository events, IChannelRoomMapRepository maps, IChannelConnectionRepository connections)
    {
        _orders = orders;
        _events = events;
        _maps = maps;
        _connections = connections;
    }

    public async Task RequeueMissingRoomMapAsync(CancellationToken ct = default)
    {
        var mapped = (await _maps.GetAllAsync(x => x.Id > 0, ct)).Select(x => x.ChannelRoomCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        await RequeueAsync(ChannelOrderReasons.MissingRoomMap, x => ChannelOrderNormalizer.Read(x.Content).Rooms.All(r => mapped.Contains(r.RoomCode)), "Loại phòng đã ghép, áp lại", ct);
    }

    public async Task RequeueMissingDefaultsAsync(CancellationToken ct = default)
    {
        var connection = await _connections.GetRowAsync(ct);
        if (connection is not { BookingStatusId: not null, PartnerId: not null, PaymentId: not null })
            return;
        await RequeueAsync(ChannelOrderReasons.MissingDefaults, _ => true, "Đã chọn mặc định của đơn kênh, áp lại", ct);
    }

    private async Task RequeueAsync(string reason, Func<ChannelOrder, bool> ready, string note, CancellationToken ct)
    {
        var now = AppClock.Now;
        // Còn hạn giữ = người đang «Đã xử lý tay» / «Bỏ qua» đơn đó ⇒ không lấy của họ.
        var ids = (await _orders.GetAllAsync(x => x.Status == EChannelOrderStatus.NeedAction && x.ReasonCode == reason && (x.NextAttemptAt == null || x.NextAttemptAt <= now), ct))
            .Where(ready).Select(x => x.Id).ToList();
        if (ids.Count == 0)
            return;
        foreach (var id in ids)
        {
            var row = (await _orders.FirstOrDefaultAsync(x => x.Id == id, false, ct))!;
            row.Status = EChannelOrderStatus.Pending;
            row.ReasonCode = null;
            row.ReasonMessage = null;
            row.Attempts = 0;
            row.NextAttemptAt = null;
            row.UpdatedDate = now;
            row.UpdatedUser = 0;
            await _events.AddAsync(new ChannelOrderEvent { ChannelOrderId = id, Action = ChannelOrderActions.Retry, Note = note, CreatedDate = now, CreatedUser = 0 }, ct);
        }

        await _orders.SaveChangesAsync(ct);
    }
}
