using PTCore.Application;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Check-in — K05 <c>CheckIn</c> (F-06-05, TX-03) và kiểm trước Check-in.</summary>
public partial class ReservationService
{
    /// <summary>Lỗi CHẶN đầu tiên của Check-in (mã + câu); <see cref="OpenGuests"/> true ⇒ kèm nút «Mở khách trong phòng» (F-06-09).</summary>
    private sealed record CheckInBlock(string Code, string Message, bool OpenGuests = false);

    /// <summary>Kết quả đánh giá Check-in: lỗi chặn (nếu có), cảnh báo mềm, khách trong phòng.</summary>
    private sealed record CheckInEvaluation(CheckInBlock? Block, List<string> Warnings, List<ReservationGuestDTO> Guests);

    /// <inheritdoc />
    /// <remarks>[Rule] Thứ tự kiểm CHẶN R-06-05-4 (dừng ở lỗi đầu): (1) RoomId · (2) phòng dùng được · (2A) đơn không tạm giữ · (2B) đã gán dịch vụ tiền phòng · (3) ngày nhận = ngày hệ thống · (4) không phòng-đơn Checkin khác · giấy tờ khách (bỏ qua với loại phòng Không lưu trú, R-06-05-32); rồi cảnh báo mềm. Không ghi.</remarks>
    public async Task<APIResponse<ReservationCheckInPrecheckDTO>> GetCheckInPrecheck(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationCheckInPrecheckDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (room.Status != EReservationRoomStatus.Booked)
                return APIResponseWith<ReservationCheckInPrecheckDTO>.WithMessage(false, ReservationRules.MsgStateChanged);

            var hotel = await CurrentHotelAsync(ct);
            var dto = new ReservationCheckInPrecheckDTO
            {
                ReservationRoomId = room.Id, ExpectedRoomId = room.RoomId, DefaultActualCheckInTime = AppClock.Now,   // [giờ-thật] chưa có ngày hệ thống ⇒ giờ máy chủ (hộp bị chặn NO_SYSTEM_DATE)
                CheckInTimeStandard = room.StdCheckInTime?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? hotel?.SettingCheckInTime,
                MinutesBlock = hotel?.MinutesBlock ?? 0,
            };
            var system = await _timeSystem.GetAsync(ct);
            if (system is not null)
            {
                dto.TimeMarks = ReservationActualTimeRules.Marks(AppClock.Now, system.Date, room.RentalType == ERentalType.Hour);   // [giờ-thật] đầu vào của ReservationActualTimeRules (A-233)
                dto.DefaultActualCheckInTime = dto.TimeMarks.CheckInDefault;   // #102 mục 4: ngày hệ thống; A-233: thuê ngày đã qua ngày hệ thống ⇒ 23:59
            }
            if (system is null)
            {
                dto.BlockCode = ReservationRules.CodeNoSystemDate;
                dto.BlockMessage = ReservationRules.MsgNoSystemDate;
                return APIResponseWith<ReservationCheckInPrecheckDTO>.StatusOk(dto);
            }

            dto.SystemDate = system.Date;
            var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct))!;
            var evaluation = await EvaluateCheckInAsync(room, reservation, system.Date, ct);
            dto.Guests = evaluation.Guests;
            if (evaluation.Block is { } block)
            {
                dto.BlockCode = block.Code;
                dto.BlockMessage = block.Message;
                dto.OpenGuestPanel = block.OpenGuests;
                return APIResponseWith<ReservationCheckInPrecheckDTO>.StatusOk(dto);
            }

            dto.CanCheckIn = true;
            dto.Warnings = evaluation.Warnings;
            dto.ConsentCandidateIds = evaluation.Guests.Where(x => x.CheckOutTime == null && !(x.ConsentEmail && x.ConsentSms)).Select(x => x.CustomerId).ToList();
            dto.VipGuests = await VipGuestsAsync(reservation, ct);
            return APIResponseWith<ReservationCheckInPrecheckDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationCheckInPrecheckDTO>(ex); }
    }

    /// <summary>Chạy các kiểm CHẶN rồi cảnh báo mềm của Check-in (dùng cho kiểm trước và kiểm lại DƯỚI khoá).</summary>
    private async Task<CheckInEvaluation> EvaluateCheckInAsync(ReservationRoom room, Reservation reservation, DateTime systemDate, CancellationToken ct)
    {
        var warnings = new List<string>();
        var guests = new List<ReservationGuestDTO>();
        CheckInEvaluation Blocked(string code, string message, bool openGuests = false) => new(new CheckInBlock(code, message, openGuests), warnings, guests);

        if (room.RoomId is not { } roomId)
            return Blocked(ReservationRules.CodeRoomRequired, ReservationRules.MsgRoomRequired);
        var physical = await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct);
        if (physical is null || !physical.Status)
            return Blocked(ReservationRules.CodeRoomUnusable, ReservationRules.MsgRoomOutOfUse);
        if (await _availability.FindBlockAsync(roomId, systemDate.Date, systemDate.Date.AddDays(1), systemDate, ct) is { } block)
            return Blocked(ReservationRules.CodeRoomUnusable, $"Phòng đang {block.Reason} không thể nhận khách");
        if (physical.RoomTypeId != room.RoomTypeId)
            return Blocked(ReservationRules.CodeRoomUnusable, ReservationRules.MsgRoomChangedType);
        if (reservation.IsHold)
            return Blocked(ReservationRules.CodeHoldBlocked, ReservationRules.MsgHoldBlocked);
        var bindingCode = room.RentalType == ERentalType.Day ? HotelServiceBindingCodes.RoomDay : HotelServiceBindingCodes.RoomHour;
        if (!await _bindings.AnyAsync(x => x.BindingCode == bindingCode, ct))
            return Blocked(ReservationRules.CodeNoRoomBinding, room.RentalType == ERentalType.Day ? ReservationRules.MsgNoBindingDay : ReservationRules.MsgNoBindingHour);
        if (room.CheckInTime.Date != systemDate.Date)
            return Blocked(ReservationRules.CodeDateMismatch, ReservationRules.MsgDateMismatch);
        if (await _reservationRooms.FirstOrDefaultAsync(x => x.RoomId == roomId && x.Status == EReservationRoomStatus.Checkin && x.Id != room.Id, cancellationToken: ct) is { } holder)
        {
            var other = await _reservations.FirstOrDefaultAsync(x => x.Id == holder.ReservationId, cancellationToken: ct);
            return Blocked(ReservationRules.CodeErrRoom, $"Phòng đang có khách (đơn {other?.BookingReference})");
        }

        var lines = (await _guests.GetAllAsync(x => x.ReservationRoomId == room.Id && x.CheckOutTime == null, ct)).ToList();
        guests = await BuildGuestsAsync(reservation.HotelId, lines, ct);
        // Phòng loại «Không lưu trú» (R-06-05-32): không bắt có khách, không kiểm giấy tờ, không nhắc đủ khách — mọi đường vào, kể cả lô.
        var nonLodging = await _roomTypes.AnyAsync(x => x.Id == room.RoomTypeId && x.IsNonLodging, ct);
        if (!nonLodging && guests.Count == 0)
            return Blocked(ReservationRules.CodeNoGuest, ReservationRules.MsgNoGuest, true);
        var lacking = nonLodging ? [] : guests.Where(x => x.DocumentState == ReservationRules.DocMissing).OrderBy(x => x.Id).ToList();
        if (lacking.Count > 0)
        {
            var shown = string.Join("; ", lacking.Take(10).Select(x => $"{x.FullName} ({x.DocumentReason})"));
            var more = lacking.Count > 10 ? $" và {lacking.Count - 10} khách khác" : string.Empty;
            return Blocked(ReservationRules.CodeMissingDocument,
                $"Khách thiếu giấy tờ: {shown}{more}. Hãy bổ sung giấy tờ của khách hoặc tick Không có giấy tờ rồi Check-in lại.", true);   // không chứa số giấy tờ (R-06-05-12)
        }

        if (physical.HousekeepingStatus is EHousekeepingStatus.Dirty or EHousekeepingStatus.Cleaning or EHousekeepingStatus.DoNotDisturb)
            warnings.Add($"Phòng {physical.Code} chưa sạch (trạng thái buồng phòng: {physical.HousekeepingStatus.ToDisplayName()})");
        if (!nonLodging && guests.Count < room.Adults + room.Childrens)
            warnings.Add($"Phòng {physical.Code} có {guests.Count} khách đã gán, ít hơn số khách đặt ({room.Adults} người lớn, {room.Childrens} trẻ em)");
        var lag = (AppClock.Now.Date - systemDate.Date).Days;   // [giờ-thật] cảnh báo ngày hệ thống trễ ngày ĐỒNG HỒ — cố ý so hai ngày
        if (lag >= 2)
            warnings.Add($"Ngày hệ thống {ReservationRules.ShowDate(systemDate)} trễ {lag} ngày so với ngày đồng hồ {ReservationRules.ShowDate(AppClock.Now)}. Hãy Đóng ngày; Check-in vẫn ghi theo ngày hệ thống");   // [giờ-thật] câu cảnh báo nêu ngày đồng hồ
        return new CheckInEvaluation(null, warnings, guests);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] TX-03 (R-06-05-17): khoá chia sẻ <c>TimeSystem</c> → khoá chia sẻ <c>Room</c> → khoá độc quyền <c>Reservation</c> → khoá độc quyền <c>ReservationRoom</c>; so <c>ExpectedStatus</c> / <c>ExpectedRoomId</c> (<c>ERR-STATE</c>, lưu) và <c>ExpectedDate</c> (<c>ERR-DAY</c>, KHÔNG lưu);
    /// kiểm CHẶN lại dưới khoá; có cảnh báo mà chưa <c>AcknowledgedWarnings</c> ⇒ từ chối; đủ giá đêm còn lại (VW-08) / có bảng giá giờ; chỉ đổi MỘT phòng-đơn. Vỡ <c>UX_ReservationRoom_RoomId_Checkin</c> ⇒ hoàn cả giao dịch, <c>ERR-ROOM</c>.
    /// [Side-effect] UPDATE <c>ReservationRoom</c> (Status 3, ActualCheckInTime = ngày hệ thống + giờ người dùng xác nhận — #102, StatusDateSystem, PrevStatusDateSystem, StatusChangedAt, UpdatedDate/User), dòng giá, <c>CheckInTime</c> khách, <c>Reservation.Status</c> (KHÔNG UpdatedDate); nhật ký <c>CheckIn</c>; EV-03; SAU commit gọi CMD-09 (Email rồi SMS) cho khách được tick — lỗi KHÔNG hoàn tác.
    /// </remarks>
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> CheckIn(CheckInCommand model, CancellationToken ct = default)
    {
        var response = await RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCheckInAsync(requestId, model, timeout, ct), null, ct);
        if (response is { Status: true, Data: { IsDuplicate: false } data } && model.ConsentCustomerIds is { Count: > 0 } consentIds)
            await GrantConsentsAsync(data, model, consentIds, ct);
        return response;
    }

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunCheckInAsync(string requestId, CheckInCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (!ReservationRules.TryParseDate(model.ExpectedDate, out var expectedDate))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedDate), "Thiếu ngày hệ thống đã hiện");

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (systemDate.Date != expectedDate.Date)
        {
            var changed = Reject<ReservationRoomSaveResultDTO>(ReservationRules.CodeErrDay,
                $"Ngày hệ thống đã đổi từ {ReservationRules.ShowDate(expectedDate)} sang {ReservationRules.ShowDate(systemDate)}. Tải lại màn hình rồi làm lại.");
            changed.Data.SystemDate = systemDate;
            return new Attempt<ReservationRoomSaveResultDTO>(changed);
        }

        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        // Khoá S phòng đọc trước khoá VÀ phòng giao diện đã thấy (ExpectedRoomId, Id tăng dần — A-146): RoomId đổi giữa lần đọc trước và khoá mà khớp ExpectedRoomId thì phòng đó vẫn đã bị khoá.
        var lockRooms = new[] { before.RoomId ?? 0, model.ExpectedRoomId ?? 0 }.Where(x => x > 0).Distinct().ToList();
        if (lockRooms.Count > 0)
            await _rowLock.LockRoomsAsync(lockRooms, RowLockMode.Shared, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;            // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        if (room.Status != EReservationRoomStatus.Booked || model.ExpectedStatus != EReservationRoomStatus.Booked || model.ExpectedRoomId != room.RoomId)
            return State<ReservationRoomSaveResultDTO>();

        var evaluation = await EvaluateCheckInAsync(room, reservation, systemDate, ct);
        if (evaluation.Block is { } block)
            return Stop<ReservationRoomSaveResultDTO>(block.Code, block.Message);
        if (evaluation.Warnings.Count > 0 && !model.AcknowledgedWarnings)
            return Stop<ReservationRoomSaveResultDTO>("CONFIRM_REQUIRED", string.Join("; ", evaluation.Warnings));

        var hotel = (await CurrentHotelAsync(ct))!;
        var missing = await CheckInPricesAsync(room, reservation, hotel, systemDate, ct);
        if (missing.Rows is null)
            return Stop<ReservationRoomSaveResultDTO>(missing.Code!, missing.Message!);

        var now = AppClock.Now;   // giờ THẬT — chỉ cho StatusChangedAt / UpdatedDate / CreatedDate / nhật ký (lessons #34)
        // dev chốt 2026-12-04 (decisions #101): giờ nhận THỰC TẾ người dùng xác nhận; kiểm TRƯỚC mọi lần ghi, sai ⇒ lỗi đúng ô.
        // ĐỔI 2026-12-04 theo dev (#102 mục 4, 7): mặc định = NGÀY HỆ THỐNG + giờ hiện tại (không phải ngày đồng hồ); giới hạn trên = BusinessNow (ngày đồng hồ đã qua ngày hệ thống ⇒ cả ngày hệ thống).
        var defaultStamp = ReservationActualTimeRules.CheckInDefault(now, systemDate, room.RentalType == ERentalType.Hour);   // chưa tới ngày hệ thống ⇒ giờ thật (dev 2026-12-11); thuê ngày đã qua ⇒ 23:59 (A-233)
        var actual = model.ActualCheckInTime is { } requested ? ReservationActualTimeRules.Minute(requested) : defaultStamp;
        if (model.ActualCheckInTime is not null && ReservationActualTimeRules.CheckInIssue(actual, now, systemDate) is { } actualIssue)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ActualCheckInTime), actualIssue);
        room.Status = EReservationRoomStatus.Checkin;
        room.ActualCheckInTime = actual;
        room.PrevStatusDateSystem = room.StatusDateSystem;
        room.StatusDateSystem = DateOnly.FromDateTime(systemDate);
        room.StatusChangedAt = now;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);   // UX_ReservationRoom_RoomId_Checkin: chốt cuối INV-15 (R-06-05-21)

        var effective = await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective && x.Date >= systemDate.Date, ct);
        foreach (var price in effective)
        {
            price.RoomId = room.RoomId;
            price.Status = EReservationRoomStatus.Checkin;
            _prices.Update(price);
        }

        if (missing.Rows.Count > 0)
            await _prices.AddRangeAsync([.. missing.Rows.Select(x => new ReservationRoomPrice
            {
                ReservationRoomId = room.Id, RoomId = room.RoomId, Date = x.Date, Price = x.Price, IsEffective = true, IsNET = x.IsNET, Status = EReservationRoomStatus.Checkin, CreatedDate = now, CreatedUser = _currentUser.UserId,
                IsManual = false,   // đêm bù luôn theo bảng giá (decisions #97)
                RatePlanId = room.RatePlanId,   // đêm bù theo gói của phòng-đơn (A-237)
            })], ct);
        if (effective.Count > 0 || missing.Rows.Count > 0)
            await _prices.SaveChangesAsync(ct);

        foreach (var guest in await _guests.GetAllAsync(x => x.ReservationRoomId == room.Id && x.CheckOutTime == null, ct))
        {
            guest.CheckInTime = actual;   // khách gán lúc Booked nhận ActualCheckInTime (R-06-05-19)
            _guests.Update(guest);
        }

        await _guests.SaveChangesAsync(ct);

        var siblings = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var derived = DeriveStatus(siblings.Select(x => x.Status).ToList());
        if (derived != reservation.Status)
        {
            reservation.Status = derived;   // KHÔNG điền UpdatedDate / UpdatedUser (R-06-05-30)
            _reservations.Update(reservation);
            await _reservations.SaveChangesAsync(ct);
        }

        await LogAsync(reservation.Id, $"CheckIn: {await RoomNameAsync(room, ct)} của đơn {reservation.BookingReference}: Trạng thái: {EReservationRoomStatus.Booked.ToDisplayName()} → {EReservationRoomStatus.Checkin.ToDisplayName()}, giờ nhận thực tế {ReservationActualTimeRules.LogText(actual, defaultStamp, now)}");
        var consent = model.ConsentCustomerIds ?? [];
        await _events.PublishAsync(new ReservationRoomCheckedInEvent(hotel.Id, reservation.Id, room.Id, room.RoomId!.Value,
            [.. evaluation.Guests.Where(x => x.CheckOutTime == null).Select(x => new ReservationCheckedInGuest(x.CustomerId, consent.Contains(x.CustomerId)))], systemDate, actual), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    private sealed record PriceCheck(List<(DateTime Date, decimal Price, bool? IsNET)>? Rows, string? Code = null, string? Message = null);

    /// <summary>
    /// R-06-05-16: đủ giá các đêm còn lại (ghi dòng đêm thiếu) hoặc có bảng giá giờ; thiếu ⇒ <c>Rows</c> null kèm mã và câu. Đêm thiếu LUÔN tra VW-08 theo nhóm đối tác của đơn — MỌI phòng-đơn,
    /// kể cả phòng-đơn giá tay (ĐỔI 2026-12-04 theo dev, decisions #97: KHÔNG chép giá tay, KHÔNG đọc <c>ReservationRoom.Price</c>; muốn giá khác ⇒ sửa tay ở lưới «Sửa giá»).
    /// </summary>
    private async Task<PriceCheck> CheckInPricesAsync(ReservationRoom room, Reservation reservation, Hotel hotel, DateTime systemDate, CancellationToken ct)
    {
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct);
        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
        if (room.RentalType == ERentalType.Hour)
        {
            var quote = await QuoteAsync(hotel.Id, room.RoomTypeId, reservation.PartnerGroupId, ERentalType.Hour, systemDate, systemDate, hotel.MinutesBlock, ct);
            return quote.MissingCode is null ? new PriceCheck([])
                : new PriceCheck(null, ReservationRules.CodeMissingTier, $"Chưa có bảng giá giờ cho {type?.Name}, {group?.Name}. Thêm bảng giá giờ ở Bảng giá rồi Check-in lại.");
        }

        var have = (await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective, ct)).Select(x => x.Date.Date).ToHashSet();
        var rows = new List<(DateTime, decimal, bool?)>();
        var absent = new List<string>();
        for (var night = (room.CheckInTime.Date > systemDate.Date ? room.CheckInTime.Date : systemDate.Date); night < room.CheckOutTime.Date; night = night.AddDays(1))
        {
            if (have.Contains(night))
                continue;

            var result = await _dayPrices.GetDayPriceAsync(new DayPriceQuery(hotel.Id, room.RoomTypeId, reservation.PartnerGroupId, night), ct);
            if (result.Price is { } price)
                rows.Add((night, price, result.IsNET));
            else
                absent.Add(ReservationEditRules.MsgMissingTablePrice(type?.Name, night));   // không có ô giá tay ở Check-in (decisions #97)
        }

        return absent.Count > 0 ? new PriceCheck(null, ReservationRules.CodeMissingPrice, string.Join(Environment.NewLine, absent.Take(ReservationRules.MaxMissingNights))) : new PriceCheck(rows);
    }

    /// <summary>SAU commit: CMD-09 Email rồi SMS cho từng khách được tick; lệnh Email lỗi ⇒ không gọi SMS; lỗi KHÔNG hoàn tác Check-in (R-06-05-24).</summary>
    private async Task GrantConsentsAsync(ReservationRoomSaveResultDTO result, CheckInCommand model, List<int> customerIds, CancellationToken ct)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var inRoom = (await _guests.GetAllAsync(x => x.ReservationRoomId == result.ReservationRoomId && x.CheckOutTime == null, ct)).Select(x => x.CustomerId).ToHashSet();
            var names = await LoadCustomersAsync(hotelId, customerIds.Where(inRoom.Contains), ct);
            foreach (var id in customerIds.Distinct().Where(inRoom.Contains))
            {
                var failed = false;
                foreach (var channel in new[] { ENotificationChannel.Email, ENotificationChannel.Sms })
                {
                    var grant = await _customerCommands.GrantConsentAsync(new GrantCustomerConsentCommand
                    {
                        HotelId = hotelId, CustomerId = id, Channel = channel, IsAllowed = true, ConsentSource = EConsentSource.CheckIn,
                        RequestId = $"{model.RequestId.Trim()[..Math.Min(model.RequestId.Trim().Length, 44)]}|{id}|{(int)channel}",
                    }, ct);
                    if (!grant.Status) { failed = true; break; }
                }

                if (failed)
                    result.ConsentMessages.Add($"Đã Check-in; chưa ghi được đồng ý nhận thông báo của {Cell<string>(names.GetValueOrDefault(id), "FullName")}, hãy bật lại ở màn khách");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Check-in: ghi đồng ý nhận thông báo lỗi sau commit");
            result.ConsentMessages.Add("Đã Check-in; chưa ghi được đồng ý nhận thông báo, hãy bật lại ở màn khách");
        }
    }
}
