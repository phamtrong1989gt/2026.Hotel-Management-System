using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IReservationAvailability"/> bằng các repository có phạm vi (không đụng DbContext). Tính trong bộ nhớ trên tập phòng / khoá / phòng-đơn của KHÁCH SẠN đang mở.</summary>
public sealed class ReservationAvailability : IReservationAvailability
{
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IZoneRepository _zones;
    private readonly IRoomBlockRepository _blocks;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly ITimeSystemView _timeSystem;

    /// <summary>Hàm làm gì: khởi tạo. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="rooms">Phòng.</param>
    /// <param name="roomTypes">Loại phòng.</param>
    /// <param name="zones">Khu vực.</param>
    /// <param name="blocks">Khoá phòng.</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="timeSystem">VW-01.</param>
    public ReservationAvailability(IRoomRepository rooms, IRoomTypeRepository roomTypes, IZoneRepository zones, IRoomBlockRepository blocks, IReservationRoomRepository reservationRooms, ITimeSystemView timeSystem)
    {
        _rooms = rooms;
        _roomTypes = roomTypes;
        _zones = zones;
        _blocks = blocks;
        _reservationRooms = reservationRooms;
        _timeSystem = timeSystem;
    }

    /// <inheritdoc />
    public async Task<List<ReservationAvailabilityDTO>> GetByRoomTypeAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var rows = await GetNightlyAsync(roomTypeId, from, to, ct);
        return rows.GroupBy(x => x.RoomTypeId)
            .Select(g => g.OrderBy(x => x.Available).First())
            .Select(x => new ReservationAvailabilityDTO { RoomTypeId = x.RoomTypeId, RoomTypeName = x.RoomTypeName, GuestNumber = x.GuestNumber, TotalRooms = x.TotalRooms, HeldRooms = x.HeldRooms, Available = x.Available })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<ReservationNightAvailabilityDTO>> GetNightlyAsync(int? roomTypeId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var types = await _roomTypes.GetAllAsync(x => x.Status && (roomTypeId == null || x.Id == roomTypeId), ct);
        if (types.Count == 0)
            return [];
        var rentalZoneIds = (await _zones.GetAllAsync(x => x.Type == EZoneType.Hotel, ct)).Select(x => x.Id).ToHashSet();
        var rooms = (await _rooms.GetAllAsync(x => x.Status, ct)).Where(x => rentalZoneIds.Contains(x.ZoneId)).ToList();
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date ?? from.Date;
        var roomIds = rooms.Select(x => x.Id).ToList();
        var blocks = (await _blocks.GetAllAsync(x => roomIds.Contains(x.RoomId), ct)).Where(x => IsEffectiveOver(x, from, to, systemDate)).ToList();
        var held = await _reservationRooms.GetAllAsync(x => (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin)
            && x.CheckInTime < to.Date.AddDays(1) && x.CheckOutTime >= from.Date, ct);
        var roomType = rooms.ToDictionary(x => x.Id, x => x.RoomTypeId);

        var nights = Enumerable.Range(0, Math.Max((to.Date - from.Date).Days, 1)).Select(i => from.Date.AddDays(i)).ToList();
        var result = new List<ReservationNightAvailabilityDTO>();
        foreach (var type in types.OrderBy(x => x.Order).ThenBy(x => x.Name))
            foreach (var night in nights)
            {
                var next = night.AddDays(1);
                var total = rooms.Count(r => r.RoomTypeId == type.Id && !blocks.Any(b => b.RoomId == r.Id && BlockCovers(b, night, next, systemDate)));
                var count = held.Count(h => (h.RoomId is { } id && roomType.TryGetValue(id, out var actual) ? actual : h.RoomTypeId) == type.Id && HeldCovers(h, night, next));
                result.Add(new ReservationNightAvailabilityDTO { RoomTypeId = type.Id, RoomTypeName = type.Name, GuestNumber = type.GuestNumber, Night = night, TotalRooms = total, HeldRooms = count, Available = total - count });
            }

        return result;
    }

    /// <inheritdoc />
    public async Task<ReservationRoom?> FindConflictAsync(int roomId, DateTime from, DateTime to, int excludeReservationRoomId, int bufferMinutes, CancellationToken ct = default)
    {
        var candidates = await _reservationRooms.GetAllAsync(x => x.RoomId == roomId && x.Id != excludeReservationRoomId
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
        return candidates.OrderBy(x => x.CheckInTime).FirstOrDefault(x => ReservationRules.Overlaps(from, to, x.CheckInTime, x.CheckOutTime, bufferMinutes));
    }

    /// <inheritdoc />
    public async Task<RoomBlock?> FindBlockAsync(int roomId, DateTime from, DateTime to, DateTime systemDate, CancellationToken ct = default)
    {
        var blocks = await _blocks.GetAllAsync(x => x.RoomId == roomId, ct);
        return blocks.OrderBy(x => x.StartDate).FirstOrDefault(x => IsEffectiveOver(x, from, to, systemDate));
    }

    private static bool IsEffectiveOver(RoomBlock block, DateTime from, DateTime to, DateTime systemDate)
    {
        var effFrom = RoomBlockRules.EffectiveFrom(block.StartDate);
        var effTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, systemDate);
        if (effTo is { } end && end <= effFrom)
            return false;   // hiệu lực rỗng không chặn (R-06-03-9)
        return effFrom < to && (effTo is null || from < effTo);
    }

    private static bool BlockCovers(RoomBlock block, DateTime night, DateTime next, DateTime systemDate)
        => IsEffectiveOver(block, night, next, systemDate);

    private static bool HeldCovers(ReservationRoom room, DateTime night, DateTime next)
        => room.CheckInTime.Date == room.CheckOutTime.Date ? room.CheckInTime.Date == night : room.CheckInTime < next && room.CheckOutTime.Date > night;
}
