using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Sửa thông tin đơn (M06-F04-EDIT) và Xác nhận đặt phòng (M06-F04-CONFIRM_HOLD) — F-06-04, TX-01, thao tác con (không key, A-18).</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] TX-01 (R-06-04-4…8): khoá chia sẻ <c>TimeSystem</c> → khoá độc quyền <c>Reservation</c> → đơn Booked / Checkin, <c>ExpectedStatus</c> + <c>ExpectedUpdatedDate</c> khớp (lệch ⇒ <c>ERR-STATE</c>, lưu theo RequestId).
    /// Người đặt (D88, R-06-04-6): ô ĐỔI mới kiểm định dạng; lần lưu làm trống cả điện thoại và email trong khi trước đó có ⇒ <c>ORDERER_CONTACT_REQUIRED</c>; đơn đã trống cả hai từ trước vẫn lưu được.
    /// Payment / BookingStatus: giá trị ĐỔI phải đang Sử dụng, giá trị đang lưu giữ được (VW-10). <c>HoldUntil</c> chỉ sửa khi <c>IsHold</c> và chỉ kiểm khi đổi (R-06-04-5). <c>OnlineCode</c> trùng ⇒ chặn (R-06-04-25).
    /// [Side-effect] UPDATE cột đổi + <c>UpdatedDate</c> / <c>UpdatedUser</c>; nhật ký một dòng mỗi trường (ba cột người đặt chỉ «đã đổi» — R-06-04-30). KHÔNG phát sự kiện. Không đổi gì thì không ghi.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> Edit(UpdateReservationCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunEditAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationSaveResultDTO>> RunEditAsync(string requestId, UpdateReservationCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (ReservationRules.CheckOrdererName(model.OrdererFullName, out var name) is { } nameError)
            return StopAt<ReservationSaveResultDTO>(nameof(model.OrdererFullName), nameError);
        if (model.PaymentId is not > 0)
            return StopAt<ReservationSaveResultDTO>(nameof(model.PaymentId), ReservationRules.MsgPaymentRequired);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is null)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        // A-146: khoá CHIA SẺ hình thức thanh toán / nguồn đặt phòng sắp ghi TRƯỚC khoá đơn (thứ tự TimeSystem → danh mục → Reservation) — Xoá / Ngừng danh mục không xen vào giữa kiểm và ghi.
        await _rowLock.LockCatalogRowsAsync(null, null, model.PaymentId, model.BookingStatusId, null, timeout, ct);
        if (!await _rowLock.LockReservationAsync(model.ReservationId, timeout, ct))
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == model.ReservationId, false, ct);
        if (reservation is null)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        if (reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || reservation.Status != model.ExpectedStatus
            || !ReservationEditRules.SameStamp(model.ExpectedUpdatedDate, reservation.UpdatedDate))
            return State<ReservationSaveResultDTO>();

        // ── Người đặt: chỉ kiểm định dạng ô ĐỔI; không được làm trống cả hai (D88) ──
        var phone = reservation.OrdererPhone;
        var email = reservation.OrdererEmail;
        var newPhone = Trim(model.OrdererPhone);
        var newEmail = Trim(model.OrdererEmail);
        if (newPhone != reservation.OrdererPhone)
        {
            if (ReservationRules.CheckPhone(newPhone, out var cleaned) is { } phoneError)
                return Stop<ReservationSaveResultDTO>("PHONE_INVALID", phoneError);
            phone = cleaned;
        }

        if (newEmail != reservation.OrdererEmail)
        {
            if (ReservationRules.CheckEmail(newEmail, out var cleaned) is { } emailError)
                return Stop<ReservationSaveResultDTO>("EMAIL_INVALID", emailError);
            email = cleaned;
        }

        if (phone is null && email is null && (reservation.OrdererPhone is not null || reservation.OrdererEmail is not null))
            return Stop<ReservationSaveResultDTO>("ORDERER_CONTACT_REQUIRED", ReservationRules.MsgOrdererContact);

        if (model.OrdererCustomerId is { } customerId && customerId != reservation.OrdererCustomerId)
        {
            var orderers = await LoadCustomersAsync(reservation.HotelId, [customerId], ct);
            if (!orderers.TryGetValue(customerId, out var orderer))
                return Stop<ReservationSaveResultDTO>(ReservationEditRules.CodeHotelMismatch, ReservationRules.MsgHotelMismatch);
            if (Cell<bool>(orderer, "IsAnonymized") || Cell<int?>(orderer, "MergedIntoId") is not null)
                return Stop<ReservationSaveResultDTO>("CUSTOMER_ANONYMIZED", ReservationRules.MsgCustomerAnonymizedOrderer);
        }

        if (model.PaymentId != reservation.PaymentId && await _payments.FirstOrDefaultAsync(x => x.Id == model.PaymentId, cancellationToken: ct) is not { Status: true })
            return StopAt<ReservationSaveResultDTO>(nameof(model.PaymentId), ReservationRules.MsgPaymentInvalid);
        if (model.BookingStatusId is { } statusId && statusId != reservation.BookingStatusId
            && await _bookingStatuses.FirstOrDefaultAsync(x => x.Id == statusId && x.Status, cancellationToken: ct) is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.BookingStatusId), ReservationRules.MsgBookingStatusInvalid);

        var holdUntil = reservation.HoldUntil;
        if (reservation.IsHold && model.HoldUntil != reservation.HoldUntil)
        {
            if (model.HoldUntil is { } until && until < (await BusinessClockAsync(ct)).Now)   // giờ NGHIỆP VỤ (#102 mục 5)
                return StopAt<ReservationSaveResultDTO>(nameof(model.HoldUntil), ReservationRules.MsgHoldPast);
            holdUntil = model.HoldUntil;
        }

        var online = Trim(model.OnlineCode);
        if (online is not null && online != reservation.OnlineCode
            && await _reservations.FirstOrDefaultAsync(x => x.OnlineCode == online && x.Id != reservation.Id, cancellationToken: ct) is { } taken)
            return Stop<ReservationSaveResultDTO>(ReservationEditRules.CodeOnlineCodeDuplicate, $"Mã đặt phòng trực tuyến {online} đã gắn với đơn {taken.BookingReference}. Nhập mã khác hoặc để trống.");

        // ── Ghi + nhật ký từng trường (A-67; người đặt chỉ «đã đổi» — R-06-04-30) ──
        var lines = new List<string>();
        void Personal(string field, string? before, string? after) { if (before != after) lines.Add($"Edit: {field}: đã đổi"); }
        void Plain(string field, string? before, string? after) { if (before != after) lines.Add($"Edit: {field}: {ChangeLogText.Quote(before)} → {ChangeLogText.Quote(after)}"); }
        static string Flag(bool value) => ChangeLogText.FlagText(value, "có", "không");
        Personal("Người đặt", reservation.OrdererFullName, name);
        Personal("Điện thoại người đặt", reservation.OrdererPhone, phone);
        Personal("Email người đặt", reservation.OrdererEmail, email);
        Plain("Hồ sơ người đặt", reservation.OrdererCustomerId is { } oldOrderer ? $"khách #{oldOrderer}" : null, model.OrdererCustomerId is { } newOrderer ? $"khách #{newOrderer}" : null);
        if (reservation.PaymentId != model.PaymentId)
        {
            var paymentNames = (await _payments.GetAllAsync(x => x.Id == reservation.PaymentId || x.Id == model.PaymentId, ct)).ToDictionary(x => x.Id, x => x.Name);
            Plain("Hình thức thanh toán", reservation.PaymentId is { } a ? paymentNames.GetValueOrDefault(a) : null, model.PaymentId is { } b ? paymentNames.GetValueOrDefault(b) : null);
        }

        if (reservation.BookingStatusId != model.BookingStatusId)
        {
            var sourceNames = (await _bookingStatuses.GetAllAsync(x => x.Id == reservation.BookingStatusId || x.Id == model.BookingStatusId, ct)).ToDictionary(x => x.Id, x => x.Name);
            Plain("Nguồn đặt phòng", reservation.BookingStatusId is { } a ? sourceNames.GetValueOrDefault(a) : null, model.BookingStatusId is { } b ? sourceNames.GetValueOrDefault(b) : null);
        }
        Plain("Mã đặt phòng trực tuyến", reservation.OnlineCode, online);
        // Cờ ghi bằng chữ (lessons #2: ChangeLogText.FlagText của lõi), không «True → False» (A-146, review R1 minor).
        Plain("Khách đoàn", Flag(reservation.IsVisitors), Flag(model.IsVisitors!.Value));
        Plain("Tên đặt phòng", reservation.BookingName, Trim(model.BookingName));
        Plain("Màu đoàn", reservation.ColorVisitors, Trim(model.ColorVisitors));
        Plain("Có bữa sáng", Flag(reservation.IsBreakfast), Flag(model.IsBreakfast!.Value));
        Plain("Ghi tiền mặc định vào sổ quỹ chung", Flag(reservation.AutoMoveToMain), Flag(model.AutoMoveToMain!.Value));
        Plain("Giữ phòng đến", reservation.HoldUntil?.ToString("dd/MM/yyyy HH:mm"), holdUntil?.ToString("dd/MM/yyyy HH:mm"));
        Plain("Ghi chú", reservation.Note, Trim(model.Note));

        if (lines.Count > 0)
        {
            reservation.OrdererFullName = name;
            reservation.OrdererPhone = phone;
            reservation.OrdererEmail = email;
            reservation.OrdererCustomerId = model.OrdererCustomerId;
            reservation.PaymentId = model.PaymentId;
            reservation.BookingStatusId = model.BookingStatusId;
            reservation.OnlineCode = online;
            reservation.IsVisitors = model.IsVisitors.Value;
            reservation.BookingName = Trim(model.BookingName);
            reservation.ColorVisitors = Trim(model.ColorVisitors);
            reservation.IsBreakfast = model.IsBreakfast.Value;
            reservation.AutoMoveToMain = model.AutoMoveToMain.Value;
            reservation.HoldUntil = holdUntil;
            reservation.Note = Trim(model.Note);
            reservation.UpdatedDate = AppClock.Now;
            reservation.UpdatedUser = _currentUser.UserId;
            foreach (var line in lines)
                await LogAsync(reservation.Id, line);
            _reservations.Update(reservation);
            await _reservations.SaveChangesAsync(ct);
        }

        var result = new ReservationSaveResultDTO { ReservationId = reservation.Id, BookingReference = reservation.BookingReference };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-24: TX-01 (khoá chia sẻ <c>TimeSystem</c>, khoá độc quyền <c>Reservation</c>; <c>ExpectedStatus</c> + <c>ExpectedUpdatedDate</c>); đơn không tạm giữ hoặc ở nhóm Cuối ⇒ <c>ERR-STATE</c>. Không cần lý do; không thêm giới hạn người xác nhận (OQ-M06-081).
    /// [Side-effect] <c>IsHold</c> false, <c>HoldUntil</c> trống, <c>UpdatedDate</c> / <c>UpdatedUser</c>; MỘT dòng nhật ký; phát lại EV-01 mang <c>IsHold</c> false. Không đổi phòng-đơn, giá, giao dịch.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> ConfirmHold(ConfirmHoldCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId, (requestId, timeout) => RunConfirmHoldAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationSaveResultDTO>> RunConfirmHoldAsync(string requestId, ConfirmHoldCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is null)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (!await _rowLock.LockReservationAsync(model.ReservationId, timeout, ct))
            return Stop<ReservationSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == model.ReservationId, false, ct);
        if (reservation is null)
            return Stop<ReservationSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (!reservation.IsHold || reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || reservation.Status != model.ExpectedStatus
            || !ReservationEditRules.SameStamp(model.ExpectedUpdatedDate, reservation.UpdatedDate))
            return State<ReservationSaveResultDTO>();

        var oldUntil = reservation.HoldUntil;
        reservation.IsHold = false;
        reservation.HoldUntil = null;
        reservation.UpdatedDate = AppClock.Now;
        reservation.UpdatedUser = _currentUser.UserId;
        await LogAsync(reservation.Id, $"ConfirmHold: Tạm giữ: có → không (Giữ phòng đến: {ChangeLogText.Quote(oldUntil?.ToString("dd/MM/yyyy HH:mm"))} → {ChangeLogText.Quote(null)})");
        _reservations.Update(reservation);
        await _reservations.SaveChangesAsync(ct);

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var from = rooms.Count == 0 ? reservation.CreatedDate : rooms.Min(x => x.CheckInTime);
        var to = rooms.Count == 0 ? reservation.CreatedDate : rooms.Max(x => x.CheckOutTime);
        await _events.PublishAsync(new ReservationCreatedEvent(reservation.HotelId, reservation.Id, reservation.BookingReference, from, to, reservation.PartnerId, false), ct);

        var result = new ReservationSaveResultDTO { ReservationId = reservation.Id, BookingReference = reservation.BookingReference };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }
}
