using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Thêm phòng — K03 <c>AddRoom</c> và cập nhật phòng-đơn (đổi ngày, số khách, ghi chú, rút ngắn) — F-06-04, TX-01.</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K03 (R-06-04-15, -26): TX-01 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> (<c>ERR-DAY</c>) → khoá applock tồn (A-109) → khoá <c>Room</c> (khi có) → khoá độc quyền <c>Reservation</c> → đơn Booked / Checkin + <c>Expected*</c> (<c>ERR-STATE</c>)
    /// → ngày (≥ ngày hệ thống, sau ngày nhận) → loại phòng cùng khách sạn đang Sử dụng → CF-10 tính MỌI trạng thái (<c>ERR-LIMIT</c>) → Tồn THẬT (<c>HET_PHONG</c>, ĐỔI 2026-12-04 — decisions #95) → giá VW-08 hoặc giá nhập tay (<c>THIEU_GIA</c> / <c>THIEU_MOC_GIO</c>) → phòng (INV-15) }.
    /// [Side-effect] INSERT MỘT <c>ReservationRoom</c> Booked (<c>StatusDateSystem</c> trống) + <c>ReservationRoomPrice</c> từng đêm; tính lại <c>Reservation.Status</c>; nhật ký <c>AddRoom</c>; EV-20 <c>THEM_PHONG</c>.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> AddRoom(AddReservationRoomCommand model, bool canSetManualPrice, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunAddRoomAsync(requestId, model, canSetManualPrice, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunAddRoomAsync(string requestId, AddReservationRoomCommand model, bool canSetManualPrice, TimeSpan timeout, CancellationToken ct, ChannelReservationOverride? channel = null)
    {
        // Giá nhập tay cần quyền RIÊNG SetManualPrice (dev chốt 2026-12-04, review Tạo đơn #1) — chặn TRƯỚC mọi khoá / ghi.
        if (model.UseManualPrice && !canSetManualPrice)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeManualPriceForbidden, ReservationRules.MsgManualPriceForbidden);
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (model.RoomTypeId is not > 0)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), ReservationRules.MsgRoomTypeInvalid);
        if (model.CheckInTime is not { } checkIn || model.CheckOutTime is not { } checkOut)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgCheckOutDay);
        if (!ReservationEditRules.GuestCountValid(model.Adults) || !ReservationEditRules.GuestCountValid(model.Childrens) || !ReservationEditRules.GuestCountValid(model.Babies))
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeGuestCount, ReservationEditRules.MsgGuestCount);
        string? manualReason = null;
        if (model.UseManualPrice)
        {
            if (ReservationEditRules.CheckReason(model.ManualPriceReason, true, out manualReason) is { } reasonError)
                return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, reasonError);
            // DC-11 / R-06-02-13: giá nhập tay NGUYÊN ĐỒNG 0..MaxPrice — cùng hàm kiểm với Tạo đơn / lưới giá (ReservationPriceGridRules.PriceValid); lẻ đồng ⇒ lỗi ở ô Giá, không để vỡ CK_ReservationRoom(Price)_Price.
            if (model.ManualPrice is not { } manual || !ReservationPriceGridRules.PriceValid(manual))
                return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ManualPrice), ReservationRules.MsgManualPrice);
        }

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        await _rowLock.LockAvailabilityAsync(timeout, ct);   // A-109: khoá TRƯỚC khi đọc Tồn, giữ tới commit
        if (model.RoomId is { } lockRoom)
            await _rowLock.LockRoomsAsync([lockRoom], RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(model.ReservationId, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == model.ReservationId, false, ct);
        if (reservation is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || reservation.Status != model.ExpectedStatus
            || !ReservationEditRules.SameStamp(model.ExpectedUpdatedDate, reservation.UpdatedDate))
            return State<ReservationRoomSaveResultDTO>();

        var rental = reservation.RentalType;
        // Thuê NGÀY: DÙNG giờ client gửi, thiếu giờ (00:00) mới lấy giờ CHUẨN CF-07 (ĐỔI 2026-12-04 theo dev, decisions #103 — thay #98); thuê giờ giữ nguyên.
        var addStandard = await StandardTimesAsync(ct);
        checkIn = ReservationRules.StayStamp(rental, checkIn, addStandard.In);
        checkOut = ReservationRules.StayStamp(rental, checkOut, addStandard.Out);
        if (checkIn.Date < systemDate.Date && channel is not { AllowPastArrival: true })
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckInTime), $"{ReservationRules.MsgCheckInPast} {ReservationRules.ShowDate(systemDate)}");
        if (ReservationRules.StayTooLong(checkIn, checkOut))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgStayTooLong);
        if (rental == ERentalType.Day ? checkOut.Date <= checkIn.Date : checkOut <= checkIn)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckOutTime), rental == ERentalType.Day ? ReservationRules.MsgCheckOutDay : ReservationRules.MsgCheckOutHour);
        if (model.UseManualPrice && rental == ERentalType.Hour)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.UseManualPrice), ReservationRules.MsgManualNotForHour);

        await _roomTypes.RequireSameHotelAsync(model.RoomTypeId.Value, ct);
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == model.RoomTypeId.Value, cancellationToken: ct);
        if (type is not { Status: true })
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), ReservationRules.MsgRoomTypeInvalid);

        var hotel = (await CurrentHotelAsync(ct))!;
        var siblings = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        if (siblings.Count + 1 > hotel.MaxRoomsPerReservation)
        {
            var closed = siblings.Any(x => x.Status is EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow)
                ? " Phòng Cancelled hoặc No-show vẫn tính vào giới hạn; hãy tạo đơn mới cho phần phòng cần thêm." : string.Empty;
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeErrLimit,
                $"Vượt giới hạn: một đơn tối đa {hotel.MaxRoomsPerReservation} phòng. Giảm số lượng hoặc liên hệ quản lý để đổi giới hạn.{closed}");
        }

        var warnings = new List<string>();
        // Tồn THẬT (ĐỔI 2026-12-04 theo dev — decisions #95): thiếu ở bất kỳ đêm ⇒ HET_PHONG ô RoomTypeId, không ghi; có RoomId vẫn kiểm (phòng trống vật lý chưa chắc còn Tồn của loại).
        // Thuê giờ ⇒ StockSpans rỗng ⇒ không kiểm Tồn (#95.1); RoomId (nếu có) vẫn qua INV-15 ở CheckRoomFreeAsync bên dưới.
        var settings = ReservationStockSettings.Of(hotel);   // Tồn theo khoảng thời gian (decisions #104): [giờ nhận, giờ trả + đệm CF-17)
        if (await StockCheckAsync(type.Id, type.Name, StockSpans(rental, checkIn, checkOut, settings), checkIn, checkOut, nameof(model.RoomTypeId), settings, ct) is { } shortage)
        {
            channel?.Shortages.Add(shortage);
            return NoRooms<ReservationRoomSaveResultDTO>(shortage);
        }

        var adults = model.Adults ?? type.GuestNumber;
        if (adults + (model.Childrens ?? 0) > type.GuestNumber)
            warnings.Add($"Số khách vượt sức chứa {type.GuestNumber} của loại phòng ({type.Name})");

        // ── Giá: thuê giờ ⇒ chỉ kiểm có bảng giá giờ; thuê ngày ⇒ VW-08 một lần cho (loại phòng, nhóm, khoảng) hoặc giá nhập tay ──
        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
        var nightly = new List<(DateTime Date, decimal Price, bool? IsNET)>();
        if (rental == ERentalType.Hour)
        {
            var hour = await QuoteAsync(hotel.Id, type.Id, reservation.PartnerGroupId, ERentalType.Hour, checkIn, checkOut, hotel.MinutesBlock, ct);
            if (hour.MissingCode is not null)
                return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingTier, $"Chưa có bảng giá giờ cho {type.Name}, {group?.Name}. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày.");
        }
        else if (model.UseManualPrice)
        {
            // Lệnh của kênh bán: mỗi đêm một giá của kênh (đã gồm thuế phí); thiếu một đêm ⇒ THIEU_GIA, không lấy bảng giá bù (R-16-07-3).
            foreach (var night in ReservationEditRules.Nights(checkIn, checkOut))
            {
                if (channel?.NightPrices is null)
                    nightly.Add((night, model.ManualPrice!.Value, true));
                else if (channel.NightPrices.TryGetValue(night.Date, out var channelPrice))
                    nightly.Add((night, channelPrice, true));
                else
                    return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingPrice, ChannelOrderReasons.MsgMissingPrice(night));
            }
        }
        else
        {
            var quote = await QuoteAsync(hotel.Id, type.Id, reservation.PartnerGroupId, ERentalType.Day, checkIn, checkOut, hotel.MinutesBlock, ct);
            var absent = quote.Nights.Where(x => x.Price is null).Select(x =>
                $"Chưa có giá của loại phòng {type.Name}, nhóm đối tác {group?.Name}, đêm {ReservationRules.ShowDate(x.Date)}. Cập nhật bảng giá hoặc nhập giá thủ công.").ToList();
            if (absent.Count > 0)
                return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingPrice, string.Join(Environment.NewLine, absent.Take(ReservationRules.MaxMissingNights)));
            nightly.AddRange(quote.Nights.Select(x => (x.Date, x.Price!.Value, x.IsNET)));
        }

        if (model.RoomId is { } roomId && await CheckRoomFreeAsync<ReservationRoomSaveResultDTO>(roomId, type.Id, checkIn, checkOut, 0, systemDate, hotel, ct) is { } roomError)
            return roomError;

        // ── Ghi ──
        var now = AppClock.Now;
        var room = new ReservationRoom
        {
            ReservationId = reservation.Id, RoomTypeId = type.Id, RoomId = model.RoomId, Status = EReservationRoomStatus.Booked, RentalType = rental, CheckInTime = checkIn, CheckOutTime = checkOut,
            Adults = adults, Childrens = model.Childrens ?? 0, Babies = model.Babies ?? 0, IsBreakfast = model.IsBreakfast ?? false, Note = Trim(model.Note),
            IsDefaultPrice = !model.UseManualPrice, Price = model.UseManualPrice ? model.ManualPrice!.Value : 0,
            StdCheckInTime = TimeOnly.TryParse(hotel.SettingCheckInTime, CultureInfo.InvariantCulture, out var stdIn) ? stdIn : null,
            StdCheckOutTime = TimeOnly.TryParse(hotel.SettingCheckOutTime, CultureInfo.InvariantCulture, out var stdOut) ? stdOut : null,
            CreatedDate = now, CreatedUser = _currentUser.UserId,
        };
        await _reservationRooms.AddAsync(room, ct);
        await _reservationRooms.SaveChangesAsync(ct);
        if (nightly.Count > 0)
        {
            await _prices.AddRangeAsync([.. nightly.Select(n => new ReservationRoomPrice
            {
                ReservationRoomId = room.Id, RoomId = room.RoomId, Date = n.Date, Price = n.Price, IsEffective = true, IsNET = n.IsNET, Status = EReservationRoomStatus.Booked, CreatedDate = now, CreatedUser = _currentUser.UserId,
                IsManual = model.UseManualPrice,   // đêm giá tay (ĐỔI 2026-12-03)
            })], ct);
            await _prices.SaveChangesAsync(ct);
        }

        var derived = DeriveStatus([.. siblings.Select(x => x.Status), EReservationRoomStatus.Booked]);
        await LogAsync(reservation.Id, $"AddRoom: thêm phòng {PmsText.RoomMark(room.Id)} ({ChangeLogText.Quote(type.Name)}, {ReservationRules.ShowDate(checkIn)} → {ReservationRules.ShowDate(checkOut)}) vào đơn {reservation.BookingReference}"
            + (channel?.NightPrices is not null ? $"; giá theo kênh, tổng {ReservationEditRules.Money(nightly.Sum(x => x.Price))} (đã gồm thuế phí), lý do {ChangeLogText.Quote(manualReason, ReservationEditRules.ReasonMaxLength)}"
                : model.UseManualPrice ? $"; giá nhập tay {ReservationEditRules.Money(model.ManualPrice!.Value)} (đã gồm thuế phí), lý do {ChangeLogText.Quote(manualReason, ReservationEditRules.ReasonMaxLength)}" : string.Empty));
        if (derived != reservation.Status)
        {
            await LogAsync(reservation.Id, $"AddRoom: Trạng thái: {reservation.Status.ToDisplayName()} → {derived.ToDisplayName()}");
            reservation.Status = derived;
            _reservations.Update(reservation);
            await _reservations.SaveChangesAsync(ct);
        }

        await _events.PublishAsync(new ReservationChangedEvent(hotel.Id, reservation.Id, room.Id, ReservationEditRules.KindAddRoom, null, null, checkIn, checkOut, requestId), ct);
        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, Warnings = warnings };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);   // cảnh báo gắn TRƯỚC khi lưu ⇒ gửi lại (ERR-DUP) vẫn thấy (A-146)
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-3, -7…14, -23, -26: TX-01 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> → (đổi ngày) applock tồn → khoá <c>Room</c> → khoá độc quyền <c>Reservation</c> → khoá độc quyền <c>ReservationRoom</c>
    /// → <c>Expected*</c> (<c>ERR-STATE</c>) → khoá theo trạng thái: Booked đổi được ngày nhận / trả; Checkin chỉ ngày trả (thuê ngày ≥ ngày hệ thống + 1 — <c>CHECKOUT_BELOW_CUTOFF</c>), rút ngắn cần quyền ShortenStay + lý do
    /// → đêm bị cắt đã có tiền phòng (VW-06) ⇒ <c>NIGHT_HAS_CHARGE</c> → GATE-01: có phòng ⇒ INV-15 (<c>ERR-ROOM</c>); đêm MỚI (có hay chưa phòng) ⇒ Tồn THẬT (<c>HET_PHONG</c>, ĐỔI 2026-12-04 — decisions #95) → giá các đêm mới (<c>THIEU_GIA</c>) }.
    /// [Side-effect] UPDATE <c>CheckInTime</c> / <c>CheckOutTime</c> / số khách / bữa sáng / ghi chú / <c>RoomId</c> + <c>UpdatedDate/User</c>; INSERT dòng giá đêm mới; <c>IsEffective</c> false cho đêm bị cắt (KHÔNG xoá); nhật ký; EV-20 <c>DOI_NGAY</c> khi đổi ngày.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> EditRoom(EditReservationRoomCommand model, bool canShortenStay, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunEditRoomAsync(requestId, model, canShortenStay, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunEditRoomAsync(string requestId, EditReservationRoomCommand model, bool canShortenStay, TimeSpan timeout, CancellationToken ct, ChannelReservationOverride? channel = null)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (model.CheckInTime is not { } newIn || model.CheckOutTime is not { } newOut)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgCheckOutDay);
        if (model.Adults is null || model.Childrens is null || model.Babies is null
            || !ReservationEditRules.GuestCountValid(model.Adults) || !ReservationEditRules.GuestCountValid(model.Childrens) || !ReservationEditRules.GuestCountValid(model.Babies))
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeGuestCount, ReservationEditRules.MsgGuestCount);
        if (ReservationEditRules.CheckReason(model.ShortenStayReason, false, out var shortenReason) is { } tooLong)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ShortenStayReason), tooLong);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (before.CheckInTime != newIn || before.CheckOutTime != newOut || (model.RoomId is { } asked && asked != before.RoomId))
            await _rowLock.LockAvailabilityAsync(timeout, ct);
        await _rowLock.LockRoomsAsync(new[] { before.RoomId ?? 0, model.RoomId ?? 0 }.Where(x => x > 0).ToList(), RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        if (room.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || room.Status != model.ExpectedStatus
            || reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || !ReservationEditRules.SameStamp(model.ExpectedUpdatedDate, room.UpdatedDate))
            return State<ReservationRoomSaveResultDTO>();

        var rental = room.RentalType;
        if (rental == ERentalType.Day)
        {
            // Thuê NGÀY (ĐỔI 2026-12-04 theo dev, decisions #103 — thay #98): DÙNG giờ client gửi; thiếu giờ (00:00) ⇒ ngày giữ ⇒ mốc đang lưu, ngày đổi ⇒ giờ CHUẨN CF-07.
            var standard = await StandardTimesAsync(ct);
            newIn = ReservationRules.EditStamp(rental, newIn, room.CheckInTime, standard.In);
            newOut = ReservationRules.EditStamp(rental, newOut, room.CheckOutTime, standard.Out);
        }
        var targetRoomId = model.RoomId ?? room.RoomId;
        if (room.Status == EReservationRoomStatus.Checkin)
        {
            if (newIn != room.CheckInTime)
                return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeNotAllowed, "Phòng đã Check-in, không đổi được ngày nhận");
            if (targetRoomId != room.RoomId)
                return Stop<ReservationRoomSaveResultDTO>("NOT_SUPPORTED", "Phòng đã Check-in, đổi phòng bằng chức năng Đổi phòng");
            var cutoff = rental == ERentalType.Day ? systemDate.Date.AddDays(1) : systemDate.Date;
            if (newOut.Date < cutoff)
                return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeCheckoutBelowCutoff, rental == ERentalType.Day
                    ? $"Ngày trả không được nhỏ hơn ngày hệ thống cộng 1 ({ReservationRules.ShowDate(cutoff)})"
                    : $"Ngày trả không được nhỏ hơn ngày hệ thống ({ReservationRules.ShowDate(cutoff)})");
            if (newOut.Date < room.CheckOutTime.Date)
            {
                if (!canShortenStay)
                    return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeNotAllowed, ReservationEditRules.MsgShortenNotAllowed);
                if (shortenReason is null)
                    return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);
            }
        }
        else if (newIn.Date < systemDate.Date && channel is not { AllowPastArrival: true })
            return Stop<ReservationRoomSaveResultDTO>("CHECKIN_BEFORE_SYSTEM_DATE", $"{ReservationRules.MsgCheckInPast} {ReservationRules.ShowDate(systemDate)}");

        if (rental == ERentalType.Day ? newOut.Date <= newIn.Date : newOut <= newIn)
            return Stop<ReservationRoomSaveResultDTO>("CHECKOUT_NOT_AFTER", rental == ERentalType.Day ? ReservationRules.MsgCheckOutDay : ReservationRules.MsgCheckOutHour);
        if (ReservationRules.StayTooLong(newIn, newOut))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgStayTooLong);

        var datesChanged = newIn != room.CheckInTime || newOut != room.CheckOutTime;
        if (targetRoomId != room.RoomId && !datesChanged)   // Q1 (điều phối chốt, review #28 đợt 2): không đổi ngày thì KHÔNG đổi phòng ở đây
            return Stop<ReservationRoomSaveResultDTO>("NOT_SUPPORTED", ReservationEditRules.MsgRoomChangeWithoutDates);
        var oldNights = rental == ERentalType.Day ? ReservationEditRules.Nights(room.CheckInTime, room.CheckOutTime) : [];
        var newNights = rental == ERentalType.Day ? ReservationEditRules.Nights(newIn, newOut) : [];
        var cut = oldNights.Except(newNights).ToList();
        var added = newNights.Except(oldNights).ToList();
        if (cut.Count > 0 && await FirstChargedNightAsync(room, cut, systemDate, ct) is { } charged)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeNightHasCharge, ReservationEditRules.MsgNightHasCharge(charged));

        // ── GATE-01 (LF-M06-01): có phòng ⇒ INV-15 chặn cứng; RỒI Tồn THẬT cho các đêm MỚI (làm dài thêm / gia hạn — ĐỔI 2026-12-04 theo dev, decisions #95: áp CẢ phòng-đơn đã có phòng,
        //    vì phòng trống vật lý chưa chắc còn Tồn của loại khi phòng-đơn chưa xếp cùng loại đã giữ hết) ⇒ HET_PHONG ô CheckOutTime (kéo ngày trả) / CheckInTime (kéo ngày nhận sớm), không ghi ──
        var hotel = (await CurrentHotelAsync(ct))!;
        var warnings = new List<string>();
        if (targetRoomId is { } target && (datesChanged || target != room.RoomId))
        {
            if (await CheckRoomFreeAsync<ReservationRoomSaveResultDTO>(target, room.RoomTypeId, newIn, newOut, room.Id, systemDate, hotel, ct) is { } roomError)
            {
                if (channel is not { UnassignOnConflict: true })
                    return roomError;
                targetRoomId = null;   // R-06-04-32 CAN_XEP_LAI: kênh đổi ngày là việc đã rồi ⇒ bỏ xếp phòng, lễ tân xếp lại
                channel.Notes.Add($"Bỏ xếp phòng vì ngày mới trùng lịch hoặc phòng bị khoá ({ReservationRules.ShowDate(newIn)} – {ReservationRules.ShowDate(newOut)})");
            }
        }

        if (datesChanged)
        {
            // Tồn theo khoảng thời gian (decisions #104): CHỈ phần khoảng MỚI (khoảng mới trừ khoảng cũ, cả hai gồm đệm CF-17) — đổi ngày / giờ làm dài thêm, gia hạn, trả muộn hơn;
            // thuê giờ (đổi giờ) ⇒ rỗng ⇒ không kiểm Tồn (#95.1); INV-15 ở trên vẫn chạy.
            // SỬA 2026-12-04 (review độc lập, decisions #106 mục 1): khoảng CŨ = khoảng phòng-đơn ĐANG chiếm Tồn (HeldSpan — Checkin quá hạn / trả hôm nay giữ tới 0:00 sau ngày hệ thống, #102 / #104),
            // KHÔNG phải [giờ nhận, giờ trả + đệm) ⇒ phần THÊM không bao giờ chồng chính phòng-đơn này (trước: gia hạn khách quá hạn báo HET_PHONG giả; quá hạn ≥ 2 ngày phần thêm còn bắt đầu từ quá khứ).
            // Áp cả lô «Đổi ngày trả» (F-06-11 gọi đúng lệnh này). Không quá hạn ⇒ y hệt StockSpans.
            // ĐỔI 2026-12-04 theo dev (#107 mục 1): quá hạn ⇔ giờ trả dự kiến < GIỜ NGHIỆP VỤ HIỆN TẠI (_availability.BusinessNow — cùng nguồn với Tồn / INV-15); chính phòng-đơn vẫn bị loại trừ (#106.1).
            // SỬA 2026-12-04 (review lần 3 đợt #107 — decisions #108): đọc giờ nghiệp vụ MỘT lần, dùng CHUNG cho phần cũ (HeldSpan) và quét Tồn (CheckDemandAsync bản nhận businessNow);
            // trước: hai lần đọc đồng hồ ⇒ đồng hồ nhảy qua giờ trả giữa hai lần ⇒ phần cũ «chưa quá hạn» mà quét Tồn coi chính phòng-đơn «quá hạn» ⇒ HET_PHONG oan.
            var settings = ReservationStockSettings.Of(hotel);
            var businessNow = _availability.BusinessNow(systemDate);
            List<(DateTime From, DateTime To)> oldSpans = ReservationStockTimeline.HeldSpan(room, businessNow, settings.Buffer) is { } heldNow ? [heldNow] : [];
            var newSpans = StockSpans(rental, newIn, newOut, settings);
            var extra = newSpans.Count == 0 ? [] : oldSpans.Count == 0 ? newSpans : ReservationStockTimeline.Subtract(newSpans[0], oldSpans[0]);
            if (extra.Count > 0)
            {
                var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct);
                var later = oldSpans.Count == 0 || extra.Max(x => x.To) > oldSpans[0].To;
                var field = later ? nameof(model.CheckOutTime) : nameof(model.CheckInTime);
                var shownTo = extra.Max(x => x.To) - settings.Buffer;
                if (await StockCheckAsync(room.RoomTypeId, type?.Name, extra, extra.Min(x => x.From), shownTo > extra.Min(x => x.From) ? shownTo : extra.Min(x => x.From).AddDays(1), field, settings, businessNow, ct) is { } shortage)
                {
                    channel?.Shortages.Add(shortage);
                    return NoRooms<ReservationRoomSaveResultDTO>(shortage);
                }
            }
        }

        // ── Giá các đêm mới (thuê ngày): LUÔN tra VW-08 theo nhóm đối tác của đơn, MỌI phòng-đơn kể cả phòng-đơn giá tay (ĐỔI 2026-12-04 theo dev, decisions #97 — KHÔNG chép giá tay,
        //    KHÔNG đọc ReservationRoom.Price); thiếu ⇒ THIEU_GIA, không ghi. Muốn giá khác ⇒ người dùng sửa tay ở lưới «Sửa giá» (EditRoomPrices, R-06-04-17) ──
        var newRows = new List<ReservationRoomPrice>();
        if (added.Count > 0 && channel?.NightPrices is { } channelPrices)
        {
            foreach (var night in added)
            {
                if (!channelPrices.TryGetValue(night.Date, out var channelPrice))
                    return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingPrice, ChannelOrderReasons.MsgMissingPrice(night));
                newRows.Add(new ReservationRoomPrice
                {
                    ReservationRoomId = room.Id, RoomId = targetRoomId, Date = night, Price = channelPrice, IsEffective = true, IsNET = true, IsManual = true, Status = room.Status,
                    CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId, RatePlanId = room.RatePlanId,
                });
            }
        }
        else if (added.Count > 0)
        {
            var now0 = AppClock.Now;
            // VW-08 theo KHOẢNG một lần (QuoteAsync như AddRoom), không tra từng đêm (review #28 đợt 2)
            var quoted = (await QuoteAsync(hotel.Id, room.RoomTypeId, reservation.PartnerGroupId, ERentalType.Day, added.Min(), added.Max().AddDays(1), hotel.MinutesBlock, ct)).Nights.ToDictionary(x => x.Date.Date);
            var absent = new List<DateTime>();
            foreach (var night in added)
            {
                if (!quoted.TryGetValue(night.Date, out var found) || found.Price is not { } price)
                {
                    absent.Add(night.Date);
                    continue;
                }

                newRows.Add(new ReservationRoomPrice
                {
                    ReservationRoomId = room.Id, RoomId = targetRoomId, Date = night, Price = price, IsEffective = true, IsNET = found.IsNET, Status = room.Status, CreatedDate = now0, CreatedUser = _currentUser.UserId,
                    IsManual = false,   // đêm mới luôn theo bảng giá (decisions #97)
                    RatePlanId = room.RatePlanId,   // đêm gia hạn theo gói của phòng-đơn (A-237)
                });
            }

            if (absent.Count > 0)
            {
                // Câu «Chưa có giá trong bảng giá …» (không có ô giá tay ở đây — decisions #97) gắn ô ngày đã kéo: đêm thiếu trước mọi đêm cũ ⇒ CheckInTime, còn lại ⇒ CheckOutTime
                var typeName = (await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct))?.Name;
                var field = oldNights.Count > 0 && absent.Min() < oldNights.Min() ? nameof(model.CheckInTime) : nameof(model.CheckOutTime);
                var gap = APIResponseWith<ReservationRoomSaveResultDTO>.WithMessage(false,
                    string.Join(Environment.NewLine, absent.Take(ReservationRules.MaxMissingNights).Select(n => ReservationEditRules.MsgMissingTablePrice(typeName, n))), field);
                gap.Data = new ReservationRoomSaveResultDTO { ResultCode = ReservationRules.CodeMissingPrice };
                return new Attempt<ReservationRoomSaveResultDTO>(gap);
            }
        }

        // ── Ghi ──
        var lines = new List<string>();
        var roomName = await RoomNameAsync(room, ct);
        void Plain(string field, string? oldValue, string? newValue) { if (oldValue != newValue) lines.Add($"EditRoom: {roomName}: {field}: {ChangeLogText.Quote(oldValue)} → {ChangeLogText.Quote(newValue)}"); }
        string Stamp(DateTime value) => value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var oldIn = room.CheckInTime;
        var oldOut = room.CheckOutTime;
        Plain("Giờ nhận", Stamp(oldIn), Stamp(newIn));
        Plain("Giờ trả", Stamp(oldOut), Stamp(newOut));
        Plain("Người lớn", room.Adults.ToString(CultureInfo.InvariantCulture), model.Adults.Value.ToString(CultureInfo.InvariantCulture));
        Plain("Trẻ em", room.Childrens.ToString(CultureInfo.InvariantCulture), model.Childrens.Value.ToString(CultureInfo.InvariantCulture));
        Plain("Em bé", room.Babies.ToString(CultureInfo.InvariantCulture), model.Babies.Value.ToString(CultureInfo.InvariantCulture));
        Plain("Có bữa sáng", ChangeLogText.FlagText(room.IsBreakfast, "có", "không"), ChangeLogText.FlagText(model.IsBreakfast ?? room.IsBreakfast, "có", "không"));
        Plain("Ghi chú", room.Note, Trim(model.Note));
        if (room.RoomId != targetRoomId)
        {
            var roomCodes = (await _rooms.GetAllAsync(x => x.Id == room.RoomId || x.Id == targetRoomId, ct)).ToDictionary(x => x.Id, x => x.Code);
            Plain("Phòng", room.RoomId is { } from ? roomCodes.GetValueOrDefault(from) : null, targetRoomId is { } to ? roomCodes.GetValueOrDefault(to) : null);
        }
        if (cut.Count > 0)
            lines.Add($"EditRoom: {roomName}: bỏ {cut.Count} đêm ({string.Join(", ", cut.Select(ReservationRules.ShowDate))})"
                + (shortenReason is not null && room.Status == EReservationRoomStatus.Checkin ? $", lý do rút ngày trả {ChangeLogText.Quote(shortenReason, ReservationEditRules.ReasonMaxLength)}" : string.Empty));

        if (lines.Count > 0)
        {
            var roomChanged = targetRoomId != room.RoomId;
            room.CheckInTime = newIn;
            room.CheckOutTime = newOut;
            room.Adults = model.Adults.Value;
            room.Childrens = model.Childrens.Value;
            room.Babies = model.Babies.Value;
            room.IsBreakfast = model.IsBreakfast ?? room.IsBreakfast;
            room.Note = Trim(model.Note);
            room.RoomId = targetRoomId;
            room.UpdatedDate = AppClock.Now;
            room.UpdatedUser = _currentUser.UserId;
            foreach (var line in lines)
                await LogAsync(reservation.Id, line);
            _reservationRooms.Update(room);
            await _reservationRooms.SaveChangesAsync(ct);

            var priceRows = await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective, ct);
            foreach (var row in priceRows.Where(x => cut.Contains(x.Date.Date)))
            {
                row.IsEffective = false;   // đêm bị cắt: KHÔNG xoá (R-06-04-13)
                _prices.Update(row);
            }

            if (roomChanged)
                foreach (var row in priceRows.Where(x => x.IsEffective && x.Date >= systemDate.Date))
                {
                    row.RoomId = targetRoomId;
                    _prices.Update(row);
                }

            if (newRows.Count > 0)
                await _prices.AddRangeAsync(newRows, ct);
            await _prices.SaveChangesAsync(ct);

            if (datesChanged)
                await _events.PublishAsync(new ReservationChangedEvent(hotel.Id, reservation.Id, room.Id, ReservationEditRules.KindDates, oldIn, oldOut, newIn, newOut, requestId), ct);
        }

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, Warnings = warnings };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);   // cảnh báo gắn TRƯỚC khi lưu (A-146)
        return Done(result);
    }
}
