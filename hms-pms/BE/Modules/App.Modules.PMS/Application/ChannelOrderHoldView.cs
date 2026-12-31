using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Bản cài <see cref="IChannelOrderHoldView"/>. Chỉ đọc.</summary>
public sealed class ChannelOrderHoldView : IChannelOrderHoldView
{
    private readonly IChannelOrderRepository _orders;
    private readonly IChannelRoomMapRepository _maps;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IRoomRepository _rooms;

    public ChannelOrderHoldView(IChannelOrderRepository orders, IChannelRoomMapRepository maps, IReservationRepository reservations,
        IReservationRoomRepository reservationRooms, IRoomRepository rooms)
    {
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _orders = orders;
        _maps = maps;
        _reservations = reservations;
    }

    public async Task<List<ChannelOrderHold>> GetAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var first = from.Date;
        var last = to.Date;
        var rows = (await _orders.GetAllAsync(x => (x.Status == EChannelOrderStatus.Pending || x.Status == EChannelOrderStatus.NeedAction || x.Status == EChannelOrderStatus.Failed)
            && x.NotificationType != EChannelNotificationType.Cancelled && x.ArrivalDate <= last && x.DepartureDate > first, ct)).ToList();
        if (rows.Count == 0)
            return [];

        var codes = rows.Select(x => x.ChannelOrderCode).Distinct().ToList();
        // Phần đặt phòng cùng mã đang THẬT SỰ giữ (Booked / In-house): tồn phòng đã trừ rồi nên đơn chỉ giữ phần còn thiếu. Đặt phòng đã huỷ / đã trả không trừ gì.
        var held = await HeldAsync(codes, first, last, ct);
        var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).GroupBy(x => x.ChannelRoomCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().RoomTypeId, StringComparer.OrdinalIgnoreCase);

        var holds = new List<ChannelOrderHold>();
        foreach (var order in rows.OrderBy(x => x.Id))
        {
            var perType = ChannelOrderNormalizer.Read(order.Content).Rooms.Where(x => x.Quantity > 0 && maps.ContainsKey(x.RoomCode))
                .GroupBy(x => maps[x.RoomCode]).Select(g => (Type: g.Key, Rooms: g.Sum(x => x.Quantity))).ToList();
            var start = order.ArrivalDate.Date > first ? order.ArrivalDate.Date : first;
            for (var night = start; night < order.DepartureDate.Date && night <= last; night = night.AddDays(1))
            {
                foreach (var (type, wanted) in perType)
                {
                    var key = (order.ChannelOrderCode.ToUpperInvariant(), type, night);
                    var covered = Math.Min(wanted, held.GetValueOrDefault(key));
                    if (covered > 0)
                        held[key] -= covered;
                    if (wanted > covered)
                        holds.Add(new ChannelOrderHold(order.Id, order.ChannelOrderCode, order.SourceName, order.Status, type, night, wanted - covered));
                }
            }
        }

        return holds;
    }

    /// <summary>Số phòng đang giữ theo (mã đơn, loại phòng, đêm); phòng đã gán tính theo loại của phòng đó, thuê giờ không tính.</summary>
    private async Task<Dictionary<(string Code, int Type, DateTime Night), int>> HeldAsync(List<string> codes, DateTime first, DateTime last, CancellationToken ct)
    {
        var held = new Dictionary<(string, int, DateTime), int>();
        var bookings = (await _reservations.GetAllAsync(x => x.OnlineCode != null && codes.Contains(x.OnlineCode), ct)).ToDictionary(x => x.Id, x => x.OnlineCode!.ToUpperInvariant());
        if (bookings.Count == 0)
            return held;
        var ids = bookings.Keys.ToList();
        var lines = await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId) && x.RentalType != ERentalType.Hour
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
        var assigned = lines.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var types = assigned.Count == 0 ? [] : (await _rooms.GetAllAsync(x => assigned.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.RoomTypeId);
        foreach (var line in lines)
        {
            var type = line.RoomId is { } id && types.TryGetValue(id, out var actual) ? actual : line.RoomTypeId;
            var start = line.CheckInTime.Date;
            var stop = start == line.CheckOutTime.Date ? start.AddDays(1) : line.CheckOutTime.Date;
            for (var night = start > first ? start : first; night < stop && night <= last; night = night.AddDays(1))
            {
                var key = (bookings[line.ReservationId], type, night);
                held[key] = held.GetValueOrDefault(key) + 1;
            }
        }

        return held;
    }
}
