using App.Modules.PMS.Persistence.HotelScope;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Tạo đơn theo loại phòng — K01 <c>Create</c> (F-06-02, TX-01). Đặt cọc tuỳ chọn ghi CÙNG giao dịch qua Folio (<see cref="IFolioDepositPoster"/>, R-06-02-36…39 — dev chốt 2026-12-03; thay decisions #2).</summary>
public partial class ReservationService
{
    /// <summary>Một dòng loại phòng đã chuẩn hoá (ngày giờ nhận / trả, số người lớn) sau khi qua kiểm đầu vào.</summary>
    private sealed record Line(CreateReservationRoomLine Source, RoomType Type, DateTime CheckIn, DateTime CheckOut, int Adults);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá nhập tay cần quyền <c>SetManualPrice</c> (dev chốt 2026-12-04 — thiếu quyền ⇒ <c>MANUAL_PRICE_FORBIDDEN</c>, không ghi gì). Lỗi theo dòng mang trường <c>Lines[i].*</c>
    /// (Người, giá tay, loại phòng, thiếu giá ⇒ <c>Lines[i].Count</c>).
    /// [Rule] Thứ tự (R-06-02-15…18): hình dạng + tra <c>RequestId</c> → kiểm người đặt và đầu vào TRƯỚC khi lấy khoá → TX-01 { khoá chia sẻ <c>TimeSystem</c> (đọc ngày) → ngày nhận / trả → khoá ngoại cùng khách sạn → CF-10 → <c>OnlineCode</c>
    /// → Tồn THẬT (thiếu ở bất kỳ đêm ⇒ <c>HET_PHONG</c> theo dòng — ĐỔI 2026-12-04, decisions #95; CF-16 không còn nới) → giá (VW-08) hoặc giá nhập tay → cấp <c>BookingReference</c> → ghi đơn + phòng-đơn + dòng giá → [có cọc: Folio ghi giao dịch Deposit vào sổ quỹ chung trang 1 theo luật K15 — khoá CHIA SẺ ca là khoá CUỐI (A-146)]
    /// → nhật ký <c>Create</c> → EV-01 → <c>CommandRequest</c> OK }. Mọi từ chối trước lần ghi đầu trả về TRƯỚC khi ghi (giao dịch rỗng, không tiêu số); cọc bị Folio chặn SAU khi đã ghi đơn ⇒ ném <see cref="ReservationAbortException"/>
    /// ⇒ ROLLBACK cả đơn (một giao dịch — R-06-02-38), lỗi về đúng ô Số tiền cọc / Phương thức cọc / Mã tham chiếu.
    /// Chỉ <c>OK</c> được lưu theo <c>RequestId</c> (gửi lại ⇒ một đơn, một giao dịch cọc); thiếu giá / <c>ERR-LIMIT</c> / <c>HET_PHONG</c> / <c>ERR-BUSY</c> / lỗi cọc KHÔNG lưu. [Side-effect] INSERT <c>Reservation</c>, N <c>ReservationRoom</c>, <c>ReservationRoomPrice</c>, [<c>Transaction</c> cọc], <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationCommand model, bool canSetManualPrice, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCreateAsync(requestId, model, canSetManualPrice, timeout, ct), null, ct);

    /// <summary>
    /// Hàm làm gì: thân giao dịch của K01. Tham số: mã yêu cầu; lệnh; <paramref name="canSetManualPrice"/> = người gọi giữ quyền <c>Reservation/SetManualPrice</c> (controller đọc bằng
    /// PermissionFilter.Holds — dev chốt 2026-12-04, review Tạo đơn #1; đường theo phòng của Sơ đồ phòng truyền theo luật riêng của nó); thời hạn khoá; token huỷ.
    /// Trả về: kết quả ghi. Tác dụng phụ: như <see cref="CreateReservation"/>.
    /// </summary>
    private async Task<Attempt<ReservationSaveResultDTO>> RunCreateAsync(string requestId, CreateReservationCommand model, bool canSetManualPrice, TimeSpan timeout, CancellationToken ct, ChannelReservationOverride? channel = null)
    {
        // ── 0. Giá nhập tay (một giá hoặc lưới theo đêm) cần quyền RIÊNG — chặn TRƯỚC mọi kiểm / khoá / ghi (giao dịch rỗng, không tiêu số) ──
        if (!canSetManualPrice && (model.Lines ?? []).Any(x => x is { UseManualPrice: true }))
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeManualPriceForbidden, ReservationRules.MsgManualPriceForbidden);

        // ── 1. Kiểm đầu vào (không khoá) ──
        var input = ValidateCreate(model, (await BusinessClockAsync(ct)).Now, channel is null, out var failure);   // hạn tạm giữ so GIỜ NGHIỆP VỤ (#102 mục 5)
        if (failure is not null)
            return failure;
        var hotel = (await CurrentHotelAsync(ct))!;
        var standard = ReservationRules.StandardTimes(hotel.SettingCheckInTime, hotel.SettingCheckOutTime);   // giờ chuẩn CF-07 cho thuê ngày (decisions #98)
        if (input.Deposit is not null && _deposit is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.DepositServiceId), FolioRules.MsgNoPaymentService(1));   // điểm nối chưa đăng ký ⇒ coi như chưa cấu hình (R-06-02-37)

        // ── 2. Khoá chia sẻ TimeSystem trước tiên; đọc ngày hệ thống DƯỚI khoá ──
        var lockedDate = await _rowLock.LockSystemDateAsync(timeout, ct);
        if (lockedDate is not { } systemDate)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);

        // ── 2b. Khoá ĐỘC QUYỀN theo khách sạn TRƯỚC khi đọc Tồn, giữ tới commit: hai đơn đồng thời không cùng lấy phòng trống cuối (A-109, decisions #95) ──
        await _rowLock.LockAvailabilityAsync(timeout, ct);

        // ── 3. Khoá CHIA SẺ hàng danh mục được tham chiếu TRƯỚC khi kiểm (A-146: DDL không khoá ngoại — Xoá / Ngừng danh mục không xen vào giữa kiểm và ghi), rồi khoá ngoại cùng khách sạn (H1):
        //       khác khách sạn ⇒ HotelAccessDeniedException ⇒ RunWriteAsync trả HOTEL_MISMATCH (403); không còn ⇒ từ chối theo ô. Đối tác khoá trước để nhóm của nó không đổi khi đọc. ──
        await _rowLock.LockCatalogRowsAsync(model.PartnerId, null, null, null, null, timeout, ct);
        if (!await _partners.ExistsInSameHotelAsync(model.PartnerId!.Value, ct))
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerId), ReservationRules.MsgPartnerGone);
        var partner = (await _partners.FirstOrDefaultAsync(x => x.Id == model.PartnerId, cancellationToken: ct))!;
        if (!partner.Status)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerId), ReservationRules.MsgPartnerInactive);
        var groupId = model.PartnerGroupId ?? partner.PartnerGroupId;
        await _rowLock.LockCatalogRowsAsync(null, groupId, model.PaymentId, model.BookingStatusId, model.Lines!.Select(x => x.RoomTypeId).ToList(), timeout, ct);
        if (!await _partnerGroups.ExistsInSameHotelAsync(groupId, ct))
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerGroupId), ReservationRules.MsgPartnerGroupGone);
        var group = (await _partnerGroups.FirstOrDefaultAsync(x => x.Id == groupId, cancellationToken: ct))!;
        if (!group.Status)   // đơn MỚI = chọn mới ⇒ nhóm đã Ngừng bị chặn (A-146 mục 7)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PartnerGroupId), ReservationRules.MsgPartnerGroupInactive);
        if (groupId != partner.PartnerGroupId)   // nhóm chọn trước, đối tác phải THUỘC nhóm (dev chốt 2026-12-03, thay R-06-02-5); đổi nhóm về sau đi cùng ChangePartner
        {
            var mismatch = APIResponseWith<ReservationSaveResultDTO>.WithMessage(false, ReservationRules.MsgPartnerNotInGroup, nameof(model.PartnerId));
            mismatch.Data = new ReservationSaveResultDTO { ResultCode = ReservationRules.CodePartnerNotInGroup };
            return new Attempt<ReservationSaveResultDTO>(mismatch);
        }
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
        foreach (var (source, index) in model.Lines!.Select((x, i) => (x, i)))
        {
            if (!types.TryGetValue(source.RoomTypeId, out var type))   // ô của ĐÚNG dòng (review Tạo đơn #5)
                return StopAt<ReservationSaveResultDTO>(ReservationRules.LineField(index, nameof(CreateReservationRoomLine.RoomTypeId)), ReservationRules.MsgRoomTypeInvalid);
            // Thuê NGÀY: DÙNG giờ client gửi, thiếu giờ (00:00) mới lấy giờ CHUẨN CF-07 (ĐỔI 2026-12-04 theo dev, decisions #103 — thay #98); thuê giờ giữ nguyên.
            var checkIn = ReservationRules.StayStamp(input.Rental, source.CheckInTime ?? model.CheckInTime!.Value, standard.In);
            var checkOut = ReservationRules.StayStamp(input.Rental, source.CheckOutTime ?? model.CheckOutTime!.Value, standard.Out);
            if (checkIn.Date < systemDate.Date)
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckInTime), $"{ReservationRules.MsgCheckInPast} {ReservationRules.ShowDate(systemDate)}");
            if (ReservationRules.StayTooLong(checkIn, checkOut))
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckOutTime), ReservationRules.MsgStayTooLong);
            if (input.Rental == ERentalType.Day ? checkOut.Date <= checkIn.Date : checkOut <= checkIn)
                return StopAt<ReservationSaveResultDTO>(nameof(model.CheckOutTime), input.Rental == ERentalType.Day ? ReservationRules.MsgCheckOutDay : ReservationRules.MsgCheckOutHour);
            lines.Add(new Line(source, type, checkIn, checkOut, source.Adults ?? type.GuestNumber));
        }

        // ── 4. CF-10, OnlineCode, Tồn THẬT ──
        var total = lines.Sum(x => (long)x.Source.Count);
        if (total > hotel.MaxRoomsPerReservation)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeErrLimit,
                $"Vượt giới hạn: một đơn tối đa {hotel.MaxRoomsPerReservation} phòng. Giảm số lượng hoặc liên hệ quản lý để đổi giới hạn.");
        if (input.OnlineCode is { } code && await _reservations.FirstOrDefaultAsync(x => x.OnlineCode == code, cancellationToken: ct) is { } taken)
            return Stop<ReservationSaveResultDTO>("ONLINE_CODE_DUPLICATE", $"Mã đặt phòng trực tuyến {code} đã gắn với đơn {taken.BookingReference}. Nhập mã khác hoặc để trống.");

        var warnings = new List<string>(input.Warnings);
        // Tồn THẬT (ĐỔI 2026-12-04 theo dev — decisions #95): CỘNG DỒN theo (loại phòng, từng đêm) trên MỌI dòng của lệnh (A-109), đọc DƯỚI khoá tồn; thiếu ở BẤT KỲ đêm nào ⇒ HET_PHONG
        // theo dòng (ô Lines[i].Count + mọi loại thiếu trong StockShortages), KHÔNG ghi gì. CF-16 (Hotel.OverbookingLimit) không còn nới — thay cảnh báo «Vượt [N] phòng trống».
        var stockSettings = ReservationStockSettings.Of(hotel);   // Tồn theo khoảng thời gian (decisions #104): [giờ nhận, giờ trả + đệm CF-17), cộng dồn mọi dòng
        // «Áp dù hết phòng» (R-16-07-15): CHỈ cổng kênh truyền được — bỏ qua riêng bước kiểm số trống, khoá tồn và mọi kiểm khác giữ nguyên.
        var shortages = channel is { SkipStockCheck: true } ? new List<ReservationStockShortageDTO>() : await FindShortagesAsync(lines.Select((x, i) => new StockDemand(i, x.Type.Id, x.Type.Name, x.Source.Count, StockSpans(input.Rental, x.CheckIn, x.CheckOut, stockSettings), x.CheckIn, x.CheckOut,   // thuê giờ ⇒ không đêm ⇒ không kiểm (#95.1)
            $"{nameof(model.Lines)}[{i}].{nameof(CreateReservationRoomLine.Count)}")).ToList(), stockSettings, ct);
        if (shortages.Count > 0)
        {
            var noRooms = APIResponseWith<ReservationSaveResultDTO>.WithMessage(false, string.Join(Environment.NewLine, shortages.Select(x => x.Message)), shortages[0].Field);
            noRooms.Data = new ReservationSaveResultDTO { ResultCode = ReservationRules.CodeNoRooms, StockShortages = shortages };
            return new Attempt<ReservationSaveResultDTO>(noRooms);
        }

        foreach (var line in lines.Where(x => x.Adults > x.Type.GuestNumber))
            warnings.Add($"Số khách vượt sức chứa {line.Type.GuestNumber} của loại phòng ({line.Type.Name})");

        // ── 5. Giá từng đêm (VW-08) hoặc giá nhập tay ──
        var nightly = new Dictionary<Line, List<(DateTime Date, decimal Price, bool? IsNET)>>();
        var missing = new List<string>();
        int? missingLine = null;   // dòng ĐẦU thiếu giá ⇒ trường «Lines[i].Count» (review Tạo đơn #6 — lỗi về đúng dòng của bảng, không dải đầu hộp)
        var quotes = new Dictionary<(int, DateTime, DateTime), ReservationPriceQuoteDTO>();
        foreach (var (line, index) in lines.Select((x, i) => (x, i)))
        {
            if (input.Rental == ERentalType.Hour)
            {
                var key = (line.Type.Id, line.CheckIn, line.CheckOut);
                if (!quotes.TryGetValue(key, out var hourQuote))
                    quotes[key] = hourQuote = await QuoteAsync(hotel.Id, line.Type.Id, groupId, ERentalType.Hour, line.CheckIn, line.CheckOut, hotel.MinutesBlock, ct);
                if (hourQuote.MissingCode is not null)
                {
                    missing.Add($"Chưa có bảng giá giờ cho {line.Type.Name}, {group.Name}. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày.");
                    missingLine ??= index;
                }
                continue;
            }

            var rows = new List<(DateTime, decimal, bool?)>();
            var manual = ManualPricesOf(line);
            // VW-08 tra CẢ khi giá nhập tay (A-146, R-06-02-13/33, INV-21): giá bảng giá chỉ để GHI NHẬT KÝ «giá bảng giá → giá nhập»; đêm của dòng giá tay KHÔNG lấy giá bảng giá làm dự phòng (như cũ).
            var tableQuote = await QuoteOnceAsync(quotes, hotel, line, groupId, ct);
            var dayQuote = line.Source.UseManualPrice ? null : tableQuote;
            foreach (var night in Enumerable.Range(0, (line.CheckOut.Date - line.CheckIn.Date).Days).Select(i => line.CheckIn.Date.AddDays(i)))
            {
                if (manual is not null && manual.TryGetValue(night, out var manualPrice))
                    rows.Add((night, manualPrice, true));
                else if (dayQuote?.Nights.FirstOrDefault(x => x.Date == night) is { Price: { } price } found)
                    rows.Add((night, price, found.IsNET));
                else
                {
                    missing.Add($"Chưa có giá của loại phòng {line.Type.Name}, nhóm đối tác {group.Name}, đêm {ReservationRules.ShowDate(night)}. Cập nhật bảng giá hoặc nhập giá thủ công.");
                    missingLine ??= index;
                }
            }

            nightly[line] = rows;
        }

        if (missing.Count > 0)
        {
            var first = missing[0].StartsWith("Chưa có bảng giá giờ", StringComparison.Ordinal);
            var priceGap = APIResponseWith<ReservationSaveResultDTO>.WithMessage(false, string.Join(Environment.NewLine, missing.Take(ReservationRules.MaxMissingNights)),
                ReservationRules.LineField(missingLine!.Value, nameof(CreateReservationRoomLine.Count)));
            priceGap.Data = new ReservationSaveResultDTO { ResultCode = first ? ReservationRules.CodeMissingTier : ReservationRules.CodeMissingPrice };
            return new Attempt<ReservationSaveResultDTO>(priceGap);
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
        foreach (var (line, lineIndex) in lines.Select((x, i) => (x, i)))
            for (var i = 0; i < line.Source.Count; i++)
                created.Add((new ReservationRoom
                {
                    ReservationId = reservation.Id, RoomTypeId = line.Type.Id, RoomId = null, Status = EReservationRoomStatus.Booked, RentalType = input.Rental, CheckInTime = line.CheckIn, CheckOutTime = line.CheckOut,
                    Adults = line.Adults, Childrens = channel is not null && lineIndex < channel.LineGuests.Count ? channel.LineGuests[lineIndex].Children : 0,
                    Babies = channel is not null && lineIndex < channel.LineGuests.Count ? channel.LineGuests[lineIndex].Babies : 0, IsBreakfast = model.IsBreakfast, Note = null, IsDefaultPrice = !line.Source.UseManualPrice,
                    Price = line.Source.UseManualPrice && line.Source.ManualPrices is not { Count: > 0 } ? line.Source.ManualPrice ?? 0 : 0, StdCheckInTime = stdIn, StdCheckOutTime = stdOut,
                    CreatedDate = now, CreatedUser = _currentUser.UserId,
                }, line));
        await _reservationRooms.AddRangeAsync(created.Select(x => x.Room).ToList(), ct);
        await _reservationRooms.SaveChangesAsync(ct);

        var priceRows = created.SelectMany(x => nightly.GetValueOrDefault(x.Line, []).Select(n => new ReservationRoomPrice
        {
            ReservationRoomId = x.Room.Id, RoomId = null, Date = n.Date, Price = n.Price, IsEffective = true, IsNET = n.IsNET, Status = EReservationRoomStatus.Booked, CreatedDate = now, CreatedUser = _currentUser.UserId,
            IsManual = x.Line.Source.UseManualPrice,   // đêm giá tay (ĐỔI 2026-12-03 — R-06-04-16 / -18 / -20 bỏ qua đêm này)
        })).ToList();
        if (priceRows.Count > 0)
        {
            await _prices.AddRangeAsync(priceRows, ct);
            await _prices.SaveChangesAsync(ct);
        }

        // ── 6b. Đặt cọc (R-06-02-36…39): Folio ghi theo luật K15 TRONG giao dịch này — khoá chia sẻ ca (nếu cần) là khoá CUỐI, sau Reservation → ReservationRoom (A-146). Bị chặn ⇒ NÉM ⇒ hoàn cả đơn. ──
        int? depositId = null;
        if (input.Deposit is { } deposit)
            depositId = await PostDepositAsync(reservation.Id, deposit, systemDate, ct);

        // Nhật ký (A-67): MỘT dòng Create + MỘT dòng mỗi dòng loại phòng có giá nhập tay; KHÔNG giá trị cá nhân của người đặt (R-06-02-33). Có cọc ⇒ dòng Create nêu số tiền + giao dịch (Folio ghi dòng PostPayment riêng).
        var depositText = input.Deposit is { } paid ? $", đặt cọc {ReservationEditRules.Money(paid.Amount)} vào sổ quỹ chung trang 1 (giao dịch {depositId})" : string.Empty;   // «500.000» dạng vi (review #27)
        await LogAsync(reservation.Id, $"Create: tạo đơn {reservation.BookingReference} gồm {created.Count} phòng ({ChangeLogText.Quote(input.Rental.ToDisplayName())}), đối tác {ChangeLogText.Quote(partner.Name)}{depositText}");

        if (channel is { SkipStockCheck: true })
            await LogAsync(reservation.Id, $"Create: Áp dù hết phòng, lý do {ChangeLogText.Quote(channel.OverbookReason, ReservationEditRules.ReasonMaxLength)}");

        foreach (var line in lines.Where(x => x.Source.UseManualPrice))
            await LogAsync(reservation.Id, ManualPriceLogText(line, nightly.GetValueOrDefault(line, []), quotes.GetValueOrDefault((line.Type.Id, line.CheckIn.Date, line.CheckOut.Date))));

        await _events.PublishAsync(new ReservationCreatedEvent(hotel.Id, reservation.Id, reservation.BookingReference, lines.Min(x => x.CheckIn), lines.Max(x => x.CheckOut), partner.Id, reservation.IsHold), ct);

        var result = new ReservationSaveResultDTO
        {
            ReservationId = reservation.Id, BookingReference = reservation.BookingReference, ReservationRoomIds = created.Select(x => x.Room.Id).ToList(), ResultCode = CommandRequestGuard.CodeOk,
            DepositTransactionId = depositId,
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

    /// <summary>
    /// Hàm làm gì: dòng nhật ký giá nhập tay (A-146, R-06-02-13/33, INV-21) — «giá bảng giá {x | trống} → giá nhập {y}» theo từng khoảng đêm LIỀN NHAU có cùng cặp giá, kèm lý do.
    /// Tham số: <paramref name="line"/> dòng loại phòng; <paramref name="rows"/> giá đã ghi theo đêm; <paramref name="table"/> giá VW-08 tra cùng lượt (null / đêm thiếu ⇒ «trống»). Trả về: câu nhật ký. Tác dụng phụ: không.
    /// </summary>
    private static string ManualPriceLogText(Line line, IReadOnlyList<(DateTime Date, decimal Price, bool? IsNET)> rows, ReservationPriceQuoteDTO? table)
    {
        string Show(decimal? value) => value is { } money ? ReservationEditRules.Money(money) : "trống";
        var runs = new List<(DateTime From, DateTime To, decimal? Table, decimal Manual)>();
        foreach (var (date, price, _) in rows.OrderBy(x => x.Date))
        {
            var listed = table?.Nights.FirstOrDefault(x => x.Date.Date == date.Date)?.Price;
            if (runs.Count > 0 && runs[^1] is var last && last.To.AddDays(1) == date.Date && last.Table == listed && last.Manual == price)
                runs[^1] = last with { To = date.Date };
            else
                runs.Add((date.Date, date.Date, listed, price));
        }

        var parts = runs.Select(r => $"{(r.From == r.To ? ReservationRules.ShowDate(r.From) : $"{ReservationRules.ShowDate(r.From)}–{ReservationRules.ShowDate(r.To)}")} giá bảng giá {Show(r.Table)} → giá nhập {Show(r.Manual)}");
        return $"Giá nhập tay: loại phòng {ChangeLogText.Quote(line.Type.Name)}: {string.Join("; ", parts)}; lý do {ChangeLogText.Quote(line.Source.ManualPriceReason, 500)} (giá nhập đã gồm thuế phí)";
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

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Đầu vào đã chuẩn hoá của lệnh tạo đơn.</summary>
    private sealed record CreateInput(string Name, string? Phone, string? Email, string? OnlineCode, ERentalType Rental, List<string> Warnings, DepositInput? Deposit = null);

    /// <summary>Đặt cọc đã kiểm hình dạng (R-06-02-36): số tiền DƯƠNG nguyên đồng, dịch vụ đã chọn, mã tham chiếu đã cắt khoảng trắng.</summary>
    private sealed record DepositInput(decimal Amount, int ServiceId, string? PaymentRef);

    /// <summary>
    /// Hàm làm gì: nhờ Folio ghi giao dịch cọc cho đơn vừa tạo (CÙNG giao dịch) và đổi kết quả bị chặn sang ô của lệnh tạo đơn (R-06-02-38): <c>Amount</c> → <c>DepositAmount</c>; <c>PaymentRef</c> / trùng mã → <c>DepositPaymentRef</c>;
    /// thiếu cấu hình / sai loại / ca chưa mở / ca chờ duyệt → <c>DepositServiceId</c>. Tham số: Id đơn, cọc đã kiểm, ngày hệ thống đọc dưới khoá, token huỷ.
    /// Trả về: Id giao dịch cọc. Tác dụng phụ: INSERT <c>Transaction</c> + nhật ký của Folio; bị chặn ⇒ ném <see cref="ReservationAbortException"/> (ROLLBACK cả đơn).
    /// </summary>
    private async Task<int> PostDepositAsync(int reservationId, DepositInput deposit, DateTime systemDate, CancellationToken ct)
    {
        var outcome = await _deposit!.PostDepositInTransactionAsync(new FolioDepositRequest(reservationId, deposit.ServiceId, deposit.Amount, deposit.PaymentRef, systemDate), ct);
        if (outcome.IsPosted)
            return outcome.TransactionId!.Value;
        if (outcome.IsStateChange)
            throw new ReservationAbortException(ReservationRules.CodeErrState, outcome.Message ?? ReservationRules.MsgStateChanged);
        var field = outcome.Field switch
        {
            "Amount" => nameof(CreateReservationCommand.DepositAmount),
            "PaymentRef" => nameof(CreateReservationCommand.DepositPaymentRef),
            _ => outcome.Code switch
            {
                FolioRules.CodeDuplicateRef => nameof(CreateReservationCommand.DepositPaymentRef),
                FolioRules.CodeBindingMissing or FolioRules.CodeHotelMismatch or FolioRules.CodeNoOpenShift or FolioRules.CodeShiftPending => nameof(CreateReservationCommand.DepositServiceId),
                _ => null,
            },
        };
        throw new ReservationAbortException(outcome.Code ?? FolioRules.CodeErrInput, outcome.Message ?? ReservationRules.MsgStateChanged, field);
    }

    /// <summary>Kiểm đầu vào TRƯỚC khi lấy khoá (R-06-02-3, -12, -18, -19, -24, -26, -28); lỗi đầu tiên ⇒ <paramref name="failure"/>. <paramref name="businessNow"/> = giờ NGHIỆP VỤ (ngày hệ thống — #102 mục 5) để so hạn tạm giữ.</summary>
    private static CreateInput ValidateCreate(CreateReservationCommand model, DateTime businessNow, bool contactRequired, out Attempt<ReservationSaveResultDTO>? failure)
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
        if (contactRequired && phone is null && email is null) { failure = Stop<ReservationSaveResultDTO>("ORDERER_CONTACT_REQUIRED", ReservationRules.MsgOrdererContact); return none; }
        if (phone is not null && ReservationRules.NormalizedDigits(phone) is var digits && digits is < 9 or > 15)
            warnings.Add($"Số điện thoại có {digits} chữ số sau chuẩn hoá, ngoài khoảng 9 đến 15; SMS chỉ gửi được khi khách sạn bật SMS và số nằm trong khoảng này");
        var online = Trim(model.OnlineCode);
        if (online is { Length: > 100 }) { failure = Fail(nameof(model.OnlineCode), ReservationRules.MsgOnlineCodeTooLong); return none; }
        if (model.Lines is not { Count: > 0 } lines || lines.Sum(x => (long)Math.Max(x.Count, 0)) < 1 || lines.Any(x => x.Count < 1)) { failure = Fail(nameof(model.Lines), ReservationRules.MsgLinesRequired); return none; }
        if (model.CheckInTime is null && lines.Any(x => x.CheckInTime is null)) { failure = Fail(nameof(model.CheckInTime), ReservationRules.MsgCheckInPast); return none; }
        if (model.CheckOutTime is null && lines.Any(x => x.CheckOutTime is null)) { failure = Fail(nameof(model.CheckOutTime), ReservationRules.MsgCheckOutDay); return none; }
        if (model.IsHold && model.HoldUntil is { } until && until < businessNow) { failure = Fail(nameof(model.HoldUntil), ReservationRules.MsgHoldPast); return none; }
        // Đặt cọc (R-06-02-36): trống / 0 ⇒ không cọc (phương thức, mã tham chiếu bỏ qua); có ⇒ số dương nguyên đồng ≤ trần, bắt buộc phương thức; mã tham chiếu ≤ 50.
        DepositInput? deposit = null;
        if (model.DepositAmount is { } depositAmount && depositAmount != 0)
        {
            if (depositAmount < 0 || decimal.Truncate(depositAmount) != depositAmount || depositAmount > ReservationRules.MaxPrice) { failure = Fail(nameof(model.DepositAmount), ReservationRules.MsgDepositAmount); return none; }
            if (model.DepositServiceId is not > 0) { failure = Fail(nameof(model.DepositServiceId), ReservationRules.MsgDepositServiceRequired); return none; }
            var reference = Trim(model.DepositPaymentRef);
            if (reference is { Length: > FolioRules.PaymentRefMaxLength }) { failure = Fail(nameof(model.DepositPaymentRef), FolioRules.MsgPaymentRefTooLong); return none; }
            deposit = new DepositInput(depositAmount, model.DepositServiceId.Value, reference);
        }

        // Lỗi của MỘT dòng ⇒ trường «Lines[i].<Thuộc tính>» (review Tạo đơn #5: giao diện gắn vào đúng ô của dòng i — Người / giá tay; Sơ đồ phòng đổi lại tên phẳng — ToByRoomField).
        foreach (var (line, index) in lines.Select((x, i) => (x, i)))
        {
            string At(string property) => ReservationRules.LineField(index, property);
            if (line.Adults is < 0 or > 100) { failure = Fail(At(nameof(line.Adults)), ReservationRules.MsgAdults); return none; }
            if (!line.UseManualPrice)
                continue;
            if (rental == ERentalType.Hour) { failure = Fail(At(nameof(line.UseManualPrice)), ReservationRules.MsgManualNotForHour); return none; }
            var reason = Trim(line.ManualPriceReason);
            if (reason is null) { failure = Fail(At(nameof(line.ManualPriceReason)), ReservationRules.MsgManualReason); return none; }
            line.ManualPriceReason = reason;
            var prices = line.ManualPrices is { Count: > 0 } grid ? grid.Select(x => x.Price) : [line.ManualPrice];
            if (prices.Any(x => x is null or < 0 or > ReservationRules.MaxPrice || decimal.Truncate(x.Value) != x.Value)) { failure = Fail(At(nameof(line.ManualPrice)), ReservationRules.MsgManualPrice); return none; }
            // Lưới theo đêm có hai mục CÙNG một đêm ⇒ lỗi nghiệp vụ trên ô giá tay của dòng (decisions #106 mục 7 — trước: ToDictionary ở ManualPricesOf ném ⇒ «lỗi hệ thống» + log Error).
            if (line.ManualPrices is { Count: > 1 } nightly && nightly.GroupBy(x => x.Date.Date).FirstOrDefault(g => g.Count() > 1) is { } twice)
            {
                failure = StopAtCode<ReservationSaveResultDTO>(At(nameof(line.ManualPrice)), ReservationRules.CodeManualPriceDuplicateNight, ReservationRules.MsgManualPriceDuplicateNight(twice.Key));
                return none;
            }
        }

        return new CreateInput(name, phone, email, online, rental, warnings, deposit);
    }
}
