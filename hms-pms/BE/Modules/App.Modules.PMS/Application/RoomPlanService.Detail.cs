using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Bảng chi tiết phòng M3 (F-05-02 R-05-02-25…28) — chỉ đọc; KHÔNG nút Khoá / Mở khoá; KHÔNG số giấy tờ (R-05-02-12).</summary>
public partial class RoomPlanService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Guard] Phòng khách sạn khác ⇒ <c>ExistsInSameHotelAsync</c> ném 403 (R-05-02-1); không còn, hoặc ngoài tập cho thuê mà không còn phòng-đơn Booked / Checkin ⇒ «Dữ liệu không tồn tại».
    /// [Rule] Họ tên khách CHƯA rời của phòng-đơn quyết định đọc qua VW-21 của MOD-06 (<see cref="IReservationService.GetRoomGuests"/>), chỉ lấy họ tên (R-05-02-26; decisions #7).
    /// </remarks>
    public async Task<APIResponse<RoomPlanRoomDetailDTO>> GetRoomDetail(int id, CancellationToken ct = default)
    {
        try
        {
            if (await SystemDateAsync(ct) is not { } d)
                return Fail<RoomPlanRoomDetailDTO>(RoomPlanRules.MsgNoSystemDate);
            if (!await _rooms.ExistsInSameHotelAsync(id, ct) || await _rooms.GetByIdAsync(id, cancellationToken: ct) is not { } room)
                return Fail<RoomPlanRoomDetailDTO>(RoomPlanRules.MsgNotFound);

            var zones = await HotelZonesAsync(ct);
            ERoomPlanOutOfSetReason? outOfSet = null;
            if (!room.Status || zones.All(z => z.Id != room.ZoneId))
            {
                var open = await _reservationRooms.AnyAsync(x => x.RoomId == room.Id
                    && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
                if (!open)
                    return Fail<RoomPlanRoomDetailDTO>(RoomPlanRules.MsgNotFound);
                outOfSet = room.Status ? ERoomPlanOutOfSetReason.NonHotelZone : ERoomPlanOutOfSetReason.Inactive;
            }

            var (states, blocks) = await LoadStatesAsync([room], d, d, ct);
            var state = states[0];
            var reservationIds = state.Deciding.Select(x => x.ReservationId).Distinct().ToList();
            var reservations = (await _reservations.GetAllAsync(x => reservationIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var partnerIds = reservations.Values.Select(x => x.PartnerId).Distinct().ToList();
            var partners = (await _partners.GetAllAsync(x => partnerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            var noteIds = (await _roomNotes.GetByRoomAsync(room.Id, ct)).Select(x => x.AdvancedNoteId).Distinct().ToList();
            var notes = noteIds.Count == 0 ? [] : (await _advancedNotes.GetAllAsync(x => noteIds.Contains(x.Id), ct)).Select(x => x.Name).OrderBy(x => x, StringComparer.CurrentCulture).ToList();

            var lines = new List<RoomPlanDetailReservationDTO>();
            foreach (var stay in state.Deciding)
            {
                var reservation = reservations.GetValueOrDefault(stay.ReservationId);
                lines.Add(new RoomPlanDetailReservationDTO
                {
                    ReservationRoomId = stay.Id, ReservationId = stay.ReservationId, BookingReference = reservation?.BookingReference ?? string.Empty,
                    PartnerName = reservation is null ? null : partners.GetValueOrDefault(reservation.PartnerId), OrdererFullName = reservation?.OrdererFullName,
                    Status = stay.Status, RentalType = stay.RentalType, CheckInTime = stay.CheckInTime, CheckOutTime = stay.CheckOutTime,
                    GuestNames = await GuestNamesAsync(stay.Id, ct), NeedsReassign = RoomPlanRules.NeedsReassign(stay, blocks, d),
                });
            }

            return APIResponseWith<RoomPlanRoomDetailDTO>.StatusOk(new RoomPlanRoomDetailDTO
            {
                Id = room.Id, Code = room.Code,
                RoomTypeName = (await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct))?.Name,
                ZoneName = (await _zones.FirstOrDefaultAsync(x => x.Id == room.ZoneId, cancellationToken: ct))?.Name,
                FloorName = (await _floors.FirstOrDefaultAsync(x => x.Id == room.FloorId, cancellationToken: ct))?.Name,
                Status = state.Status, DisplayStatus = state.DisplayStatus, HousekeepingStatus = room.HousekeepingStatus, HousekeepingNote = room.HousekeepingNote,
                HousekeepingUpdatedAt = room.HousekeepingUpdatedAt, ArrivalToday = state.ArrivalToday, OutOfSetReason = outOfSet, AdvancedNoteNames = notes, Reservations = lines,
                Block = state.Block is { } block ? Span(block, d) : null,
            });
        }
        catch (Exception ex) { return Handle<RoomPlanRoomDetailDTO>(ex); }
    }

    /// <summary>Hàm làm gì: họ tên khách CHƯA rời của một phòng-đơn qua VW-21 của MOD-06 — chỉ họ tên, KHÔNG số giấy tờ (R-05-02-12, 26). Đọc lỗi ⇒ danh sách rỗng. Tác dụng phụ: đọc CSDL qua dịch vụ Đặt phòng.</summary>
    private async Task<List<string>> GuestNamesAsync(int reservationRoomId, CancellationToken ct)
    {
        var response = await _reservationService.GetRoomGuests(reservationRoomId, ct);
        if (!response.Status || response.Data is null)
            return [];
        return response.Data.Guests.Where(x => x.CheckOutTime is null && !string.IsNullOrWhiteSpace(x.FullName)).Select(x => x.FullName!).ToList();
    }
}
