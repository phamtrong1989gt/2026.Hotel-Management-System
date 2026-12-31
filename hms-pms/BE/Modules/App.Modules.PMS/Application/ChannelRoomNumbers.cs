using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản cài <see cref="IChannelRoomNumbers"/>. Quỹ phòng và đang giữ chỗ lấy từ <see cref="IReservationAvailability"/> tính tại lúc gọi (A-210); trừ thêm đơn kênh chưa vào đặt phòng (R-16-07-19) và số giữ lại.
/// <para>[Rule] Danh sách phòng giữ chỗ dùng ĐÚNG điều kiện của <see cref="ReservationStockMath.Nightly"/> để tổng dòng khớp số (R-16-05-10).</para>
/// </summary>
public sealed class ChannelRoomNumbers : IChannelRoomNumbers
{
    private readonly IChannelRoomMapRepository _maps;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IRoomRepository _rooms;
    private readonly IZoneRepository _zones;
    private readonly IRoomBlockRepository _blocks;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRepository _reservations;
    private readonly IChannelOrderRepository _orders;
    private readonly IReservationAvailability _availability;
    private readonly IChannelOrderHoldView _orderHolds;
    private readonly ITimeSystemView _timeSystem;

    public ChannelRoomNumbers(IChannelRoomMapRepository maps, IRoomTypeRepository roomTypes, IRoomRepository rooms, IZoneRepository zones, IRoomBlockRepository blocks,
        IReservationRoomRepository reservationRooms, IReservationRepository reservations, IChannelOrderRepository orders, IReservationAvailability availability,
        IChannelOrderHoldView orderHolds, ITimeSystemView timeSystem)
    {
        _maps = maps;
        _roomTypes = roomTypes;
        _rooms = rooms;
        _zones = zones;
        _blocks = blocks;
        _reservationRooms = reservationRooms;
        _reservations = reservations;
        _orders = orders;
        _availability = availability;
        _orderHolds = orderHolds;
        _timeSystem = timeSystem;
    }

    public async Task<ChannelRoomNumberSet?> GetAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        if (await _timeSystem.GetAsync(ct) is not { } system)
            return null;
        var first = from.Date;
        var end = to.Date.AddDays(1);
        var (rooms, unmapped, _) = await RoomsAsync(ct);
        if (rooms.Count == 0)
            return new ChannelRoomNumberSet(system.Date.Date, rooms, [], unmapped);

        // Giữ chỗ của đơn kênh đọc TRƯỚC tồn phòng: đơn vào đặt phòng giữa hai lần đọc thì bị trừ hai lần (số thấp), không bao giờ không trừ lần nào.
        var orderHolds = (await _orderHolds.GetAsync(first, to.Date, ct)).GroupBy(x => (x.RoomTypeId, x.Night.Date)).ToDictionary(x => x.Key, x => x.Sum(h => h.Rooms));
        var nightly = await _availability.GetNightlyAsync(null, first, end, ct);
        // Loại đã ngừng không nằm trong lượt đọc chung: đọc riêng để khung giữ chỗ vẫn khớp số.
        foreach (var room in rooms.Where(x => x.Inactive))
            nightly.AddRange(await _availability.GetNightlyAsync(room.RoomTypeId, first, end, ct));
        var available = nightly.ToDictionary(x => (x.RoomTypeId, x.Night.Date));

        var numbers = new List<ChannelRoomNumber>();
        foreach (var room in rooms)
        {
            for (var night = first; night < end; night = night.AddDays(1))
            {
                if (!available.TryGetValue((room.RoomTypeId, night), out var stock))
                    continue;
                var channel = orderHolds.GetValueOrDefault((room.RoomTypeId, night));
                var free = stock.Available - channel;
                numbers.Add(new ChannelRoomNumber(room.RoomTypeId, night, room.Total, room.Total - stock.TotalRooms, stock.HeldRooms, channel, room.Reserve, free,
                    room.Inactive ? 0 : Math.Max(0, free - room.Reserve)));
            }
        }

        return new ChannelRoomNumberSet(system.Date.Date, rooms, numbers, unmapped);
    }

    public async Task<ChannelNightHolds?> GetHoldsAsync(int roomTypeId, DateTime night, CancellationToken ct = default)
    {
        var day = night.Date;
        var set = await GetAsync(day, day, ct);
        var room = set?.Rooms.FirstOrDefault(x => x.RoomTypeId == roomTypeId);
        var number = set?.Numbers.FirstOrDefault(x => x.RoomTypeId == roomTypeId);
        if (set is null || room is null || number is null)
            return null;

        var (_, _, usable) = await RoomsAsync(ct);
        var byId = usable.ToDictionary(x => x.Id);
        var next = day.AddDays(1);
        var sys = set.SystemDate;
        var lines = new List<ChannelHoldLine>();

        var typeRoomIds = usable.Where(x => x.RoomTypeId == roomTypeId).Select(x => x.Id).ToList();
        var reach = next.AddDays(1);
        var blocks = await _blocks.GetAllAsync(x => typeRoomIds.Contains(x.RoomId) && x.StartDate < reach, ct);
        foreach (var group in blocks.Where(x => ReservationStockMath.BlockEffectiveOver(x, day, next, sys)).GroupBy(x => x.RoomId).OrderBy(x => byId[x.Key].Code))
        {
            var block = group.OrderBy(x => x.StartDate).First();
            lines.Add(new ChannelHoldLine(ChannelHoldKind.Blocked, byId[group.Key].Code, string.Empty, block.Reason, block.StartDate.Date, (block.ActualEndDate ?? block.PlannedEndDate)?.Date));
        }

        var overdueNight = day == sys;
        var held = await _reservationRooms.GetAllAsync(x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin) && x.RentalType != ERentalType.Hour
            && ((x.CheckInTime < next && x.CheckOutTime >= day) || (overdueNight && x.Status == EReservationRoomStatus.Checkin && x.CheckOutTime < next)), ct);
        var businessNow = _availability.BusinessNow(sys);
        var staying = held.Where(x =>
        {
            var type = x.RoomId is { } id && byId.TryGetValue(id, out var actual) ? actual.RoomTypeId : x.RoomTypeId;
            if (type != roomTypeId)
                return false;
            var start = x.CheckInTime.Date;
            var stop = start == x.CheckOutTime.Date ? start.AddDays(1) : x.CheckOutTime.Date;
            return (start <= day && day < stop) || (overdueNight && ReservationStockMath.IsOverdueStay(x, businessNow));
        }).ToList();
        if (staying.Count > 0)
        {
            var ids = staying.Select(x => x.ReservationId).Distinct().ToList();
            var reservations = (await _reservations.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            foreach (var line in staying.OrderBy(x => x.RoomId is null).ThenBy(x => x.CheckInTime).ThenBy(x => x.Id))
            {
                reservations.TryGetValue(line.ReservationId, out var reservation);
                var guest = string.IsNullOrWhiteSpace(reservation?.OrdererFullName) ? reservation?.BookingName : reservation.OrdererFullName;
                lines.Add(new ChannelHoldLine(line.Status == EReservationRoomStatus.Checkin ? ChannelHoldKind.InHouse : ChannelHoldKind.Booked,
                    line.RoomId is { } id && byId.TryGetValue(id, out var assigned) ? assigned.Code : null, reservation?.BookingReference ?? string.Empty, guest,
                    line.CheckInTime.Date, line.CheckOutTime.Date));
            }
        }

        var waiting = (await _orderHolds.GetAsync(day, day, ct)).Where(x => x.RoomTypeId == roomTypeId && x.Night.Date == day).ToList();
        if (waiting.Count > 0)
        {
            var orderIds = waiting.Select(x => x.ChannelOrderId).Distinct().ToList();
            var orders = (await _orders.GetAllAsync(x => orderIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            foreach (var hold in waiting)
            {
                orders.TryGetValue(hold.ChannelOrderId, out var order);
                for (var i = 0; i < hold.Rooms; i++)
                    lines.Add(new ChannelHoldLine(ChannelHoldKind.ChannelOrder, null, hold.ChannelOrderCode, order?.GuestName, order?.ArrivalDate.Date ?? day, order?.DepartureDate.Date));
            }
        }

        return new ChannelNightHolds(room, number, lines);
    }

    /// <summary>Loại đã ghép (theo thứ tự loại phòng), tên loại đang bán chưa ghép, và các phòng tính vào quỹ (cùng điều kiện của VW-02).</summary>
    private async Task<(List<ChannelRoomInfo> Mapped, List<string> Unmapped, List<Room> Usable)> RoomsAsync(CancellationToken ct)
    {
        var maps = (await _maps.GetAllAsync(x => x.Id > 0, ct)).ToDictionary(x => x.RoomTypeId);
        var types = (await _roomTypes.GetAllAsync(x => x.Id > 0, ct)).OrderBy(x => x.Order).ThenBy(x => x.Name).ToList();
        var rental = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToHashSet();
        var usable = (await _rooms.GetAllAsync(x => x.Status, ct)).Where(x => rental.Contains(x.ZoneId)).ToList();
        var counts = usable.GroupBy(x => x.RoomTypeId).ToDictionary(x => x.Key, x => x.Count());

        var mapped = types.Where(x => maps.ContainsKey(x.Id))
            .Select(x => new ChannelRoomInfo(x.Id, x.Name, maps[x.Id].ChannelRoomCode, maps[x.Id].ChannelRoomName, counts.GetValueOrDefault(x.Id), maps[x.Id].ReserveRooms, !x.Status))
            .ToList();
        var unmapped = types.Where(x => !maps.ContainsKey(x.Id) && x.Status && counts.GetValueOrDefault(x.Id) > 0).Select(x => x.Name).ToList();
        return (mapped, unmapped, usable);
    }
}
