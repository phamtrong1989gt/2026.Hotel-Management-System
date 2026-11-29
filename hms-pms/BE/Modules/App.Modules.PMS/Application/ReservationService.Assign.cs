using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Xếp phòng — K04 <c>AssignRoom</c> (F-06-03, TX-02) và danh sách phòng trống.</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Phòng-đơn PHẢI đang Booked, không có đường đưa <c>RoomId</c> về trống (R-06-03-3, -5). Kiểm theo THỨ TỰ R-06-03-4, dừng ở lỗi đầu: phòng của khách sạn → đang Sử dụng → cùng loại → không khoá hiệu lực → không trùng lịch (INV-15, kèm đệm CF-17).
    /// [Rule] TX-02 (R-06-03-10): khoá chia sẻ <c>TimeSystem</c> → khoá phòng (mới và <c>ExpectedRoomId</c>, Id tăng dần) → khoá <c>ReservationRoom</c>; so <c>ExpectedStatus</c> và <c>ExpectedRoomId</c> (lệch ⇒ <c>ERR-STATE</c>, lưu theo <c>RequestId</c>); <c>ERR-ROOM</c> / <c>ERR-BUSY</c> KHÔNG lưu.
    /// [Side-effect] UPDATE <c>ReservationRoom.RoomId</c>, <c>UpdatedDate/User</c>; UPDATE <c>RoomId</c> các dòng giá hiệu lực từ ngày hệ thống; nhật ký <c>AssignRoom</c>; EV-02. Không ghi <c>RoomMoveHistory</c>, <c>Room</c>, <c>Status</c>.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> AssignRoom(AssignRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunAssignAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunAssignAsync(string requestId, AssignRoomCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.RoomId is not > 0)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), ReservationRules.MsgRoomRequired);
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var roomIds = new[] { model.RoomId.Value, before.RoomId ?? 0, model.ExpectedRoomId ?? 0 }.Where(x => x > 0).ToList();
        await _rowLock.LockRoomsAsync(roomIds, RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var current = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        if (current.Status != EReservationRoomStatus.Booked)
            return model.ExpectedStatus == current.Status
                ? Stop<ReservationRoomSaveResultDTO>("NOT_ASSIGNABLE", ReservationRules.MsgNotAssignable)
                : State<ReservationRoomSaveResultDTO>();
        if (model.ExpectedStatus != EReservationRoomStatus.Booked || model.ExpectedRoomId != current.RoomId)
            return State<ReservationRoomSaveResultDTO>();

        var targetId = model.RoomId.Value;
        await _rooms.RequireSameHotelAsync(targetId, ct);
        var target = await _rooms.FirstOrDefaultAsync(x => x.Id == targetId, cancellationToken: ct);
        if (target is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), ReservationRules.MsgRoomOtherHotel);
        if (!target.Status)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), string.Format(ReservationRules.MsgRoomInactive, target.Code));
        if (target.RoomTypeId != current.RoomTypeId)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), string.Format(ReservationRules.MsgRoomType, target.Code));
        if (await _availability.FindBlockAsync(target.Id, current.CheckInTime, current.CheckOutTime, systemDate, ct) is { } block)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId),
                string.Format(ReservationRules.MsgRoomBlocked, target.Code, block.Reason, ReservationRules.ShowDate(current.CheckInTime), ReservationRules.ShowDate(current.CheckOutTime)));

        var hotel = (await CurrentHotelAsync(ct))!;
        if (await _availability.FindConflictAsync(target.Id, current.CheckInTime, current.CheckOutTime, current.Id, hotel.CleaningBufferMinutes, ct) is { } conflict)
        {
            var holder = await _reservations.FirstOrDefaultAsync(x => x.Id == conflict.ReservationId, cancellationToken: ct);
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeErrRoom, $"{ReservationRules.MsgRoomTaken} ({holder?.BookingReference})");
        }

        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == current.ReservationId, cancellationToken: ct))!;
        var oldRoomId = current.RoomId;
        if (oldRoomId != target.Id)
        {
            current.RoomId = target.Id;
            current.UpdatedDate = AppClock.Now;
            current.UpdatedUser = _currentUser.UserId;
            _reservationRooms.Update(current);
            await _reservationRooms.SaveChangesAsync(ct);

            var effective = await _prices.GetAllAsync(x => x.ReservationRoomId == current.Id && x.IsEffective && x.Date >= systemDate.Date, ct);
            foreach (var price in effective)
            {
                price.RoomId = target.Id;
                _prices.Update(price);
            }

            if (effective.Count > 0)
                await _prices.SaveChangesAsync(ct);

            var oldCode = oldRoomId is { } old ? (await _rooms.FirstOrDefaultAsync(x => x.Id == old, cancellationToken: ct))?.Code : null;
            await LogAsync(reservation.Id, $"AssignRoom: phòng-đơn {current.Id} của đơn {reservation.BookingReference}: RoomId: {ChangeLogText.Quote(oldCode)} → {ChangeLogText.Quote(target.Code)}"
                + (effective.Count > 0 ? $"; đổi phòng của {effective.Count} dòng giá" : string.Empty));
            await _events.PublishAsync(new ReservationRoomAssignedEvent(hotel.Id, reservation.Id, current.Id, target.Id, current.CheckInTime, current.CheckOutTime), ct);
        }

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = current.Id, ReservationId = reservation.Id, Status = current.Status, RoomId = current.RoomId };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Phòng thoả R-06-03-4 (đang Sử dụng, cùng loại, không khoá hiệu lực, không trùng lịch); sắp theo <c>Floor.Order</c>, <c>Room.Order</c>, mã. Đơn có từ 2 phòng-đơn: phòng thông nhau với một phòng trống khác xếp ĐẦU kèm nhãn (chỉ ưu tiên hiển thị). Không ghi.</remarks>
    public async Task<APIResponse<ReservationEmptyRoomsDTO>> GetEmptyRooms(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var current = await FindRoomAsync(reservationRoomId, true, ct);
            if (current is null)
                return APIResponseWith<ReservationEmptyRoomsDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (current.Status != EReservationRoomStatus.Booked)
                return APIResponseWith<ReservationEmptyRoomsDTO>.WithMessage(false, ReservationRules.MsgStateChanged);

            var systemDate = (await _timeSystem.GetAsync(ct))?.Date ?? current.CheckInTime.Date;
            var hotel = (await CurrentHotelAsync(ct))!;
            var candidates = await _rooms.GetAllAsync(x => x.Status && x.RoomTypeId == current.RoomTypeId, ct);
            var ids = candidates.Select(x => x.Id).ToList();
            var holders = ids.Count == 0 ? [] : await _reservationRooms.GetAllAsync(x => x.RoomId != null && ids.Contains(x.RoomId.Value) && x.Id != current.Id
                && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);

            var free = new List<Room>();
            foreach (var room in candidates)
            {
                var busy = holders.Any(h => h.RoomId == room.Id && ReservationRules.Overlaps(current.CheckInTime, current.CheckOutTime, h.CheckInTime, h.CheckOutTime, hotel.CleaningBufferMinutes));
                if (!busy && await _availability.FindBlockAsync(room.Id, current.CheckInTime, current.CheckOutTime, systemDate, ct) is null)
                    free.Add(room);
            }

            var floorIds = free.Select(x => x.FloorId).Distinct().ToList();
            var floors = floorIds.Count == 0 ? [] : (await _floors.GetAllAsync(x => floorIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var zoneIds = free.Select(x => x.ZoneId).Distinct().ToList();
            var zones = zoneIds.Count == 0 ? [] : (await _zones.GetAllAsync(x => zoneIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            var siblings = await _reservationRooms.CountAsync(x => x.ReservationId == current.ReservationId, ct);
            var freeIds = free.Select(x => x.Id).ToHashSet();
            var connected = siblings >= 2 && freeIds.Count > 0
                ? (await _connections.GetAllAsync(x => freeIds.Contains(x.RoomId) && freeIds.Contains(x.ConnectedRoomId), ct)).Select(x => x.RoomId).ToHashSet()
                : [];

            var rooms = free
                .OrderByDescending(x => connected.Contains(x.Id))
                .ThenBy(x => floors.TryGetValue(x.FloorId, out var floor) ? floor.Order : int.MaxValue).ThenBy(x => x.Order).ThenBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x => new ReservationEmptyRoomDTO
                {
                    RoomId = x.Id, Code = x.Code, FloorName = floors.TryGetValue(x.FloorId, out var f) ? f.Name : null, ZoneName = zones.GetValueOrDefault(x.ZoneId),
                    HousekeepingStatus = x.HousekeepingStatus, IsConnected = connected.Contains(x.Id),
                }).ToList();
            return APIResponseWith<ReservationEmptyRoomsDTO>.StatusOk(new ReservationEmptyRoomsDTO
            {
                ReservationRoomId = current.Id, CurrentRoomId = current.RoomId, Rooms = rooms, Message = rooms.Count == 0 ? ReservationRules.MsgNoEmptyRooms : null,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationEmptyRoomsDTO>(ex); }
    }
}
