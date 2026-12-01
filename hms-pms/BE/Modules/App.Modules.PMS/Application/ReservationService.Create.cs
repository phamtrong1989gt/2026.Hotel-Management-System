using App.Modules.PMS.Persistence.HotelScope;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Tạo đơn theo loại phòng — K01 <c>Create</c> (F-06-02, TX-01). KHÔNG thanh toán / đặt cọc (A-104).</summary>
public partial class ReservationService
{
    /// <summary>Một dòng loại phòng đã chuẩn hoá (ngày giờ nhận / trả, số người lớn) sau khi qua kiểm đầu vào.</summary>
    private sealed record Line(CreateReservationRoomLine Source, RoomType Type, DateTime CheckIn, DateTime CheckOut, int Adults);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự (R-06-02-15…18): hình dạng + tra <c>RequestId</c> → kiểm người đặt và đầu vào TRƯỚC khi lấy khoá → TX-01 { khoá chia sẻ <c>TimeSystem</c> (đọc ngày) → ngày nhận / trả → khoá ngoại cùng khách sạn → CF-10 → <c>OnlineCode</c>
    /// → Tồn / CF-16 → giá (VW-08) hoặc giá nhập tay → cấp <c>BookingReference</c> → ghi đơn + phòng-đơn + dòng giá → nhật ký <c>Create</c> → EV-01 → <c>CommandRequest</c> OK }. Mọi từ chối trả về TRƯỚC khi ghi (giao dịch rỗng, không tiêu số).
    /// Chỉ <c>OK</c> được lưu theo <c>RequestId</c>; thiếu giá / <c>ERR-LIMIT</c> / <c>ERR-BUSY</c> KHÔNG lưu. [Side-effect] INSERT <c>Reservation</c>, N <c>ReservationRoom</c>, <c>ReservationRoomPrice</c>, <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCreateAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationSaveResultDTO>> RunCreateAsync(string requestId, CreateReservationCommand model, TimeSpan timeout, CancellationToken ct)
    {
        // ── 1. Kiểm đầu vào (không khoá) ──
        var input = ValidateCreate(model, out var failure);
        if (failure is not null)
            return failure;
        var hotel = (await CurrentHotelAsync(ct))!;

        // ── 2. Khoá chia sẻ TimeSystem trước tiên; đọc ngày hệ thống DƯỚI khoá ──
        var lockedDate = await _rowLock.LockSystemDateAsync(timeout, ct);
        if (lockedDate is not { } systemDate)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);

        // ── 2b. Khoá ĐỘC QUYỀN theo khách sạn TRƯỚC khi đọc Tồn, giữ tới commit: hai đơn đồng thời không cùng qua Tồn / CF-16 (A-109) ──
        await _rowLock.LockAvailabilityAsync(timeout, ct);

        // ── 3. Khoá ngoại cùng khách sạn (H1): khác khách sạn ⇒ 403 / «không thuộc khách sạn này» ──
        await _partners.RequireSameHotelAsync(model.PartnerId, ct);
        var partner = await _partners.FirstOrDefaultAsync(x => x.Id == model.PartnerId, cancellationToken: ct);
        if (partner is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerId), ReservationRules.MsgHotelMismatch);
        if (!partner.Status)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerId), "Đối tác đã ngừng sử dụng");
        var groupId = model.PartnerGroupId ?? partner.PartnerGroupId;
        await _partnerGroups.RequireSameHotelAsync(groupId, ct);
        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == groupId, cancellationToken: ct);
        if (group is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerGroupId), ReservationRules.MsgHotelMismatch);
        if (model.OrdererCustomerId is { } customerId)
        {
            var orderers = await LoadCustomersAsync(hotel.Id, [customerId], ct);
            if (!orderers.TryGetValue(customerId, out var orderer))
                return Stop<ReservationSaveResultDTO>("HOTEL_MISMATCH", ReservationRules.MsgHotelMismatch);
            if (Cell<bool>(orderer, "IsAnonymized") || Cell<int?>(orderer, "MergedIntoId") is not null)
                return Stop<ReservationSaveResultDTO>("CUSTOMER_ANONYMIZED", ReservationRules.MsgCustomerAnonymizedOrderer);
        }

        var payment = await _payments.FirstOrDefaultAsync(x => x.Id == model.PaymentId, cancellationToken: ct);
        if (payment is not { Status: true })
            return StopAt<ReservationSaveResultDTO>(nameof(model.PaymentId), ReservationRules.MsgPaymentInvalid);
        if (model.BookingStatusId is { } statusId && await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == statusId && x.Status, cancellationToken: ct) is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.BookingStatusId), ReservationRules.MsgBookingStatusInvalid);

        var typeIds = model.Lines!.Select(x => x.RoomTypeId).Distinct().ToList();
        var types = (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).Where(x => x.Status).ToDictionary(x => x.Id);
        var lines = new List<Line>();
        foreach (var source in model.Lines!)
        {
            if (!types.TryGetValue(source.RoomTypeId, out var type))
                return StopAt<ReservationSaveResultDTO>(nameof(model.Lines), ReservationRules.MsgRoomTypeInvalid);
            var checkIn = source.CheckInTime ?? model.CheckInTime!.Value;
            var checkOut = source.CheckOutTime ?? model.CheckOutTime!.Value;
            if (checkIn.Date < systemDate.Date)
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckInTime), $"{ReservationRules.MsgCheckInPast} {ReservationRules.ShowDate(systemDate)}");
            if (ReservationRules.StayTooLong(checkIn, checkOut))
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgStayTooLong);
            if (input.Rental == ERentalType.Day ? checkOut.Date <= checkIn.Date : checkOut <= checkIn)
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckOutTime), input.Rental == ERentalType.Day ? ReservationRules.MsgCheckOutDay : ReservationRules.MsgCheckOutHour);
            lines.Add(new Line(source, type, checkIn, checkOut, source.Adults ?? type.GuestNumber));
        }

        // ── 4. CF-10, OnlineCode, Tồn / CF-16 ──
        var total = lines.Sum(x => (long)x.Source.Count);
        if (total > hotel.MaxRoomsPerReservation)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrLimit,
                $"Vượt giới hạn: một đơn tối đa {hotel.MaxRoomsPerReservation} phòng-đơn. Giảm số lượng hoặc liên hệ quản lý để đổi giới hạn.");
        if (input.OnlineCode is { } code && await _reservations.FirstOrDefaultAsync(x => x.OnlineCode == code, cancellationToken: ct) is { } taken)
            return Stop<ReservationSaveResultDTO>("ONLINE_CODE_DUPLICATE", $"Mã đặt phòng trực tuyến {code} đã gắn với đơn {taken.BookingReference}. Nhập mã khác hoặc để trống.");

        var warnings = new List<string>(input.Warnings);
        // Tồn CỘNG DỒN theo (loại phòng, từng đêm) trên MỌI dòng của lệnh rồi so với CF-16 — hai dòng cùng loại không qua riêng lẻ (A-109).
        foreach (var group_ in lines.GroupBy(x => x.Type.Id))
        {
            var from = group_.Min(x => x.CheckIn);
            var to = group_.Max(x => x.CheckOut);
            var stockByNight = (await _availability.GetNightlyAsync(group_.Key, from, to, ct)).ToDictionary(x => x.Night);
            var worst = 0;
            foreach (var night in stockByNight.Keys.OrderBy(x => x))
            {
                var demand = group_.Where(x => CoversNight(x, night)).Sum(x => x.Source.Count);
                if (demand > 0)
                    worst = Math.Max(worst, demand - stockByNight[night].Available);
            }

            if (worst > 0 && hotel.OverbookingLimit is { } cap && worst > cap)
                return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrLimit, $"Vượt giới hạn đặt quá {cap} phòng. Giảm số phòng hoặc liên hệ quản lý.");
            if (worst > 0)
                warnings.Add($"Vượt {worst} phòng trống ({group_.First().Type.Name})");
            foreach (var line in group_.Where(x => x.Adults > x.Type.GuestNumber))
                warnings.Add($"Số khách vượt sức chứa {line.Type.GuestNumber} của loại phòng ({line.Type.Name})");
        }

        // ── 5. Giá từng đêm (VW-08) hoặc giá nhập tay ──
        var nightly = new Dictionary<Line, List<(DateTime Date, decimal Price, bool? IsNET)>>();
        var missing = new List<string>();
        var quotes = new Dictionary<(int, DateTime, DateTime), ReservationPriceQuoteDTO>();
        foreach (var line in lines)
        {
            if (input.Rental == ERentalType.Hour)
            {
                var key = (line.Type.Id, line.CheckIn, line.CheckOut);
                if (!quotes.TryGetValue(key, out var hourQuote))
                    quotes[key] = hourQuote = await QuoteAsync(hotel.Id, line.Type.Id, groupId, ERentalType.Hour, line.CheckIn, line.CheckOut, hotel.MinutesBlock, ct);
                if (hourQuote.MissingCode is not null)
                    missing.Add($"Chưa có bảng giá giờ cho {line.Type.Name}, {group.Name}. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày.");
                continue;
            }

            var rows = new List<(DateTime, decimal, bool?)>();
            var manual = ManualPricesOf(line);
            var dayQuote = line.Source.UseManualPrice ? null : await QuoteOnceAsync(quotes, hotel, line, groupId, ct);
            foreach (var night in Enumerable.Range(0, (line.CheckOut.Date - line.CheckIn.Date).Days).Select(i => line.CheckIn.Date.AddDays(i)))
            {
                if (manual is not null && manual.TryGetValue(night, out var manualPrice))
                    rows.Add((night, manualPrice, true));
                else if (dayQuote?.Nights.FirstOrDefault(x => x.Date == night) is { Price: { } price } found)
                    rows.Add((night, price, found.IsNET));
                else
                    missing.Add($"Chưa có giá của loại phòng {line.Type.Name}, nhóm nguồn khách {group.Name}, đêm {ReservationRules.ShowDate(night)}. Cập nhật bảng giá hoặc nhập giá thủ công.");
            }

            nightly[line] = rows;
        }

        if (missing.Count > 0)
        {
            var first = missing[0].StartsWith("Chưa có bảng giá giờ", StringComparison.Ordinal);
            return Stop<ReservationSaveResultDTO>(first ? ReservationRules.CodeMissingTier : ReservationRules.CodeMissingPrice,
                string.Join(Environment.NewLine, missing.Take(ReservationRules.MaxMissingNights)));
        }

        // ── 6. Ghi ──
        var sequence = await _sequence.NextAsync(systemDate.Year, timeout, ct);
        var now = AppClock.Now;
        var reservation = new Reservation
        {
            BookingReference = ReservationRules.FormatBookingReference(systemDate.Year, sequence), Status = EReservationRoomStatus.Booked, PartnerId = partner.Id, PartnerGroupId = groupId,
            PaymentId = payment.Id, BookingStatusId = model.BookingStatusId, OrdererCustomerId = model.OrdererCustomerId, OrdererFullName = input.Name, OrdererPhone = input.Phone, OrdererEmail = input.Email,
            IsVisitors = model.IsVisitors, BookingName = Trim(model.BookingName), ColorVisitors = Trim(model.ColorVisitors), OnlineCode = input.OnlineCode, RentalType = input.Rental,
            AutoMoveToMain = model.AutoMoveToMain, IsHold = model.IsHold, HoldUntil = model.IsHold ? model.HoldUntil : null, IsBreakfast = model.IsBreakfast, Note = Trim(model.Note),
            CreatedDate = now, CreatedUser = _currentUser.UserId,
        };
        await _reservations.AddAsync(reservation, ct);
        await _reservations.SaveChangesAsync(ct);   // Id chỉ có SAU lần lưu đầu; HotelId do repository có phạm vi đóng dấu (A-83)

        var stdIn = TimeOnly.TryParse(hotel.SettingCheckInTime, out var inTime) ? inTime : (TimeOnly?)null;
        var stdOut = TimeOnly.TryParse(hotel.SettingCheckOutTime, out var outTime) ? outTime : (TimeOnly?)null;
        var created = new List<(ReservationRoom Room, Line Line)>();
        foreach (var line in lines)
            for (var i = 0; i < line.Source.Count; i++)
                created.Add((new ReservationRoom
                {
                    ReservationId = reservation.Id, RoomTypeId = line.Type.Id, RoomId = null, Status = EReservationRoomStatus.Booked, RentalType = input.Rental, CheckInTime = line.CheckIn, CheckOutTime = line.CheckOut,
                    Adults = line.Adults, Childrens = 0, Babies = 0, IsBreakfast = model.IsBreakfast, Note = null, IsDefaultPrice = !line.Source.UseManualPrice,
                    Price = line.Source.UseManualPrice && line.Source.ManualPrices is not { Count: > 0 } ? line.Source.ManualPrice ?? 0 : 0, StdCheckInTime = stdIn, StdCheckOutTime = stdOut,
                    CreatedDate = now, CreatedUser = _currentUser.UserId,
                }, line));
        await _reservationRooms.AddRangeAsync(created.Select(x => x.Room).ToList(), ct);
        await _reservationRooms.SaveChangesAsync(ct);

        var priceRows = created.SelectMany(x => nightly.GetValueOrDefault(x.Line, []).Select(n => new ReservationRoomPrice
        {
            ReservationRoomId = x.Room.Id, RoomId = null, Date = n.Date, Price = n.Price, IsEffective = true, IsNET = n.IsNET, Status = EReservationRoomStatus.Booked, CreatedDate = now, CreatedUser = _currentUser.UserId,
        })).ToList();
        if (priceRows.Count > 0)
        {
            await _prices.AddRangeAsync(priceRows, ct);
            await _prices.SaveChangesAsync(ct);
        }

        // Nhật ký (A-67): MỘT dòng Create + MỘT dòng mỗi dòng loại phòng có giá nhập tay; KHÔNG giá trị cá nhân của người đặt (R-06-02-33).
        await LogAsync(reservation.Id, $"Create: tạo đơn {reservation.BookingReference} gồm {created.Count} phòng-đơn ({ChangeLogText.Quote(input.Rental.ToString())}), đối tác {ChangeLogText.Quote(partner.Name)}");
        if (groupId != partner.PartnerGroupId)
        {
            var own = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == partner.PartnerGroupId, cancellationToken: ct);
            await LogAsync(reservation.Id, $"Create: nhóm nguồn khách áp giá khác nhóm của đối tác {ChangeLogText.Quote(partner.Name)}: {ChangeLogText.Quote(own?.Name)} → {ChangeLogText.Quote(group.Name)}");
        }

        foreach (var line in lines.Where(x => x.Source.UseManualPrice))
            await LogAsync(reservation.Id, $"Giá nhập tay: loại phòng {ChangeLogText.Quote(line.Type.Name)}, lý do {ChangeLogText.Quote(line.Source.ManualPriceReason, 500)} (giá đã gồm thuế phí)");

        await _events.PublishAsync(new ReservationCreatedEvent(hotel.Id, reservation.Id, reservation.BookingReference, lines.Min(x => x.CheckIn), lines.Max(x => x.CheckOut), partner.Id, reservation.IsHold), ct);

        var result = new ReservationSaveResultDTO
        {
            ReservationId = reservation.Id, BookingReference = reservation.BookingReference, ReservationRoomIds = created.Select(x => x.Room.Id).ToList(), ResultCode = CommandRequestGuard.CodeOk,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        result.Warnings = warnings;
        return Done(result);
    }

    private async Task<ReservationPriceQuoteDTO> QuoteOnceAsync(Dictionary<(int, DateTime, DateTime), ReservationPriceQuoteDTO> cache, Hotel hotel, Line line, int groupId, CancellationToken ct)
    {
        var key = (line.Type.Id, line.CheckIn.Date, line.CheckOut.Date);
        if (!cache.TryGetValue(key, out var quote))
            cache[key] = quote = await QuoteAsync(hotel.Id, line.Type.Id, groupId, ERentalType.Day, line.CheckIn, line.CheckOut, hotel.MinutesBlock, ct);
        return quote;
    }

    /// <summary>Giá nhập tay theo đêm: lưới ngày + giá, hoặc MỘT giá cho mọi đêm; null khi không dùng giá nhập tay.</summary>
    private static Dictionary<DateTime, decimal>? ManualPricesOf(Line line)
    {
        if (!line.Source.UseManualPrice)
            return null;
        if (line.Source.ManualPrices is { Count: > 0 } grid)
            return grid.Where(x => x.Price is not null).ToDictionary(x => x.Date.Date, x => x.Price!.Value);
        var nights = Enumerable.Range(0, (line.CheckOut.Date - line.CheckIn.Date).Days).Select(i => line.CheckIn.Date.AddDays(i));
        return nights.ToDictionary(x => x, _ => line.Source.ManualPrice ?? 0);
    }

    /// <summary>Dòng có giữ phòng đêm <paramref name="night"/> không (thuê giờ cùng ngày giữ đúng ngày nhận).</summary>
    private static bool CoversNight(Line line, DateTime night)
        => line.CheckIn.Date == line.CheckOut.Date ? line.CheckIn.Date == night : line.CheckIn.Date <= night && night < line.CheckOut.Date;

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Đầu vào đã chuẩn hoá của lệnh tạo đơn.</summary>
    private sealed record CreateInput(string Name, string? Phone, string? Email, string? OnlineCode, ERentalType Rental, List<string> Warnings);

    /// <summary>Kiểm đầu vào TRƯỚC khi lấy khoá (R-06-02-3, -12, -18, -19, -24, -26, -28); lỗi đầu tiên ⇒ <paramref name="failure"/>.</summary>
    private static CreateInput ValidateCreate(CreateReservationCommand model, out Attempt<ReservationSaveResultDTO>? failure)
    {
        failure = null;
        var warnings = new List<string>();
        var none = new CreateInput(string.Empty, null, null, null, ERentalType.Day, warnings);
        Attempt<ReservationSaveResultDTO>? Fail(string field, string message) => StopAt<ReservationSaveResultDTO>(field, message);

        if (model.PartnerId is not > 0) { failure = Fail(nameof(model.PartnerId), ReservationRules.MsgPartnerRequired); return none; }
        if (model.PaymentId is not > 0) { failure = Fail(nameof(model.PaymentId), ReservationRules.MsgPaymentRequired); return none; }
        if (model.RentalType is not { } rental) { failure = Fail(nameof(model.RentalType), ReservationRules.MsgRentalRequired); return none; }
        if (ReservationRules.CheckOrdererName(model.OrdererFullName, out var name) is { } nameError) { failure = Fail(nameof(model.OrdererFullName), nameError); return none; }
        if (ReservationRules.CheckPhone(model.OrdererPhone, out var phone) is { } phoneError) { failure = Fail(nameof(model.OrdererPhone), phoneError); return none; }
        if (ReservationRules.CheckEmail(model.OrdererEmail, out var email) is { } emailError) { failure = Fail(nameof(model.OrdererEmail), emailError); return none; }
        if (phone is null && email is null) { failure = Stop<ReservationSaveResultDTO>("ORDERER_CONTACT_REQUIRED", ReservationRules.MsgOrdererContact); return none; }
        if (phone is not null && ReservationRules.NormalizedDigits(phone) is var digits && digits is < 9 or > 15)
            warnings.Add($"Số điện thoại có {digits} chữ số sau chuẩn hoá, ngoài khoảng 9 đến 15; SMS chỉ gửi được khi khách sạn bật SMS và số nằm trong khoảng này");
        var online = Trim(model.OnlineCode);
        if (online is { Length: > 100 }) { failure = Fail(nameof(model.OnlineCode), ReservationRules.MsgOnlineCodeTooLong); return none; }
        if (model.Lines is not { Count: > 0 } lines || lines.Sum(x => (long)Math.Max(x.Count, 0)) < 1 || lines.Any(x => x.Count < 1)) { failure = Fail(nameof(model.Lines), ReservationRules.MsgLinesRequired); return none; }
        if (model.CheckInTime is null && lines.Any(x => x.CheckInTime is null)) { failure = Fail(nameof(model.CheckInTime), ReservationRules.MsgCheckInPast); return none; }
        if (model.CheckOutTime is null && lines.Any(x => x.CheckOutTime is null)) { failure = Fail(nameof(model.CheckOutTime), ReservationRules.MsgCheckOutDay); return none; }
        if (model.IsHold && model.HoldUntil is { } until && until < AppClock.Now) { failure = Fail(nameof(model.HoldUntil), ReservationRules.MsgHoldPast); return none; }

        foreach (var line in lines)
        {
            if (line.Adults is < 0 or > 100) { failure = Fail(nameof(model.Lines), ReservationRules.MsgAdults); return none; }
            if (!line.UseManualPrice)
                continue;
            if (rental == ERentalType.Hour) { failure = Fail(nameof(model.Lines), ReservationRules.MsgManualNotForHour); return none; }
            var reason = Trim(line.ManualPriceReason);
            if (reason is null) { failure = Fail(nameof(line.ManualPriceReason), ReservationRules.MsgManualReason); return none; }
            line.ManualPriceReason = reason;
            var prices = line.ManualPrices is { Count: > 0 } grid ? grid.Select(x => x.Price) : [line.ManualPrice];
            if (prices.Any(x => x is null or < 0 or > ReservationRules.MaxPrice || decimal.Truncate(x.Value) != x.Value)) { failure = Fail(nameof(line.ManualPrice), ReservationRules.MsgManualPrice); return none; }
        }

        return new CreateInput(name, phone, email, online, rental, warnings);
    }
}
