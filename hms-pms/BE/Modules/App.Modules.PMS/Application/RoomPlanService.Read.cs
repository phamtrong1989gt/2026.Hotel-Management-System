using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của Sơ đồ phòng (F-05-01 / F-05-02): ngữ cảnh, ô đếm + nhóm, phòng của một nhóm, lịch (công suất + chưa gán phòng), tìm phòng. Số truy vấn mỗi lệnh là HẰNG SỐ (R-05-01-14, 25; DC-14).</summary>
public partial class RoomPlanService
{
    /// <inheritdoc />
    public async Task<APIResponse<RoomPlanContextDTO>> GetContext(CancellationToken ct = default)
    {
        try
        {
            var d = await SystemDateAsync(ct);
            var zones = (await HotelZonesAsync(ct)).OrderBy(x => x.Code, StringComparer.Ordinal).ToList();
            var zoneIds = zones.Select(x => x.Id).ToList();
            var floors = await _floors.GetAllAsync(x => zoneIds.Contains(x.ZoneId), ct);
            var types = await _roomTypes.GetAllAsync(x => x.Status, ct);
            var hotel = await CurrentHotelAsync(ct);
            return APIResponseWith<RoomPlanContextDTO>.StatusOk(new RoomPlanContextDTO
            {
                SystemDate = d,
                DefaultFromDate = d?.AddDays(RoomPlanRules.DefaultFromOffsetDays),
                MinFromDate = d?.AddDays(-RoomPlanRules.MaxShiftDays),
                MaxFromDate = d?.AddDays(RoomPlanRules.MaxShiftDays),
                AllowedDays = [.. RoomPlanRules.AllowedDays],
                PageSize = RoomPlanRules.PageSize,
                RefreshSeconds = RoomPlanRules.RefreshSeconds,
                MaxRoomsPerReservation = Math.Max(1, hotel?.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation),
                RoomTypes = types.OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal)
                    .Select(x => new RoomPlanOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, GuestNumber = x.GuestNumber }).ToList(),
                Zones = zones.Select(x => new RoomPlanOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                Floors = floors.OrderBy(x => x.Order).ThenBy(x => x.Name, StringComparer.Ordinal)
                    .Select(x => new RoomPlanFloorOptionDTO { Id = x.Id, ZoneId = x.ZoneId, Name = x.Name, Order = x.Order }).ToList(),
            });
        }
        catch (Exception ex) { return Handle<RoomPlanContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Ô đếm trên MỌI phòng thuộc tập hiển thị sau lọc khu / tầng / loại — KHÔNG phụ thuộc hộp chọn, nhóm đang mở hay Mã đặt phòng (R-05-01-25, R-05-02-17, OQ-M05-015). Ba truy vấn cố định + một cho nhóm ngoài tập.</remarks>
    public async Task<APIResponse<RoomPlanSummaryDTO>> GetSummary(RoomPlanFilterQuery query, CancellationToken ct = default)
    {
        try
        {
            if (await SystemDateAsync(ct) is not { } d)
                return Fail<RoomPlanSummaryDTO>(RoomPlanRules.MsgNoSystemDate);
            if ((query.BookingReference ?? string.Empty).Trim().Length > RoomPlanRules.BookingReferenceMax)
                return Fail<RoomPlanSummaryDTO>(RoomPlanRules.MsgBookingReferenceTooLong, nameof(query.BookingReference));

            var zones = await HotelZonesAsync(ct);
            var rooms = await VisibleRoomsAsync(query, zones, null, ct);
            var (states, _) = await LoadStatesAsync(rooms, d, d, ct);
            var floors = (await _floors.GetByIdsAsync(rooms.Select(x => x.FloorId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
            var zoneById = zones.ToDictionary(x => x.Id);
            var booking = await BookingRoomIdsAsync(query.BookingReference, ct);

            var groups = rooms.GroupBy(x => (x.ZoneId, x.FloorId)).Select(g =>
            {
                var zone = zoneById[g.Key.ZoneId];
                var floor = floors.GetValueOrDefault(g.Key.FloorId);
                return new RoomPlanGroupDTO
                {
                    ZoneId = zone.Id, ZoneCode = zone.Code, ZoneName = zone.Name, FloorId = g.Key.FloorId, FloorName = floor?.Name ?? string.Empty, FloorOrder = floor?.Order ?? 0,
                    RoomCount = g.Count(), BookingMatchCount = booking.RoomIds is { } matched ? g.Count(r => matched.Contains(r.Id)) : null,
                };
            }).OrderBy(x => x.ZoneCode, StringComparer.Ordinal).ThenBy(x => x.FloorOrder).ThenBy(x => x.FloorName, StringComparer.Ordinal).ToList();

            return APIResponseWith<RoomPlanSummaryDTO>.StatusOk(new RoomPlanSummaryDTO
            {
                SystemDate = d,
                Counts = RoomPlanRules.Count(states),
                DisplayTotals = RoomPlanRules.CountByDisplay(states),
                Groups = groups,
                OutOfSetCount = (await OutOfSetRoomsAsync(query.RoomTypeIds, zones, ct)).Count,
                BookingResultCode = booking.Code,
                BookingMessage = booking.Message,
            });
        }
        catch (RoomPlanScanLimitException ex) { return Fail<RoomPlanSummaryDTO>(ex.Message); }
        catch (Exception ex) { return Handle<RoomPlanSummaryDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Một nhóm tầng: nạp mọi phòng của tầng (trần <see cref="RoomPlanRules.MaxGroupScan"/>), tính trạng thái, áp hộp chọn (R-05-02-18) và Mã đặt phòng (R-05-02-29), rồi cắt trang 50 (DC-14);
    /// thanh đơn / đơn / đối tác / nhãn chỉ đọc cho phòng của trang — mỗi thứ MỘT truy vấn (R-05-01-19). Nhóm ngoài tập (R-05-01-37): không áp hộp chọn, khu vực, tầng; sắp theo mã phòng.
    /// </remarks>
    public async Task<APIResponse<List<RoomPlanRoomDTO>>> GetRooms(RoomPlanRoomsQuery query, CancellationToken ct = default)
    {
        try
        {
            if (await SystemDateAsync(ct) is not { } d)
                return Fail<List<RoomPlanRoomDTO>>(RoomPlanRules.MsgNoSystemDate);
            DateTime? from = null;
            var days = 0;
            if (query.FromDate is not null || query.Days is not null)
            {
                from = (query.FromDate ?? d.AddDays(RoomPlanRules.DefaultFromOffsetDays)).Date;
                days = query.Days ?? RoomPlanRules.DefaultDays;
                if (RoomPlanRules.CheckRange(from.Value, days, d) is { } rangeError)
                    return Fail<List<RoomPlanRoomDTO>>(rangeError.Message, nameof(query.FromDate));
            }

            if (!query.OutOfSet && query.FloorId is not > 0)
                return Fail<List<RoomPlanRoomDTO>>(RoomPlanRules.MsgFloorRequired, nameof(query.FloorId));
            if ((query.BookingReference ?? string.Empty).Trim().Length > RoomPlanRules.BookingReferenceMax)
                return Fail<List<RoomPlanRoomDTO>>(RoomPlanRules.MsgBookingReferenceTooLong, nameof(query.BookingReference));
            var pageSize = Math.Clamp(query.PageSize, 1, RoomPlanRules.PageSize);
            var pageIndex = Math.Max(1, query.PageIndex);

            var zones = await HotelZonesAsync(ct);
            List<Room> rooms;
            var outOfSet = new Dictionary<int, ERoomPlanOutOfSetReason>();
            if (query.OutOfSet)
            {
                var list = await OutOfSetRoomsAsync(query.RoomTypeIds, zones, ct);
                outOfSet = list.ToDictionary(x => x.Room.Id, x => x.Reason);
                rooms = list.Select(x => x.Room).OrderBy(x => x.Code, StringComparer.Ordinal).ToList();
            }
            else
            {
                rooms = (await VisibleRoomsAsync(query, zones, query.FloorId, ct)).OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
            }

            var (states, blocks) = await LoadStatesAsync(rooms, d, from ?? d, ct);
            IEnumerable<RoomPlanRoomState> visible = query.OutOfSet
                ? states
                : states.Where(x => RoomPlanRules.Matches(x, query.BaseStatuses, query.HousekeepingStatuses, query.UrgentOnly));
            var booking = await BookingRoomIdsAsync(query.BookingReference, ct);
            if (booking.RoomIds is { } matched)
                visible = visible.Where(x => matched.Contains(x.Room.Id));
            else if (booking.Code == RoomPlanRules.CodeNoBookingMatch)
                visible = [];

            var filtered = visible.ToList();
            var page = filtered.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
            var rows = await BuildRowsAsync(page, blocks, outOfSet, d, from, days, ct);
            return APIResponse<List<RoomPlanRoomDTO>>.CreatePaged(rows, filtered.Count, pageSize, pageIndex);
        }
        catch (RoomPlanScanLimitException ex) { return Fail<List<RoomPlanRoomDTO>>(ex.Message); }
        catch (Exception ex) { return Handle<List<RoomPlanRoomDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng công suất từ VW-02 MỘT lần cho cả khoảng (R-05-01-23); khối Chưa gán phòng MỘT truy vấn phòng-đơn Booked chưa có RoomId (R-05-01-21, 22). Chỉ phụ thuộc Loại phòng (R-05-01-24).</remarks>
    public async Task<APIResponse<RoomPlanCalendarDTO>> GetCalendar(RoomPlanCalendarQuery query, CancellationToken ct = default)
    {
        try
        {
            if (await SystemDateAsync(ct) is not { } d)
                return Fail<RoomPlanCalendarDTO>(RoomPlanRules.MsgNoSystemDate);
            var from = (query.FromDate ?? d.AddDays(RoomPlanRules.DefaultFromOffsetDays)).Date;
            var days = query.Days ?? RoomPlanRules.DefaultDays;
            if (RoomPlanRules.CheckRange(from, days, d) is { } rangeError)
                return Fail<RoomPlanCalendarDTO>(rangeError.Message, nameof(query.FromDate));
            var to = from.AddDays(days);
            var dates = Enumerable.Range(0, days).Select(i => from.AddDays(i)).ToList();

            var typeFilter = query.RoomTypeIds.Where(x => x > 0).Distinct().ToList();
            var types = (await _roomTypes.GetAllAsync(x => x.Status, ct))
                .Where(x => typeFilter.Count == 0 || typeFilter.Contains(x.Id))
                .OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
            var typeIds = types.Select(x => x.Id).ToHashSet();

            // Loại Không lưu trú đứng ngoài công suất (A-238, R-02-04-24) — vẫn có trên lịch và ở khối Chưa gán phòng.
            var lodging = types.Where(x => !x.IsNonLodging).Select(x => x.Id).ToHashSet();
            var nightly = (await _availability.GetNightlyAsync(null, from, to, ct)).Where(x => lodging.Contains(x.RoomTypeId)).ToList();
            var occupancy = dates.Select(day =>
            {
                var held = nightly.Where(x => x.Night.Date == day).Sum(x => x.HeldRooms);
                var total = nightly.Where(x => x.Night.Date == day).Sum(x => x.TotalRooms);
                return new RoomPlanDayDTO { Date = day, HeldRooms = held, TotalRooms = total, Percent = RoomPlanRules.Percent(held, total, day, d), IsPast = day < d };
            }).ToList();

            var idList = typeIds.ToList();
            var unassigned = await _reservationRooms.GetAllAsync(
                x => x.Status == EReservationRoomStatus.Booked && x.RoomId == null && idList.Contains(x.RoomTypeId) && x.CheckInTime < to && x.CheckOutTime >= from, ct);
            var rows = types.Select(type => new RoomPlanUnassignedRowDTO
            {
                RoomTypeId = type.Id, Code = type.Code, Name = type.Name,
                Cells = dates.Select(day => new RoomPlanUnassignedCellDTO
                {
                    Date = day,
                    DayCount = unassigned.Count(x => x.RoomTypeId == type.Id && x.RentalType == ERentalType.Day && RoomPlanRules.HoldsDay(x, day)),
                    HourCount = unassigned.Count(x => x.RoomTypeId == type.Id && x.RentalType == ERentalType.Hour && x.CheckInTime.Date == day),
                }).ToList(),
            }).ToList();

            return APIResponseWith<RoomPlanCalendarDTO>.StatusOk(new RoomPlanCalendarDTO { SystemDate = d, FromDate = from, Days = days, Occupancy = occupancy, Unassigned = rows });
        }
        catch (Exception ex) { return Handle<RoomPlanCalendarDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Tìm trong tập hiển thị của CẢ khách sạn + phòng ngoài tập còn đơn mở (R-05-01-39, R-05-02-15, 32); sắp Zone.Code, Floor.Order, Room.Order; trang của phòng trong nhóm tầng tính khi CHƯA áp hộp chọn.</remarks>
    public async Task<APIResponse<List<RoomPlanRoomHitDTO>>> SearchRooms(RoomPlanSearchRoomQuery query, CancellationToken ct = default)
    {
        try
        {
            var keyword = (query.Keyword ?? string.Empty).Trim();
            if (keyword.Length is 0 or > RoomPlanRules.KeywordMax)
                return Fail<List<RoomPlanRoomHitDTO>>(RoomPlanRules.MsgKeywordInvalid, nameof(query.Keyword));
            var pageSize = Math.Clamp(query.PageSize, 1, RoomPlanRules.PageSize);
            var pageIndex = Math.Max(1, query.PageIndex);
            var typeFilter = query.RoomTypeIds.Where(x => x > 0).Distinct().ToList();

            var zones = await HotelZonesAsync(ct);
            var hotelZoneIds = zones.Select(x => x.Id).ToHashSet();
            var candidates = await _rooms.SearchTopAsync(RoomPlanRules.SearchScanCap,
                x => x.Code.Contains(keyword) && (typeFilter.Count == 0 || typeFilter.Contains(x.RoomTypeId)), q => q.OrderBy(x => x.Code), cancellationToken: ct);
            var visible = candidates.Where(x => x.Status && hotelZoneIds.Contains(x.ZoneId)).ToList();
            var others = candidates.Where(x => !(x.Status && hotelZoneIds.Contains(x.ZoneId))).Select(x => x.Id).ToList();
            var openOthers = others.Count == 0
                ? []
                : (await _reservationRooms.GetAllAsync(x => x.RoomId != null && others.Contains(x.RoomId.Value)
                    && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct)).Select(x => x.RoomId!.Value).ToHashSet();
            var outOfSet = candidates.Where(x => openOthers.Contains(x.Id)).ToList();

            var floorIds = visible.Select(x => x.FloorId).Concat(outOfSet.Select(x => x.FloorId)).Distinct().ToList();
            var floors = (await _floors.GetByIdsAsync(floorIds, ct)).ToDictionary(x => x.Id);
            var zoneNames = (await _zones.GetByIdsAsync(candidates.Select(x => x.ZoneId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
            var visibleFloorIds = visible.Select(x => x.FloorId).Distinct().ToList();
            var hotelZoneList = hotelZoneIds.ToList();
            var floorMates = visibleFloorIds.Count == 0
                ? []
                : await _rooms.GetAllAsync(x => visibleFloorIds.Contains(x.FloorId) && x.Status && hotelZoneList.Contains(x.ZoneId) && (typeFilter.Count == 0 || typeFilter.Contains(x.RoomTypeId)), ct);
            var position = floorMates.GroupBy(x => x.FloorId)
                .SelectMany(g => g.OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal).Select((room, index) => (room.Id, index)))
                .ToDictionary(x => x.Id, x => x.index);

            var hits = visible
                .OrderBy(x => zoneNames.GetValueOrDefault(x.ZoneId)?.Code, StringComparer.Ordinal).ThenBy(x => floors.GetValueOrDefault(x.FloorId)?.Order ?? 0)
                .ThenBy(x => x.Order).ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => Hit(x, false, position.GetValueOrDefault(x.Id)))
                .Concat(outOfSet.OrderBy(x => x.Code, StringComparer.Ordinal).Select(x => Hit(x, true, 0)))
                .ToList();
            return APIResponse<List<RoomPlanRoomHitDTO>>.CreatePaged(hits.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), hits.Count, pageSize, pageIndex);

            RoomPlanRoomHitDTO Hit(Room room, bool isOutOfSet, int index) => new()
            {
                RoomId = room.Id, Code = room.Code, ZoneId = room.ZoneId, ZoneName = zoneNames.GetValueOrDefault(room.ZoneId)?.Name, FloorId = room.FloorId,
                FloorName = floors.GetValueOrDefault(room.FloorId)?.Name, OutOfSet = isOutOfSet, PageIndex = index / RoomPlanRules.PageSize + 1,
            };
        }
        catch (Exception ex) { return Handle<List<RoomPlanRoomHitDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: phòng thuộc TẬP HIỂN THỊ (Sử dụng ∧ khu vực loại Hotel — R-05-01-2) sau lọc loại / khu / tầng (+ một tầng khi có). MỘT truy vấn có phạm vi. Tác dụng phụ: đọc CSDL.</summary>
    private async Task<List<Room>> VisibleRoomsAsync(RoomPlanFilterQuery query, IReadOnlyCollection<Zone> hotelZones, int? floorId, CancellationToken ct)
    {
        var zoneIds = hotelZones.Select(x => x.Id).ToList();
        var types = query.RoomTypeIds.Where(x => x > 0).Distinct().ToList();
        var zoneFilter = query.ZoneIds.Where(x => x > 0).Distinct().ToList();
        var floorFilter = query.FloorIds.Where(x => x > 0).Distinct().ToList();
        var cap = floorId is null ? RoomPlanRules.MaxSummaryScan : RoomPlanRules.MaxGroupScan;
        var rooms = await _rooms.SearchTopAsync(cap + 1,
            x => x.Status && zoneIds.Contains(x.ZoneId)
                 && (types.Count == 0 || types.Contains(x.RoomTypeId))
                 && (zoneFilter.Count == 0 || zoneFilter.Contains(x.ZoneId))
                 && (floorFilter.Count == 0 || floorFilter.Contains(x.FloorId))
                 && (floorId == null || x.FloorId == floorId),
            q => q.OrderBy(x => x.Order).ThenBy(x => x.Code), cancellationToken: ct);
        if (rooms.Count > cap)
            throw new RoomPlanScanLimitException(cap);   // KHÔNG cắt im lặng — ô đếm / trang sẽ sai (review #29, A-131(2))
        return rooms;
    }

    /// <summary>
    /// Hàm làm gì: nhóm «Phòng ngoài tập cho thuê còn đơn mở» (R-05-01-37, R-05-02-32) — phòng ngừng sử dụng hoặc thuộc khu không phải Hotel mà còn ≥ 1 phòng-đơn Booked / Checkin; chỉ lọc Loại phòng.
    /// HAI truy vấn (phòng ngoài tập; phòng-đơn mở của chúng). Tác dụng phụ: đọc CSDL.
    /// </summary>
    private async Task<List<(Room Room, ERoomPlanOutOfSetReason Reason)>> OutOfSetRoomsAsync(IReadOnlyCollection<int> roomTypeIds, IReadOnlyCollection<Zone> hotelZones, CancellationToken ct)
    {
        var zoneIds = hotelZones.Select(x => x.Id).ToList();
        var types = roomTypeIds.Where(x => x > 0).Distinct().ToList();
        var candidates = await _rooms.GetAllAsync(x => (!x.Status || !zoneIds.Contains(x.ZoneId)) && (types.Count == 0 || types.Contains(x.RoomTypeId)), ct);
        if (candidates.Count == 0)
            return [];
        var ids = candidates.Select(x => x.Id).ToList();
        var open = (await _reservationRooms.GetAllAsync(x => x.RoomId != null && ids.Contains(x.RoomId.Value)
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct)).Select(x => x.RoomId!.Value).ToHashSet();
        return candidates.Where(x => open.Contains(x.Id))
            .Select(x => (x, x.Status ? ERoomPlanOutOfSetReason.NonHotelZone : ERoomPlanOutOfSetReason.Inactive))
            .ToList();
    }

    /// <summary>
    /// Hàm làm gì: lọc Mã đặt phòng (R-05-02-29) — dưới 2 ký tự ⇒ không lọc; đơn chứa chuỗi (không phân biệt hoa thường theo collation) quá 100 ⇒ TOO_MANY_BOOKINGS (chưa lọc); 0 ⇒ NO_BOOKING_MATCH;
    /// còn lại ⇒ tập phòng của phòng-đơn Booked / Checkin / Checkout có RoomId của các đơn đó. HAI truy vấn. Tác dụng phụ: đọc CSDL.
    /// </summary>
    private async Task<(string? Code, string? Message, HashSet<int>? RoomIds)> BookingRoomIdsAsync(string? raw, CancellationToken ct)
    {
        var term = (raw ?? string.Empty).Trim();
        if (term.Length < RoomPlanRules.BookingReferenceMin)
            return (null, null, null);
        var matches = await _reservations.SearchTopAsync(RoomPlanRules.BookingMatchCap + 1, x => x.BookingReference.Contains(term), q => q.OrderBy(x => x.Id), cancellationToken: ct);
        if (matches.Count > RoomPlanRules.BookingMatchCap)
            return (RoomPlanRules.CodeTooManyBookings, RoomPlanRules.MsgTooManyBookings, null);
        if (matches.Count == 0)
            return (RoomPlanRules.CodeNoBookingMatch, RoomPlanRules.MsgNoBookingMatch, null);
        var ids = matches.Select(x => x.Id).ToList();
        var lines = await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId) && x.RoomId != null
            && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout), ct);
        return (null, null, lines.Select(x => x.RoomId!.Value).ToHashSet());
    }

    /// <summary>
    /// Hàm làm gì: dựng DTO cho các phòng của MỘT trang — tên loại phòng, đối tác / người đặt của phòng-đơn quyết định, nhãn Ghi chú nâng cao, và (Lịch) thanh đơn + khoảng khoá trong khoảng xem.
    /// Mỗi thứ MỘT truy vấn cho cả trang (R-05-01-19). Tác dụng phụ: đọc CSDL.
    /// </summary>
    private async Task<List<RoomPlanRoomDTO>> BuildRowsAsync(List<RoomPlanRoomState> page, List<RoomBlock> blocks, IReadOnlyDictionary<int, ERoomPlanOutOfSetReason> outOfSet,
        DateTime d, DateTime? from, int days, CancellationToken ct)
    {
        if (page.Count == 0)
            return [];
        var ids = page.Select(x => x.Room.Id).ToList();
        var types = (await _roomTypes.GetByIdsAsync(page.Select(x => x.Room.RoomTypeId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);

        var bars = new List<ReservationRoom>();
        if (from is { } start)
        {
            var end = start.AddDays(days);
            bars = await _reservationRooms.GetAllAsync(x => x.RoomId != null && ids.Contains(x.RoomId.Value)
                && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
                && x.CheckInTime < end && x.CheckOutTime >= start, ct);
        }

        var reservationIds = page.SelectMany(x => x.Deciding).Concat(bars).Select(x => x.ReservationId).Distinct().ToList();
        var reservations = reservationIds.Count == 0 ? new Dictionary<int, Reservation>() : (await _reservations.GetAllAsync(x => reservationIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var partnerIds = reservations.Values.Select(x => x.PartnerId).Distinct().ToList();
        var partners = partnerIds.Count == 0 ? new Dictionary<int, string>() : (await _partners.GetAllAsync(x => partnerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var links = await _roomNotes.GetAllAsync(x => ids.Contains(x.RoomId), ct);
        var noteIds = links.Select(x => x.AdvancedNoteId).Distinct().ToList();
        var notes = noteIds.Count == 0 ? new Dictionary<int, string>() : (await _advancedNotes.GetAllAsync(x => noteIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);

        return page.Select(state =>
        {
            var room = state.Room;
            var decider = state.Deciding.FirstOrDefault() is { } first ? reservations.GetValueOrDefault(first.ReservationId) : null;
            var showDecider = state.Status is ERoomPlanStatus.Departing or ERoomPlanStatus.InHouse or ERoomPlanStatus.Booked;
            var roomBlocks = blocks.Where(b => b.RoomId == room.Id).ToList();
            var dto = new RoomPlanRoomDTO
            {
                Id = room.Id, Code = room.Code, RoomTypeId = room.RoomTypeId, RoomTypeName = types.GetValueOrDefault(room.RoomTypeId), ZoneId = room.ZoneId, FloorId = room.FloorId,
                Status = state.Status, DisplayStatus = state.DisplayStatus, HousekeepingStatus = room.HousekeepingStatus, HasHousekeepingNote = !string.IsNullOrWhiteSpace(room.HousekeepingNote),
                ArrivalToday = state.ArrivalToday, UrgentClean = state.UrgentClean, NeedsReassign = state.NeedsReassign,
                BlockType = state.Block?.Type, BlockReason = state.Block?.Reason, BlockOverdue = state.BlockOverdue, StillOccupiedUntil = state.StillOccupiedUntil,
                OutOfSetReason = outOfSet.TryGetValue(room.Id, out var reason) ? reason : null,
                DecidingPartnerName = showDecider && decider is not null ? partners.GetValueOrDefault(decider.PartnerId) : null,
                DecidingOrdererName = showDecider ? decider?.OrdererFullName : null,
                AdvancedNoteNames = links.Where(x => x.RoomId == room.Id).Select(x => notes.GetValueOrDefault(x.AdvancedNoteId)).OfType<string>()
                    .OrderBy(x => x, StringComparer.CurrentCulture).ToList(),
            };
            if (from is { } start)
            {
                var end = start.AddDays(days);
                dto.Bars = bars.Where(x => x.RoomId == room.Id).OrderBy(x => x.CheckInTime).Select(x =>
                {
                    var r = reservations.GetValueOrDefault(x.ReservationId);
                    return new RoomPlanBarDTO
                    {
                        ReservationRoomId = x.Id, ReservationId = x.ReservationId, Status = x.Status, RentalType = x.RentalType, CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime,
                        BookingReference = r?.BookingReference ?? string.Empty, OnlineCode = r?.OnlineCode, BookingName = r?.BookingName, OrdererFullName = r?.OrdererFullName,
                        OrdererPhone = r?.OrdererPhone, PartnerName = r is null ? null : partners.GetValueOrDefault(r.PartnerId), ColorVisitors = RoomPlanRules.NormalizeColor(r?.ColorVisitors),
                        NeedsReassign = RoomPlanRules.NeedsReassign(x, roomBlocks, d),
                    };
                }).ToList();
                dto.BlockSpans = roomBlocks.Where(b => RoomPlanRules.Overlaps(b, start, end, d)).OrderBy(b => b.StartDate).Select(b => Span(b, d)).ToList();
            }

            return dto;
        }).ToList();
    }

    /// <summary>Hàm làm gì: DTO của một khoá với ba cột tính ra (VW-07, RoomBlockRules của #12). Tác dụng phụ: không.</summary>
    private static RoomPlanBlockSpanDTO Span(RoomBlock block, DateTime d) => new()
    {
        BlockId = block.Id, Type = block.Type, Reason = block.Reason, StartDate = block.StartDate,
        PlannedEndDate = block.Type == ERoomBlockType.OutOfOrder ? block.PlannedEndDate : null,
        EffectiveFrom = RoomBlockRules.EffectiveFrom(block.StartDate), EffectiveTo = RoomBlockRules.EffectiveTo(block.PlannedEndDate, block.ActualEndDate, d),
        IsOverdue = RoomBlockRules.IsOverdue(block.PlannedEndDate, block.ActualEndDate, d),
    };
}
