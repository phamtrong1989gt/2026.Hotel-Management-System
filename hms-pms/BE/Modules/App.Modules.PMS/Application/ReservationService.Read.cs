using PTCore.Application;
using PTCore.Common;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="ReservationService"/> — F-06-01 (danh sách, hộp đơn, bảng phòng-đơn, lược đồ giá, khách, banner, xuất).</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>[Rule] Cỡ trang 20 / 50 / 100, từ khoá ≥ 2 ký tự, hai khoảng ngày đủ hai đầu ≤ 366 ngày — sai ⇒ từ chối, không trả dòng (R-06-01-3, -5, -7). Điều kiện số phòng / họ tên khách ở trong CÙNG truy vấn (repository). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<ReservationDTO>>> SearchPagedAsync(ReservationSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckPageSize(command.PageSize) is { } sizeError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, sizeError, nameof(command.PageSize));
            if (ReservationRules.CheckKeyword(command.Keyword, out var keyword) is { } keywordError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, keywordError, nameof(command.Keyword));
            if (ReservationRules.CheckRange(command.ArrivalFrom, command.ArrivalTo) is { } arrivalError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, arrivalError, nameof(command.ArrivalFrom));
            if (ReservationRules.CheckRange(command.DepartureFrom, command.DepartureTo) is { } departureError)
                return APIResponseWith<List<ReservationDTO>>.WithMessage(false, departureError, nameof(command.DepartureFrom));

            var now = AppClock.Now;
            var pageSize = ReservationRules.EffectivePageSize(command.PageSize);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var filter = new ReservationSearchFilter
            {
                Status = command.Status, Keyword = keyword, PhoneDigits = ReservationRules.PhoneDigits(keyword), PartnerId = command.PartnerId,
                ArrivalFrom = command.ArrivalFrom?.ToDateTime(TimeOnly.MinValue), ArrivalTo = command.ArrivalTo?.ToDateTime(TimeOnly.MinValue),
                DepartureFrom = command.DepartureFrom?.ToDateTime(TimeOnly.MinValue), DepartureTo = command.DepartureTo?.ToDateTime(TimeOnly.MinValue),
                OverdueHoldAt = command.OnlyOverdueHold == true ? now : null,
                SortBy = string.IsNullOrEmpty(sortBy) ? "Id" : sortBy, Ascending = !string.IsNullOrEmpty(sortBy) && ListStandard.IsAscending(command.SortType),
                Page = Math.Max(command.PageIndex, 1), PageSize = pageSize,
            };
            var (items, total) = await _reservations.SearchFilteredAsync(filter, ct);
            var rows = await ToDtosAsync(items, now, ct);
            return APIResponseWith<List<ReservationDTO>>.WithData(rows, total, pageSize, filter.Page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Nạp theo điều kiện trên repository có phạm vi ⇒ đơn khách sạn khác «Dữ liệu không tồn tại», không lộ (R-06-01-2). KHÔNG nạp phòng-đơn. <c>ReadOnly</c> khi đơn không còn Booked / Checkin (R-06-01-12).</remarks>
    public async Task<APIResponse<ReservationDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _reservations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (entity is null)
                return APIResponseWith<ReservationDetailDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var dto = (await ToDtosAsync([entity], AppClock.Now, ct))[0];
            var detail = new ReservationDetailDTO
            {
                Id = dto.Id, BookingReference = dto.BookingReference, Status = dto.Status, PartnerId = dto.PartnerId, PartnerName = dto.PartnerName, PartnerGroupName = dto.PartnerGroupName,
                OrdererFullName = dto.OrdererFullName, OrdererPhone = dto.OrdererPhone, OrdererEmail = dto.OrdererEmail, BookingName = dto.BookingName, OnlineCode = dto.OnlineCode,
                RentalType = dto.RentalType, IsVisitors = dto.IsVisitors, IsHold = dto.IsHold, HoldUntil = dto.HoldUntil, IsHoldOverdue = dto.IsHoldOverdue, Note = dto.Note,
                CreatedDate = dto.CreatedDate, CreatedUser = dto.CreatedUser, CreatedUserObject = dto.CreatedUserObject, UpdatedDate = dto.UpdatedDate, UpdatedUser = dto.UpdatedUser, UpdatedUserObject = dto.UpdatedUserObject,
                PartnerGroupId = entity.PartnerGroupId, PaymentId = entity.PaymentId, BookingStatusId = entity.BookingStatusId, OrdererCustomerId = entity.OrdererCustomerId,
                AutoMoveToMain = entity.AutoMoveToMain, IsBreakfast = entity.IsBreakfast, ColorVisitors = entity.ColorVisitors,
                ReadOnly = entity.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin),
                ExportLimit = (await CurrentHotelAsync(ct))?.MaxRoomsPerReservation ?? 100,
            };
            if (entity.PaymentId is { } paymentId)
                detail.PaymentName = (await _payments.FirstOrDefaultAsync(x => x.Id == paymentId, cancellationToken: ct))?.Name;
            if (entity.BookingStatusId is { } statusId)
                detail.BookingStatusName = (await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == statusId, cancellationToken: ct))?.Name;
            return APIResponseWith<ReservationDetailDTO>.StatusOk(detail);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] MỘT truy vấn đếm theo khách sạn (R-06-01-10); chỉ hiển thị, không nhả phòng, không phát sự kiện.</remarks>
    public async Task<APIResponse<ReservationHoldAlertDTO>> GetOverdueHoldCount(CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<ReservationHoldAlertDTO>.StatusOk(new ReservationHoldAlertDTO { Count = await _reservations.CountOverdueHoldAsync(AppClock.Now, ct) });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationHoldAlertDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Lọc / sắp / phân trang ở máy chủ trên tập phòng-đơn của MỘT đơn (≤ CF-10 dòng); số đêm TÍNH RA (R-06-01-14). Số dư Folio chờ MOD-08 ⇒ null.</remarks>
    public async Task<APIResponse<List<ReservationRoomDTO>>> SearchRooms(ReservationRoomSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckPageSize(command.PageSize) is { } sizeError)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, sizeError, nameof(command.PageSize));
            if (ReservationRules.CheckKeyword(command.Keyword, out var keyword) is { } keywordError)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, keywordError, nameof(command.Keyword));
            var context = await RoomListAsync(command, keyword, ct);
            if (context is null)
                return APIResponseWith<List<ReservationRoomDTO>>.WithMessage(false, ReservationRules.MsgNotFound);

            var pageSize = ReservationRules.EffectivePageSize(command.PageSize);
            var page = Math.Max(command.PageIndex, 1);
            var ordered = ListStandard.IsAscending(command.SortType) || string.IsNullOrEmpty(command.SortBy) ? context.Rows.OrderBy(x => x.Id) : context.Rows.OrderByDescending(x => x.Id);
            var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return APIResponseWith<List<ReservationRoomDTO>>.WithData(paged, context.Rows.Count, pageSize, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationRoomDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationRoomCountsDTO>> GetRoomCounts(ReservationRoomSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckKeyword(command.Keyword, out var keyword) is { } keywordError)
                return APIResponseWith<ReservationRoomCountsDTO>.WithMessage(false, keywordError, nameof(command.Keyword));
            var context = await RoomListAsync(command, keyword, ct);
            if (context is null)
                return APIResponseWith<ReservationRoomCountsDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var rows = context.Rows;
            return APIResponseWith<ReservationRoomCountsDTO>.StatusOk(new ReservationRoomCountsDTO
            {
                Total = rows.Count,
                Booked = rows.Count(x => x.Status == EReservationRoomStatus.Booked),
                Checkin = rows.Count(x => x.Status == EReservationRoomStatus.Checkin),
                Checkout = rows.Count(x => x.Status == EReservationRoomStatus.Checkout),
                CancelOrNoShow = rows.Count(x => x.Status is EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow),
                Unassigned = rows.Count(x => x.RoomId is null),
                NoGuest = rows.Count(x => x.GuestCount == 0),
                Adults = rows.Sum(x => x.Adults), Childrens = rows.Sum(x => x.Childrens), Babies = rows.Sum(x => x.Babies),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomCountsDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<ReservationRoomPriceDTO>>> GetRoomPrices(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            if (await FindRoomAsync(reservationRoomId, true, ct) is null)
                return APIResponseWith<List<ReservationRoomPriceDTO>>.WithMessage(false, ReservationRules.MsgNotFound);
            var rows = await _prices.GetAllAsync(x => x.ReservationRoomId == reservationRoomId && x.IsEffective, ct);
            return APIResponseWith<List<ReservationRoomPriceDTO>>.StatusOk(rows.OrderBy(x => x.Date)
                .Select(x => new ReservationRoomPriceDTO { Date = x.Date, Price = x.Price, IsNET = x.IsNET }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationRoomPriceDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dòng chưa rời trước, rồi dòng đã rời; dòng nhắc chỉ báo, không chặn (R-06-09-21); cảnh báo sức chứa mềm (R-06-09-28); số giấy tờ đầy đủ cho người core cho vào màn (D90).</remarks>
    public async Task<APIResponse<ReservationRoomGuestsDTO>> GetRoomGuests(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationRoomGuestsDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var lines = await _guests.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct);
            var guests = await BuildGuestsAsync(room.HotelId, lines, ct);
            var present = guests.Where(x => x.CheckOutTime == null).ToList();
            var dto = new ReservationRoomGuestsDTO { ReservationRoomId = room.Id, Guests = guests, CanWrite = room.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin };
            if (room.Status == EReservationRoomStatus.Booked)
            {
                var missing = present.Count(x => x.DocumentState == ReservationRules.DocMissing);
                dto.Hint = present.Count == 0 ? ReservationRules.MsgHintMissingGuest
                    : missing > 0 ? $"Có {missing} khách thiếu giấy tờ. Phòng-đơn chưa Check-in được cho tới khi bổ sung giấy tờ hoặc tick Không có giấy tờ." : null;
            }

            var capacity = (await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct))?.GuestNumber;
            if (capacity is { } max && (present.Count > max || room.Adults + room.Childrens > max))
                dto.CapacityWarning = $"Số khách vượt sức chứa {max} của loại phòng";
            return APIResponseWith<ReservationRoomGuestsDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomGuestsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Người đặt có hồ sơ hoặc một khách ĐANG Ở có hạng <c>IsHighlighted</c> ⇒ mỗi khách một dòng; KHÔNG chặn, KHÔNG ảnh hưởng giá (R-06-01-18).</remarks>
    public async Task<APIResponse<List<ReservationVipGuestDTO>>> GetHighlightedGuests(int reservationId, CancellationToken ct = default)
    {
        try
        {
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<List<ReservationVipGuestDTO>>.WithMessage(false, ReservationRules.MsgNotFound);
            return APIResponseWith<List<ReservationVipGuestDTO>>.StatusOk(await VipGuestsAsync(reservation, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationVipGuestDTO>>(ex); }
    }

    /// <summary>Banner hạng cao của một đơn (người đặt + khách đang ở của mọi phòng-đơn).</summary>
    private async Task<List<ReservationVipGuestDTO>> VipGuestsAsync(Reservation reservation, CancellationToken ct)
    {
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var roomIds = rooms.Select(x => x.Id).ToList();
        var lines = roomIds.Count == 0 ? [] : await _guests.GetAllAsync(x => roomIds.Contains(x.ReservationRoomId) && x.CheckOutTime == null, ct);
        var ids = lines.Select(x => x.CustomerId).ToList();
        if (reservation.OrdererCustomerId is { } orderer)
            ids.Add(orderer);
        var customers = await LoadCustomersAsync(reservation.HotelId, ids, ct);
        var classIds = customers.Values.Select(x => Cell<int?>(x, "GuestClassId")).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var classes = classIds.Count == 0 ? [] : (await _guestClasses.GetAllAsync(x => classIds.Contains(x.Id) && x.IsHighlighted, ct)).ToDictionary(x => x.Id, x => x.Name);

        var result = new List<ReservationVipGuestDTO>();
        void Add(int customerId, int? roomId, bool isOrderer)
        {
            if (!customers.TryGetValue(customerId, out var row) || Cell<int?>(row, "GuestClassId") is not { } classId || !classes.TryGetValue(classId, out var className))
                return;
            result.Add(new ReservationVipGuestDTO { CustomerId = customerId, FullName = Cell<string>(row, "FullName"), GuestClassName = className, ReservationRoomId = roomId, IsOrderer = isOrderer });
        }

        if (reservation.OrdererCustomerId is { } ordererId)
            Add(ordererId, null, true);
        foreach (var line in lines.OrderBy(x => x.Id))
            Add(line.CustomerId, line.ReservationRoomId, false);
        return result;
    }

    private sealed record RoomListContext(Reservation Reservation, List<ReservationRoomDTO> Rows);

    /// <summary>Dựng danh sách phòng-đơn của một đơn đã lọc (VW-03); null khi đơn không còn / khách sạn khác.</summary>
    private async Task<RoomListContext?> RoomListAsync(ReservationRoomSearchCommand command, string? keyword, CancellationToken ct)
    {
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == command.ReservationId, cancellationToken: ct);
        if (reservation is null)
            return null;

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var roomIds = rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var physical = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var typeIds = rooms.Select(x => x.RoomTypeId).Distinct().ToList();
        var types = (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var floorIds = physical.Values.Select(x => x.FloorId).Distinct().ToList();
        var floors = floorIds.Count == 0 ? [] : (await _floors.GetAllAsync(x => floorIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var allIds = rooms.Select(x => x.Id).ToList();
        var lines = allIds.Count == 0 ? [] : await _guests.GetAllAsync(x => allIds.Contains(x.ReservationRoomId) && x.CheckOutTime == null, ct);
        var customers = await LoadCustomersAsync(reservation.HotelId, lines.Select(x => x.CustomerId), ct);
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;

        var rows = new List<ReservationRoomDTO>();
        foreach (var room in rooms.OrderBy(x => x.Id))
        {
            physical.TryGetValue(room.RoomId ?? 0, out var actual);
            var present = lines.Where(x => x.ReservationRoomId == room.Id).OrderBy(x => x.CheckInTime).ThenBy(x => x.Id).ToList();
            var needs = false;
            if (room is { Status: EReservationRoomStatus.Booked, RoomId: { } assigned } && actual is not null)
                needs = !actual.Status || (systemDate is { } day && await _availability.FindBlockAsync(assigned, room.CheckInTime, room.CheckOutTime, day, ct) is not null);
            rows.Add(new ReservationRoomDTO
            {
                Id = room.Id, ReservationId = room.ReservationId, RoomTypeId = room.RoomTypeId, RoomTypeName = types.GetValueOrDefault(room.RoomTypeId),
                RoomId = room.RoomId, RoomCode = actual?.Code, FloorName = actual is null ? null : floors.GetValueOrDefault(actual.FloorId), Status = room.Status, RentalType = room.RentalType,
                CheckInTime = room.CheckInTime, CheckOutTime = room.CheckOutTime, Nights = ReservationRules.Nights(room.RentalType, room.CheckInTime, room.CheckOutTime),
                Adults = room.Adults, Childrens = room.Childrens, Babies = room.Babies, IsBreakfast = room.IsBreakfast, Note = room.Note, IsDefaultPrice = room.IsDefaultPrice, Price = room.Price,
                ActualCheckInTime = room.ActualCheckInTime, StatusDateSystem = room.StatusDateSystem, GuestCount = present.Count,
                RepresentativeGuestName = present.Count == 0 ? null : Cell<string>(customers.GetValueOrDefault(present[0].CustomerId), "FullName"),
                NeedsReassign = needs, FolioBalance = null,
            });
        }

        IEnumerable<ReservationRoomDTO> query = rows;
        if (command.Status is { } status) query = query.Where(x => x.Status == status);
        if (command.RoomTypeId is { } typeId) query = query.Where(x => x.RoomTypeId == typeId);
        if (command.FloorId is { } floorId) query = query.Where(x => x.RoomId is { } id && physical.TryGetValue(id, out var r) && r.FloorId == floorId);
        if (command.Unassigned == true) query = query.Where(x => x.RoomId is null);
        if (command.NoGuest == true) query = query.Where(x => x.GuestCount == 0);
        if (command.BlockedRoom == true) query = query.Where(x => x.NeedsReassign);
        if (keyword is not null)
            query = query.Where(x => Folded(x.RoomCode).Contains(Folded(keyword))
                || lines.Any(l => l.ReservationRoomId == x.Id && Folded(Cell<string>(customers.GetValueOrDefault(l.CustomerId), "FullName")).Contains(Folded(keyword))));
        return new RoomListContext(reservation, query.ToList());
    }

    /// <summary>Chữ thường, bỏ dấu tiếng Việt (so khớp không phân biệt hoa thường và dấu).</summary>
    private static string Folded(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var chars = normalized.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark);
        return new string(chars.ToArray()).Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }

    /// <summary>Gắn tên đối tác, nhóm, người tạo / sửa và cờ tạm giữ quá hạn cho một trang đơn.</summary>
    private async Task<List<ReservationDTO>> ToDtosAsync(IReadOnlyCollection<Reservation> items, DateTime now, CancellationToken ct)
    {
        var partnerIds = items.Select(x => x.PartnerId).Distinct().ToList();
        var groupIds = items.Select(x => x.PartnerGroupId).Distinct().ToList();
        var partners = partnerIds.Count == 0 ? [] : (await _partners.GetAllAsync(x => partnerIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var groups = groupIds.Count == 0 ? [] : (await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var ids = items.Select(x => x.Id).ToList();
        var stays = ids.Count == 0 ? new Dictionary<int, (DateTime From, DateTime To)>() : (await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId), ct)).GroupBy(x => x.ReservationId).ToDictionary(g => g.Key, g => (From: g.Min(r => r.CheckInTime), To: g.Max(r => r.CheckOutTime)));
        var rows = items.Select(x => new ReservationDTO
        {
            Id = x.Id, BookingReference = x.BookingReference, Status = x.Status, PartnerId = x.PartnerId, PartnerName = partners.GetValueOrDefault(x.PartnerId),
            PartnerGroupName = groups.GetValueOrDefault(x.PartnerGroupId), OrdererFullName = x.OrdererFullName, OrdererPhone = x.OrdererPhone, OrdererEmail = x.OrdererEmail,
            BookingName = x.BookingName, OnlineCode = x.OnlineCode, RentalType = x.RentalType, IsVisitors = x.IsVisitors, IsHold = x.IsHold, HoldUntil = x.HoldUntil,
            Arrival = stays.TryGetValue(x.Id, out var stay) ? stay.From : null, Departure = stays.TryGetValue(x.Id, out var stay2) ? stay2.To : null,
            IsHoldOverdue = x.IsHold && x.Status == EReservationRoomStatus.Booked && x.HoldUntil is { } until && until <= now, Note = x.Note,
            CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, UpdatedDate = x.UpdatedDate, UpdatedUser = x.UpdatedUser,
        }).ToList();
        await _userMapping.MapUserObjectsAsync<ReservationDTO, MinApplicationUserDTO>(rows);
        return rows;
    }
}
