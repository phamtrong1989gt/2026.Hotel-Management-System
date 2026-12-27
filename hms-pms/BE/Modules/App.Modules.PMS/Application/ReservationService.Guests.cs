using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Khách trong phòng — F-06-09 (TX-10: khoá độc quyền <c>ReservationRoom</c> rồi khoá chia sẻ <c>Customer</c>; KHÔNG khoá <c>TimeSystem</c>). Không xoá dòng, không ghi <c>Customer</c>, không lưu số giấy tờ / họ tên (chỉ mã khách).</summary>
public partial class ReservationService
{
    private static bool Writable(EReservationRoomStatus status) => status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin;

    /// <summary>Khoá TX-10 và đọc lại phòng-đơn: không còn ⇒ <c>NOT_FOUND</c>; đã sang nhóm Cuối hoặc lệch <c>ExpectedStatus</c> ⇒ <c>ERR-STATE</c> (R-06-09-4, -6).</summary>
    private async Task<(ReservationRoom? Room, Attempt<TResult>? Stop)> LockGuestRoomAsync<TResult>(int reservationRoomId, EReservationRoomStatus? expected, int? customerId, TimeSpan timeout, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        if (expected is null)
            return (null, StopAt<TResult>("ExpectedStatus", ReservationRules.MsgStateChanged));
        if (await FindRoomAsync(reservationRoomId, true, ct) is null || !await _rowLock.LockReservationRoomAsync(reservationRoomId, timeout, ct))
            return (null, Stop<TResult>("NOT_FOUND", ReservationRules.MsgNotFound));
        if (customerId is { } id)
            await _rowLock.LockCustomerAsync(id, timeout, ct);
        var room = (await FindRoomAsync(reservationRoomId, false, ct))!;   // đọc lại DƯỚI khoá
        return !Writable(room.Status) || room.Status != expected ? (null, State<TResult>()) : (room, null);
    }

    /// <summary>
    /// Mốc mặc định không sớm hơn <paramref name="floor"/> ([AI-PROPOSED] #102 mục 5): ngày hệ thống trễ ngày đồng hồ nhiều ngày thì «ngày hệ thống + giờ hiện tại» có thể rơi TRƯỚC giờ vào / giờ nhận
    /// đã ghi trong cùng ngày hệ thống ⇒ lấy chính giờ đó (không ghi giờ rời trước giờ vào).
    /// </summary>
    private static DateTime NotBefore(DateTime stamp, DateTime? floor) => floor is { } f && stamp < f ? f : stamp;

    /// <summary>Cận giờ vào / rời của khách (R-06-09-17); trả đúng MỘT câu hoặc null. <paramref name="businessNow"/> = giờ NGHIỆP VỤ (<see cref="ReservationActualTimeRules.BusinessNow"/> — #102), không phải giờ đồng hồ.</summary>
    private static string? CheckGuestTimes(ReservationRoom room, DateTime checkIn, DateTime? checkOut, DateTime businessNow)
    {
        var inRoom = room.Status == EReservationRoomStatus.Checkin;
        if (inRoom ? checkIn > businessNow : checkIn > room.CheckOutTime)
            return inRoom ? ReservationRules.MsgTimeInAfterNow : ReservationRules.MsgTimeInAfterPlanned;
        if (checkIn < (inRoom ? (room.ActualCheckInTime ?? room.CheckInTime).Date : room.CheckInTime.Date))
            return ReservationRules.MsgTimeInBeforeArrival;
        if (checkOut is not { } leave)
            return null;
        if (inRoom ? leave > businessNow : leave > room.CheckOutTime)
            return inRoom ? ReservationRules.MsgTimeOutAfterNow : ReservationRules.MsgTimeOutAfterPlanned;
        return leave < checkIn ? ReservationRules.MsgTimeOutBeforeIn : null;
    }

    /// <summary>Phòng-đơn Checkin luôn còn ít nhất một khách chưa rời (R-06-09-19): đặt giờ rời cho khách cuối ⇒ chặn, đếm DƯỚI khoá. Trừ loại phòng «Không lưu trú».</summary>
    private async Task<string?> LastGuestMessageAsync(ReservationRoom room, ReservationRoomCustomer line, CancellationToken ct)
    {
        if (room.Status != EReservationRoomStatus.Checkin || line.CheckOutTime is not null)
            return null;
        var others = await _guests.CountAsync(x => x.ReservationRoomId == room.Id && x.CheckOutTime == null && x.Id != line.Id, ct);
        if (others > 0)
            return null;
        // Loại phòng «Không lưu trú» không bắt có khách (R-06-05-32) ⇒ gỡ hết được (ngoại lệ của R-06-09-19).
        if (await _roomTypes.AnyAsync(x => x.Id == room.RoomTypeId && x.IsNonLodging, ct))
            return null;
        var code = room.RoomId is { } roomId ? (await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct))?.Code : null;
        return $"Đây là khách cuối cùng trong phòng {code}. Hãy thêm khách khác trước khi gỡ, hoặc Check-out phòng.";
    }

    private static ReservationGuestSaveResultDTO Saved(ReservationRoom room, ReservationRoomCustomer? line = null) => new()
    {
        ReservationRoomId = room.Id, ReservationRoomCustomerId = line?.Id, CustomerId = line?.CustomerId,
    };

    /// <inheritdoc />
    public Task<APIResponse<ReservationGuestSaveResultDTO>> AddGuest(AddGuestCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationGuestSaveResultDTO>(model.RequestId, (requestId, timeout) => AddGuestBodyAsync(requestId, model.ReservationRoomId, model.CustomerId, model.CheckInTime, model.ExpectedStatus, timeout, ct), null, ct);

    /// <summary>Thân TX-10 gán khách (dùng chung cho gán có sẵn và thêm mới): khách cùng khách sạn (VW-09, dưới khoá chia sẻ <c>Customer</c>), chưa ẩn danh hoá / gộp, chưa ở phòng-đơn này; INSERT một dòng, EV-19 loại vào.</summary>
    private async Task<Attempt<ReservationGuestSaveResultDTO>> AddGuestBodyAsync(
        string requestId, int reservationRoomId, int customerId, DateTime? checkInTime, EReservationRoomStatus? expected, TimeSpan timeout, CancellationToken ct)
    {
        var (found, stop) = await LockGuestRoomAsync<ReservationGuestSaveResultDTO>(reservationRoomId, expected, customerId, timeout, ct);
        if (stop is not null)
            return stop;
        var room = found!;

        var customers = await LoadCustomersAsync(room.HotelId, [customerId], ct);
        if (!customers.TryGetValue(customerId, out var customer))
            return Stop<ReservationGuestSaveResultDTO>("HOTEL_MISMATCH", ReservationRules.MsgCustomerOtherHotel);
        if (Cell<bool>(customer, "IsAnonymized") || Cell<int?>(customer, "MergedIntoId") is not null)
            return Stop<ReservationGuestSaveResultDTO>("CUSTOMER_ANONYMIZED", ReservationRules.MsgCustomerAnonymized);
        if (await _guests.AnyAsync(x => x.ReservationRoomId == room.Id && x.CustomerId == customerId && x.CheckOutTime == null, ct))
            return Stop<ReservationGuestSaveResultDTO>("ALREADY_IN_ROOM", ReservationRules.MsgAlreadyInRoom);

        var now = AppClock.Now;   // giờ THẬT — chỉ CreatedDate (lessons #34)
        // ĐỔI 2026-12-04 theo dev (#102 mục 5): giờ vào mặc định của khách gán vào phòng-đơn ĐANG Ở = NGÀY HỆ THỐNG + giờ hiện tại; cận trên so theo giờ nghiệp vụ.
        var (stamp, businessNow) = await ActualClockAsync(ct);
        var checkIn = checkInTime ?? (room.Status == EReservationRoomStatus.Checkin ? stamp : room.CheckInTime);
        if (CheckGuestTimes(room, checkIn, null, businessNow) is { } timeError)
            return StopAt<ReservationGuestSaveResultDTO>(nameof(AddGuestCommand.CheckInTime), timeError);

        var line = new ReservationRoomCustomer { ReservationRoomId = room.Id, CustomerId = customerId, CheckInTime = checkIn, CheckOutTime = null, NoIdDocument = false, CreatedDate = now, CreatedUser = _currentUser.UserId };
        await _guests.AddAsync(line, ct);
        await _guests.SaveChangesAsync(ct);

        await LogAsync(room.ReservationId, $"AddGuest: gán khách mã {customerId} vào {await RoomNameAsync(room, ct)}: Giờ nhận: {ChangeLogText.Empty} → {ReservationRules.ShowDate(checkIn)} {checkIn:HH:mm}");
        await _events.PublishAsync(new ReservationGuestChangedEvent(room.HotelId, room.Id, customerId, ReservationRules.KindIn, checkIn, null), ct);

        var result = Saved(room, line);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] CMD-04 (<c>ICustomerCommands.FindOrCreateAsync</c>) chạy NGOÀI giao dịch của module; <c>Created</c> ⇒ gán theo TX-10; <c>Existing</c> / <c>Duplicate</c> ⇒ chỉ trả ứng viên, KHÔNG gán và KHÔNG gửi <c>ForceCreate</c> thay người dùng (R-06-09-10/11).
    /// Tick đồng ý: CMD-09 Email rồi SMS SAU khi gán; kênh thiếu liên hệ không gọi; lỗi KHÔNG hoàn tác (R-06-09-15/16).
    /// </remarks>
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> AddNewGuest(AddNewGuestCommand model, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(model.RequestId);
            if (CommandRequestGuard.ValidateRequestId<ReservationGuestSaveResultDTO>(requestId) is { } shape)
                return shape;
            if (model.ExpectedStatus is null)
                return APIResponseWith<ReservationGuestSaveResultDTO>.WithMessage(false, ReservationRules.MsgStateChanged, nameof(model.ExpectedStatus));
            var room = await FindRoomAsync(model.ReservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationGuestSaveResultDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (!Writable(room.Status) || room.Status != model.ExpectedStatus)
                return CommandRequestGuard.ErrState<ReservationGuestSaveResultDTO>(ReservationRules.MsgStateChanged);

            // #112 (2026-12-05): Mode = Apply BẮT BUỘC — CMD-04 để trống Mode chạy chế độ Check (chỉ dự kiến, KHÔNG ghi) ⇒ trước đây trả Created mà CustomerId trống,
            // hộp «Khách mới» báo xong nhưng không có hồ sơ / không gán (lỗi dev báo «Khách mới không lưu»).
            var created = await _customerCommands.FindOrCreateAsync(new FindOrCreateCustomerCommand
            {
                Mode = ECustomerCommandMode.Apply,
                HotelId = room.HotelId, RequestId = $"{requestId[..Math.Min(requestId.Length, 60)]}|c", ForceCreate = model.ForceCreate,
                FullName = model.FullName, Sex = model.Sex, NationalityId = model.NationalityId, IdentificationCard = model.IdentificationCard, IdentificationType = model.IdentificationType,
                Phone = model.Phone, Email = model.Email, Address = model.Address, Birthday = model.Birthday, GuestClassId = model.GuestClassId, Note = model.Note,
            }, ct);
            if (!created.Status || created.Data is null)
                return APIResponseWith<ReservationGuestSaveResultDTO>.WithMessage(false, created.Message, created.Field);   // lỗi của CMD-04: hiện nguyên văn, không gán

            var outcome = created.Data;
            // #112: «Created» mà không có mã hồ sơ ⇒ KHÔNG coi là xong (trước đây trả StatusOk ⇒ giao diện đóng hộp, không gán gì) — báo lỗi, không ghi
            // #116 N1 (review lần 6): mọi kết quả NGOÀI Created / Existing / Duplicate (gồm None — chế độ Check / giá trị lạ) ⇒ cùng lỗi «chưa tạo được», không gán, không trả «xong» rỗng
            if (outcome.Outcome is not (ECustomerCommandOutcome.Created or ECustomerCommandOutcome.Existing or ECustomerCommandOutcome.Duplicate)
                || (outcome.Outcome == ECustomerCommandOutcome.Created && outcome.CustomerId is null))
                return APIResponseWith<ReservationGuestSaveResultDTO>.WithMessage(false, ReservationRules.MsgGuestNotCreated);
            if (outcome.Outcome != ECustomerCommandOutcome.Created || outcome.CustomerId is not { } customerId)
                return APIResponseWith<ReservationGuestSaveResultDTO>.StatusOk(new ReservationGuestSaveResultDTO
                {
                    ReservationRoomId = room.Id, CustomerId = outcome.CustomerId, Outcome = outcome.Outcome.ToString(), NameMismatch = outcome.NameMismatch, CandidateIds = outcome.CandidateIds,
                    Candidates = await CandidateSummariesAsync(room.HotelId, outcome.Outcome == ECustomerCommandOutcome.Existing && outcome.CustomerId is { } existing ? [existing] : outcome.CandidateIds, ct),
                });

            var response = await RunWriteAsync<ReservationGuestSaveResultDTO>(requestId,
                (id, timeout) => AddGuestBodyAsync(id, room.Id, customerId, model.CheckInTime, model.ExpectedStatus, timeout, ct), null, ct);
            if (response is { Status: true, Data: { } data })
            {
                data.Outcome = ECustomerCommandOutcome.Created.ToString();
                if (!data.IsDuplicate)
                    await GrantGuestConsentsAsync(data, room.HotelId, customerId, model, requestId, ct);
            }

            return response;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationGuestSaveResultDTO>(ex); }
    }

    /// <summary>CMD-09 sau khi gán khách mới (R-06-09-15/16): Email rồi SMS; kênh chưa có liên hệ không gọi; lỗi Email thì không gọi SMS.</summary>
    private async Task GrantGuestConsentsAsync(ReservationGuestSaveResultDTO result, int hotelId, int customerId, AddNewGuestCommand model, string requestId, CancellationToken ct)
    {
        var channels = new List<(ENotificationChannel Channel, bool Wanted, string? Contact, string Missing)>
        {
            (ENotificationChannel.Email, model.GrantEmailConsent, model.Email, "Khách chưa có email nên chưa ghi đồng ý qua Email"),
            (ENotificationChannel.Sms, model.GrantSmsConsent, model.Phone, "Khách chưa có điện thoại nên chưa ghi đồng ý qua SMS"),
        };
        foreach (var (channel, wanted, contact, missing) in channels)
        {
            if (!wanted)
                continue;
            if (string.IsNullOrWhiteSpace(contact))
            {
                result.Messages.Add(missing);
                continue;
            }

            var grant = await _customerCommands.GrantConsentAsync(new GrantCustomerConsentCommand
            {
                HotelId = hotelId, CustomerId = customerId, Channel = channel, IsAllowed = true, ConsentSource = EConsentSource.GuestForm,
                RequestId = $"{requestId[..Math.Min(requestId.Length, 50)]}|{(int)channel}",
            }, ct);
            if (!grant.Status)
            {
                result.Messages.Add("Đã thêm khách; chưa ghi được đồng ý nhận thông báo, hãy bật lại ở màn khách");
                if (channel == ENotificationChannel.Email)
                    break;   // lệnh Email lỗi thì không gọi lệnh SMS
            }
        }
    }

    /// <inheritdoc />
    public Task<APIResponse<ReservationGuestSaveResultDTO>> UpdateGuestTime(UpdateGuestTimeCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationGuestSaveResultDTO>(model.RequestId, (requestId, timeout) => EditGuestAsync(requestId, model.ReservationRoomCustomerId, model.ExpectedStatus, timeout, ct,
            (line, _, _) => (model.CheckInTime ?? line.CheckInTime, model.CheckOutTime), nameof(UpdateGuestTime)), null, ct);

    /// <inheritdoc />
    public Task<APIResponse<ReservationGuestSaveResultDTO>> RemoveGuest(RemoveGuestCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationGuestSaveResultDTO>(model.RequestId, (requestId, timeout) => EditGuestAsync(requestId, model.ReservationRoomCustomerId, model.ExpectedStatus, timeout, ct,
            (line, room, stamp) => (line.CheckInTime, model.CheckOutTime ?? (room.Status == EReservationRoomStatus.Booked && stamp < room.CheckInTime.Date ? line.CheckInTime : NotBefore(stamp, line.CheckInTime))), nameof(RemoveGuest)), null, ct);   // giờ rời mặc định = ngày hệ thống + giờ hiện tại (#102), không trước giờ vào

    /// <summary>Thân TX-10 chung của sửa giờ và gỡ khách: dòng đã có giờ rời không gỡ lần hai; cận giờ; khách cuối của phòng-đơn Checkin; ghi nhật ký «cũ → mới» (cột không phải dữ liệu cá nhân) và EV-19 loại vào / rời.</summary>
    private async Task<Attempt<ReservationGuestSaveResultDTO>> EditGuestAsync(
        string requestId, int lineId, EReservationRoomStatus? expected, TimeSpan timeout, CancellationToken ct,
        Func<ReservationRoomCustomer, ReservationRoom, DateTime, (DateTime In, DateTime? Out)> times, string action)
    {
        var existing = await _guests.FirstOrDefaultAsync(x => x.Id == lineId, cancellationToken: ct);
        if (existing is null)
            return Stop<ReservationGuestSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        var (found, stop) = await LockGuestRoomAsync<ReservationGuestSaveResultDTO>(existing.ReservationRoomId, expected, existing.CustomerId, timeout, ct);
        if (stop is not null)
            return stop;
        var room = found!;
        var line = (await _guests.FirstOrDefaultAsync(x => x.Id == lineId, false, ct))!;
        var (stamp, businessNow) = await ActualClockAsync(ct);   // ĐỔI 2026-12-04 theo dev (#102 mục 5): mặc định + cận trên theo NGÀY HỆ THỐNG
        var (newIn, newOut) = times(line, room, stamp);
        if (line.CheckOutTime is not null)
            return Stop<ReservationGuestSaveResultDTO>("ALREADY_REMOVED", ReservationRules.MsgAlreadyRemoved);
        if (CheckGuestTimes(room, newIn, newOut, businessNow) is { } timeError)
            return Stop<ReservationGuestSaveResultDTO>("TIME_OUT_OF_RANGE", timeError);
        if (newOut is not null && await LastGuestMessageAsync(room, line, ct) is { } last)
            return Stop<ReservationGuestSaveResultDTO>(ReservationRules.CodeLastGuest, last);

        var oldIn = line.CheckInTime;
        var oldOut = line.CheckOutTime;
        line.CheckInTime = newIn;
        line.CheckOutTime = newOut;
        _guests.Update(line);
        await _guests.SaveChangesAsync(ct);

        static string Show(DateTime? value) => value is { } v ? $"{ReservationRules.ShowDate(v)} {v:HH:mm}" : ChangeLogText.Empty;
        var roomName = oldIn != newIn || oldOut != newOut ? await RoomNameAsync(room, ct) : string.Empty;
        if (oldIn != newIn)
        {
            await LogAsync(room.ReservationId, $"{action}: khách mã {line.CustomerId}, {roomName}: Giờ nhận: {Show(oldIn)} → {Show(newIn)}");
            await _events.PublishAsync(new ReservationGuestChangedEvent(room.HotelId, room.Id, line.CustomerId, ReservationRules.KindIn, newIn, null), ct);
        }

        if (oldOut != newOut)
        {
            await LogAsync(room.ReservationId, $"{action}: khách mã {line.CustomerId}, {roomName}: Giờ trả: {Show(oldOut)} → {Show(newOut)}");
            await _events.PublishAsync(new ReservationGuestChangedEvent(room.HotelId, room.Id, line.CustomerId, ReservationRules.KindOut, newOut ?? newIn, null), ct);
        }

        var result = Saved(room, line);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Bật cho khách ĐÃ Đủ giấy tờ ⇒ <c>NO_ID_NOT_ALLOWED</c> (R-06-09-23); tắt được bất kỳ lúc nào ở phòng-đơn Booked / Checkin. Phòng-đơn Checkin ⇒ EV-19 <c>DOI_NO_ID_DOCUMENT</c>; Booked không phát. Nhật ký ghi lý do, KHÔNG ghi giá trị cá nhân.</remarks>
    public Task<APIResponse<ReservationGuestSaveResultDTO>> ToggleNoIdDocument(ToggleNoIdDocumentCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationGuestSaveResultDTO>(model.RequestId, (requestId, timeout) => ToggleAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationGuestSaveResultDTO>> ToggleAsync(string requestId, ToggleNoIdDocumentCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.NoIdDocument is not { } wanted)
            return StopAt<ReservationGuestSaveResultDTO>(nameof(model.NoIdDocument), "Chưa nêu giá trị Không có giấy tờ");
        var existing = await _guests.FirstOrDefaultAsync(x => x.Id == model.ReservationRoomCustomerId, cancellationToken: ct);
        if (existing is null)
            return Stop<ReservationGuestSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        var (found, stop) = await LockGuestRoomAsync<ReservationGuestSaveResultDTO>(existing.ReservationRoomId, model.ExpectedStatus, existing.CustomerId, timeout, ct);
        if (stop is not null)
            return stop;
        var room = found!;
        var line = (await _guests.FirstOrDefaultAsync(x => x.Id == model.ReservationRoomCustomerId, false, ct))!;
        var customers = await LoadCustomersAsync(room.HotelId, [line.CustomerId], ct);
        if (!customers.TryGetValue(line.CustomerId, out var customer))
            return Stop<ReservationGuestSaveResultDTO>("HOTEL_MISMATCH", ReservationRules.MsgCustomerOtherHotel);
        var (state, _) = ReservationRules.DocumentOf(Cell<string>(customer, "IdentificationCard"), Cell<EIdentificationType?>(customer, "IdentificationType"), line.NoIdDocument);
        if (wanted && state == ReservationRules.DocEnough)
            return Stop<ReservationGuestSaveResultDTO>("NO_ID_NOT_ALLOWED", ReservationRules.MsgNoIdNotAllowed);

        if (line.NoIdDocument != wanted)
        {
            var old = line.NoIdDocument;
            line.NoIdDocument = wanted;
            _guests.Update(line);
            await _guests.SaveChangesAsync(ct);
            var reason = string.IsNullOrWhiteSpace(model.Reason) ? string.Empty : $", lý do {ChangeLogText.Quote(model.Reason.Trim(), 500)}";
            await LogAsync(room.ReservationId, $"ToggleNoIdDocument: khách mã {line.CustomerId}, {await RoomNameAsync(room, ct)}: Không có giấy tờ: {old} → {wanted}{reason}");
            if (room.Status == EReservationRoomStatus.Checkin)
                await _events.PublishAsync(new ReservationGuestChangedEvent(room.HotelId, room.Id, line.CustomerId, ReservationRules.KindNoId, AppClock.Now, wanted), ct);   // [giờ-thật] mốc của THAO TÁC bật / tắt «không giấy tờ» (nhật ký), không phải giờ lưu trú
        }

        var result = Saved(room, line);
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }
}
