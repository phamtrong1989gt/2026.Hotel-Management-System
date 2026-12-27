using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// ĐỢT 3 (A-127) — hoàn tác MỘT phòng-đơn: K10 <c>UndoCheckIn</c> (F-06-10, TX-03), K11 <c>UndoCheckOut</c> (F-06-14, TX-04 biến thể), K12 <c>UndoCancel</c> (F-06-15, TX-06 biến thể).
/// GATE-12 kiểm theo thứ tự đặc tả, dừng ở lỗi đầu tiên, mọi từ chối xảy ra TRƯỚC lần ghi đầu tiên. Tiền CHỈ đọc qua VW-06 <see cref="IFolioBalanceView"/> (không đọc <c>Transaction</c>).
/// Lý do bắt buộc; nhật ký MỖI trường một dòng dưới đơn (A-67, không dữ liệu cá nhân — Q-62); <c>StatusChangedAt</c> = giờ hoàn tác ở K11 / K12 (OQ-M06-079, A-127 mục 3).
/// </summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-10-22, R-06-14-22, R-06-15-22 (mục chỉ hiện khi cùng ngày hệ thống); xem trước R-06-10-4 / -7, R-06-14-5 / -14, R-06-15-5 / -8 / -12. KHÔNG thay GATE-12 của lệnh.
    /// [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<ReservationUndoPrecheckDTO>> GetUndoPrecheck(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationUndoPrecheckDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (ReservationUndoRules.KindOf(room.Status) is not { } kind)
                return APIResponseWith<ReservationUndoPrecheckDTO>.WithMessage(false, ReservationRules.MsgStateChanged);
            var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct))!;
            var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
            var hotel = await CurrentHotelAsync(ct);
            var dto = new ReservationUndoPrecheckDTO
            {
                ReservationRoomId = room.Id, ReservationId = reservation.Id, BookingReference = reservation.BookingReference, Kind = kind, Status = room.Status, ExpectedRoomId = room.RoomId,
                RoomCode = physical?.Code, CheckInTime = room.CheckInTime, CheckOutTime = room.CheckOutTime, ActualCheckInTime = room.ActualCheckInTime, ActualCheckOutTime = room.ActualCheckOutTime,
                StatusChangedAt = room.StatusChangedAt, UndoWithinMinutes = ReservationUndoRules.UndoWindowMinutes(hotel?.CheckInUndoWithinMinutes),
            };
            if (await _timeSystem.GetAsync(ct) is not { } system || hotel is null)
            {
                dto.BlockCode = ReservationRules.CodeNoSystemDate;
                dto.BlockMessage = ReservationRules.MsgNoSystemDate;
                return APIResponseWith<ReservationUndoPrecheckDTO>.StatusOk(dto);
            }

            dto.SystemDate = system.Date;
            var now = AppClock.Now;   // MỘT lần đọc: số giây còn lại của hộp và phép kiểm hạn (giờ thật — CF-48)
            if (kind == ReservationUndoRules.KindUndoCheckIn && room.StatusChangedAt is { } changedAt)
                dto.UndoRemainingSeconds = (int)Math.Floor((changedAt.AddMinutes(dto.UndoWithinMinutes) - now).TotalSeconds);
            dto.Available = ReservationUndoRules.SameSystemDay(room.StatusDateSystem, system.Date);
            if (!dto.Available)
            {
                dto.BlockCode = ReservationEditRules.CodeErrState;
                dto.BlockMessage = ReservationUndoRules.MsgNotSameDay;
                return APIResponseWith<ReservationUndoPrecheckDTO>.StatusOk(dto);
            }

            var facts = await _folioBalance.GetRoomFactsAsync(room.Id, null, false, ct);
            switch (kind)
            {
                case ReservationUndoRules.KindUndoCheckIn:
                    if (!ReservationUndoRules.WithinUndoWindow(room.StatusChangedAt, now, dto.UndoWithinMinutes))
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeUndoExpired, ReservationUndoRules.MsgUndoExpired(dto.UndoWithinMinutes));
                    else if (facts is null)
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeGateUnavailable, ReservationUndoRules.MsgFolioUnavailable);
                    else if (facts.EffectiveCount > 0)
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeActiveTransaction, ReservationUndoRules.MsgActiveTransaction);
                    break;
                case ReservationUndoRules.KindUndoCheckOut:
                    // ĐỔI 2026-12-04 theo dev (#107 mục 2, 3): khoảng kiểm = khoảng phòng-đơn SẼ chiếm sau hoàn tác (quá hạn theo giờ nghiệp vụ ⇒ tới hết ngày hệ thống); + Tồn (HET_PHONG)
                    // SỬA 2026-12-05 (review lần 4, decisions #109 W5): giờ nghiệp vụ đọc MỘT lần, dùng CHUNG cho khoảng sẽ chiếm và quét Tồn (như lệnh UndoCheckOut)
                    var precheckNow = _availability.BusinessNow(system.Date);
                    var plannedOut = (await UndoCheckOutPlanAsync(room, hotel, ct)).CheckOutTime;   // ngày trả khôi phục (dev 2026-12-11) — kiểm trên khoảng này
                    var undoTo = UndoCheckOutHeldTo(plannedOut, precheckNow, hotel);
                    if (await HolderOfRoomAsync(room, hotel, undoTo, precheckNow, ct) is { } holder)   // #116 W3: INV-15 cùng mốc precheckNow (không đọc đồng hồ lần hai)
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeGateBlocked, ReservationUndoRules.MsgRoomHeld(physical?.Code, holder));
                    else if (await InvoiceIssueAsync(reservation, ct) is { } invoiceIssue)   // (4) R-06-14-6 (A-146)
                        (dto.BlockCode, dto.BlockMessage) = invoiceIssue;
                    else if (await UndoCheckOutStockAsync(room, physical, hotel, plannedOut, undoTo, precheckNow, ct) is { } checkoutShortage)   // (5) Tồn THẬT (#107 mục 3)
                        (dto.BlockCode, dto.BlockMessage) = (ReservationRules.CodeNoRooms, checkoutShortage.Message);
                    if (facts is { HasRoomHour: true } or { HasEalOut: true })
                        dto.Warnings.Add(ReservationUndoRules.MsgHourChargeReminder);
                    break;
                default:
                    if (facts is null)
                    {
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeGateUnavailable, ReservationUndoRules.MsgFolioUnavailable);
                        break;
                    }

                    if (facts.CancelFeeTotal is { } fee)
                    {
                        (dto.BlockCode, dto.BlockMessage) = (ReservationUndoRules.CodeCancelFee, ReservationUndoRules.MsgCancelFee(fee));
                        break;
                    }

                    if (await InvoiceIssueAsync(reservation, ct) is { } cancelInvoiceIssue)   // (4) R-06-15-7 (A-146)
                    {
                        (dto.BlockCode, dto.BlockMessage) = cancelInvoiceIssue;
                        break;
                    }

                    var (shortage, warning) = await UndoCancelRoomCheckAsync(room, hotel, physical?.Code, _availability.BusinessNow(system.Date), ct);   // #116 W3: MỘT mốc cho Tồn + INV-15
                    if (shortage is not null)
                        (dto.BlockCode, dto.BlockMessage) = (ReservationRules.CodeNoRooms, shortage.Message);   // ĐỔI 2026-12-04 (decisions #95)
                    if (warning is not null)
                        dto.Warnings.Add(warning);
                    break;
            }

            return APIResponseWith<ReservationUndoPrecheckDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationUndoPrecheckDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K10 (R-06-10-1…21): TX-03 { khoá S <c>TimeSystem</c> → <c>ExpectedDate</c> (<c>ERR-DAY</c>) → khoá S <c>Room</c> → khoá X <c>Reservation</c> → khoá X <c>ReservationRoom</c>
    /// → (1) Checkin + cùng ngày hệ thống + <c>ExpectedStatus</c> 3 + <c>ExpectedRoomId</c> (<c>ERR-STATE</c>) → (1b) CF-48 (<c>QUA_THOI_HAN_HOAN_TAC</c>) → (2) lý do (<c>REASON_REQUIRED</c>)
    /// → (3) VW-06 <c>EffectiveCount</c> = 0 (<c>HAS_ACTIVE_TRANSACTION</c>) }.
    /// [Side-effect] <c>Status</c> 1, <c>StatusDateSystem</c> khôi phục (R-06-10-12), <c>PrevStatusDateSystem</c> / <c>ActualCheckInTime</c> / <c>StatusChangedAt</c> trống, <c>CheckInUndoCount</c> + 1,
    /// <c>UpdatedDate/User</c>; dòng giá <c>Status</c> 1; <c>Reservation.Status</c>; nhật ký <c>UndoCheckIn</c>; EV-25. Giữ <c>RoomId</c>, <c>CheckInTime</c>, giá, khách; KHÔNG ghi <c>Transaction</c> / <c>Room</c>.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckIn(UndoReservationRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunUndoCheckInAsync(requestId, model, timeout, ct), null, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K11 (R-06-14-1…25): TX-04 biến thể { khoá S <c>TimeSystem</c> → <c>ExpectedDate</c> → applock tồn (A-109 — THÊM 2026-12-04 theo dev, #107 mục 3) → khoá X <c>Room</c> → khoá X <c>Reservation</c> → khoá X <c>ReservationRoom</c>
    /// → (1) Checkout + cùng ngày + <c>ExpectedStatus</c> 4 + <c>ExpectedRoomId</c> → (2) lý do → (3) INV-15 + CF-17 trên khoảng SẼ chiếm sau hoàn tác (<c>GATE_BLOCKED</c>; ĐỔI #107 mục 2: quá hạn theo giờ nghiệp vụ
    /// ⇒ tới hết ngày hệ thống) → (4) hoá đơn MOD-09 qua <see cref="IReservationInvoiceGate"/> (<c>GATE_BLOCKED</c> câu nguyên văn; lỗi ⇒ <c>GATE_UNAVAILABLE</c>; A-146 thay decisions #41)
    /// → (5) Tồn THẬT của loại trên cùng khoảng (<c>HET_PHONG</c>, không field; thuê giờ không kiểm — #95.1; THÊM #107 mục 3) }.
    /// [Side-effect] <c>Status</c> 3, <c>StatusDateSystem</c> ← <c>PrevStatusDateSystem</c>, <c>PrevStatusDateSystem</c> / <c>PrevHousekeepingStatus</c> / <c>ActualCheckOutTime</c> trống, <c>StatusChangedAt</c> = giờ hoàn tác;
    /// dòng giá <c>Status</c> 3 (đêm đã cắt GIỮ <c>IsEffective</c> false, <c>CheckOutTime</c> không đổi — R-06-14-11); <c>Reservation.Status</c>; nhật ký <c>UndoCheckOut</c>; EV-27 (MOD-05 <see cref="HousekeepingCheckOutUndoneHandler"/> nhận ĐỒNG BỘ — K67; bên nhận từ chối ⇒ rollback).
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckOut(UndoReservationRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunUndoCheckOutAsync(requestId, model, timeout, ct), null, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K12 (R-06-15-1…24): TX-06 biến thể { khoá S <c>TimeSystem</c> → <c>ExpectedDate</c> → applock tồn (A-109) → khoá X <c>Room</c> (khi có) → khoá X <c>Reservation</c> → khoá X <c>ReservationRoom</c>
    /// → (1) Cancel / NoShow + cùng ngày + <c>ExpectedStatus</c> → (2) lý do → (3) <c>CANCEL_FEE</c> hiệu lực (<c>CON_PHI_HUY</c>) → (4) hoá đơn MOD-09 (<c>GATE_BLOCKED</c> / <c>GATE_UNAVAILABLE</c>, A-146) → (5) Tồn THẬT mọi phòng-đơn (<c>HET_PHONG</c> — ĐỔI 2026-12-04 theo dev, decisions #95; CF-16 không còn nới) }.
    /// [Side-effect] <c>Status</c> 1, <c>StatusDateSystem</c> ← <c>PrevStatusDateSystem</c>, <c>PrevStatusDateSystem</c> trống, <c>StatusChangedAt</c> = giờ hoàn tác; phòng đã bị giữ ⇒ <c>RoomId</c> phòng-đơn +
    /// dòng giá hiệu lực <c>Date</c> ≥ ngày hệ thống về trống (R-06-15-12); dòng giá <c>Status</c> 1; <c>Reservation.Status</c>; nhật ký <c>UndoCancel</c>; EV-28. KHÔNG đổi ngày / giá / số khách.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCancel(UndoReservationRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunUndoCancelAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunUndoCheckInAsync(string requestId, UndoReservationRoomCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (CheckUndoInput(model, out var reason) is { } invalid)
            return invalid;
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (before.RoomId is { } lockRoom)
            await _rowLock.LockRoomsAsync([lockRoom], RowLockMode.Shared, timeout, ct);   // TX-03: khoá CHIA SẺ Room (R-06-10-9)
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        // (1) R-06-10-3, -9
        if (room.Status != EReservationRoomStatus.Checkin || model.ExpectedStatus != EReservationRoomStatus.Checkin || model.ExpectedRoomId != room.RoomId
            || !ReservationUndoRules.SameSystemDay(room.StatusDateSystem, systemDate))
            return State<ReservationRoomSaveResultDTO>();
        // (1b) R-06-10-4, -5
        var now = AppClock.Now;
        var minutes = ReservationUndoRules.UndoWindowMinutes((await CurrentHotelAsync(ct))?.CheckInUndoWithinMinutes);
        if (!ReservationUndoRules.WithinUndoWindow(room.StatusChangedAt, now, minutes))
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeUndoExpired, ReservationUndoRules.MsgUndoExpired(minutes));
        // (2) R-06-10-6
        if (reason is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);
        // (3) R-06-10-7: VW-06, mọi Folio của đơn, theo phòng phát sinh — KHÔNG đọc Transaction
        var facts = await _folioBalance.GetRoomFactsAsync(room.Id, null, false, ct);
        if (facts is null)   // kiểm tra không trả kết quả = vướng Chặn (R-06-10-8, LF-M06-01)
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeGateUnavailable, ReservationUndoRules.MsgFolioUnavailable);
        if (facts.EffectiveCount > 0)
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeActiveTransaction, ReservationUndoRules.MsgActiveTransaction);

        // ── Ghi (TX-03) — nhật ký MỖI trường một dòng TRƯỚC khi lưu (R-06-10-19, -20) ──
        var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
        var head = $"{ReservationUndoRules.KindUndoCheckIn}: phòng {physical?.Code} {PmsText.RoomMark(room.Id)} của đơn {reservation.BookingReference}";
        var newStatusDate = ReservationUndoRules.RestoreCheckInStatusDate(room.PrevStatusDateSystem, systemDate);
        await LogAsync(reservation.Id, $"{head}: Trạng thái: {EReservationRoomStatus.Checkin.ToDisplayName()} → {EReservationRoomStatus.Booked.ToDisplayName()}, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
        await LogAsync(reservation.Id, $"{head}: Ngày hệ thống của trạng thái: {ChangeLogText.Quote(UndoDay(room.StatusDateSystem))} → {ChangeLogText.Quote(UndoDay(newStatusDate))}");
        await LogAsync(reservation.Id, $"{head}: Ngày trạng thái trước: {ChangeLogText.Quote(UndoDay(room.PrevStatusDateSystem))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Giờ vào thực tế: {ChangeLogText.Quote(UndoStamp(room.ActualCheckInTime))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Giờ đổi trạng thái: {ChangeLogText.Quote(UndoStamp(room.StatusChangedAt))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Số lần hoàn tác Check-in: {room.CheckInUndoCount} → {room.CheckInUndoCount + 1}");
        room.Status = EReservationRoomStatus.Booked;
        room.StatusDateSystem = newStatusDate;
        room.PrevStatusDateSystem = null;
        room.ActualCheckInTime = null;
        room.StatusChangedAt = null;
        room.CheckInUndoCount++;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);
        await SyncPriceStatusAsync(room.Id, EReservationRoomStatus.Booked, null, ct);   // giữ Price / IsEffective / RoomId (R-06-10-14)
        await RederiveReservationAsync(reservation, ReservationUndoRules.KindUndoCheckIn, ct);
        await _events.PublishAsync(new ReservationRoomCheckInUndoneEvent(reservation.HotelId, reservation.Id, room.Id, room.RoomId ?? 0, reason, systemDate, requestId), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunUndoCheckOutAsync(string requestId, UndoReservationRoomCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (CheckUndoInput(model, out var reason) is { } invalid)
            return invalid;
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        await _rowLock.LockAvailabilityAsync(timeout, ct);   // THÊM 2026-12-04 theo dev (#107 mục 3): applock tồn TRƯỚC khi đọc Tồn / lịch phòng, giữ tới commit (A-109; thứ tự như hoàn tác Huỷ — A-146)
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        // TX-04: khoá ĐỘC QUYỀN Room — hàng mà bộ nhận EV-27 của MOD-05 ghi (R-06-14-8)
        await _rowLock.LockRoomsAsync(new[] { before.RoomId ?? 0, model.ExpectedRoomId ?? 0 }.Where(x => x > 0).Distinct().ToList(), RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        // (1) R-06-14-3, -8
        if (room.Status != EReservationRoomStatus.Checkout || model.ExpectedStatus != EReservationRoomStatus.Checkout || model.ExpectedRoomId != room.RoomId
            || !ReservationUndoRules.SameSystemDay(room.StatusDateSystem, systemDate))
            return State<ReservationRoomSaveResultDTO>();
        // (2) R-06-14-4
        if (reason is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);
        // (3) R-06-14-5: INV-15 kể cả đệm CF-17, kiểm DƯỚI khoá; chốt cuối = UX_ReservationRoom_RoomId_Checkin (ERR-ROOM ở RunWriteAsync, R-06-14-9)
        // ĐỔI 2026-12-04 theo dev (#107 mục 2): khoảng kiểm = khoảng SẼ chiếm sau hoàn tác — quay lại Checkin mà giờ trả dự kiến < giờ nghiệp vụ hiện tại ⇒ quá hạn, giữ tới 0:00 sau ngày hệ thống
        // (trước: khoảng dự kiến [nhận, trả) ⇒ 13:00 hoàn tác khách trả 12:00 lọt khách khác nhận 14:00 cùng phòng)
        var hotel = (await CurrentHotelAsync(ct))!;
        var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
        // SỬA 2026-12-05 (review lần 4 đợt #108 — decisions #109 W5): đọc giờ nghiệp vụ MỘT lần, dùng CHUNG cho khoảng SẼ chiếm (undoTo) và quét Tồn (StockCheckAsync bản nhận businessNow);
        // trước: quét Tồn đọc đồng hồ LẦN HAI ⇒ đồng hồ nhảy qua giờ trả của phòng-đơn khác giữa hai lần ⇒ quyết định trên hai mốc khác nhau (như EditRoom trước #108 B1).
        var businessNow = _availability.BusinessNow(systemDate);
        var restore = await UndoCheckOutPlanAsync(room, hotel, ct);   // ngày trả dự kiến + đêm lấy lại (dev 2026-12-11) — mọi kiểm dưới đây dùng khoảng SAU khôi phục
        var undoTo = UndoCheckOutHeldTo(restore.CheckOutTime, businessNow, hotel);
        if (await HolderOfRoomAsync(room, hotel, undoTo, businessNow, ct) is { } holder)   // #116 W3 (review lần 6): INV-15 cùng mốc businessNow — trước: FindConflictAsync đọc đồng hồ LẦN HAI
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeGateBlocked, ReservationUndoRules.MsgRoomHeld(physical?.Code, holder));
        // (4) hoá đơn MOD-09 (R-06-14-6): bill trong hoá đơn còn hiệu lực ⇒ GATE_BLOCKED, câu nguyên văn của MOD-09 (A-146 — thay decisions #41)
        if (await InvoiceBlockAsync(reservation, ct) is { } invoiceBlock)
            return invoiceBlock;
        // (5) THÊM 2026-12-04 theo dev (#107 mục 3): Tồn THẬT của loại trên khoảng SẼ chiếm (dưới applock tồn, TRƯỚC lần ghi đầu — lessons #26); thiếu ⇒ HET_PHONG, không ghi, không lưu theo RequestId
        if (await UndoCheckOutStockAsync(room, physical, hotel, restore.CheckOutTime, undoTo, businessNow, ct) is { } shortage)
            return NoRooms<ReservationRoomSaveResultDTO>(shortage);
        var facts = await _folioBalance.GetRoomFactsAsync(room.Id, null, false, ct);
        var warnings = facts is { HasRoomHour: true } or { HasEalOut: true } ? new List<string> { ReservationUndoRules.MsgHourChargeReminder } : [];

        // ── Ghi (TX-04 biến thể hoàn tác) ──
        var now = AppClock.Now;
        var oldActual = room.ActualCheckOutTime;
        var oldHousekeeping = room.PrevHousekeepingStatus;
        var checkedOutAt = room.StatusChangedAt;   // giờ máy lúc ghi lần trả bị hoàn tác — Buồng phòng so trên cùng đồng hồ (R-05-03-26)
        var head = $"{ReservationUndoRules.KindUndoCheckOut}: phòng {physical?.Code} {PmsText.RoomMark(room.Id)} của đơn {reservation.BookingReference}";
        await LogAsync(reservation.Id, $"{head}: Trạng thái: {EReservationRoomStatus.Checkout.ToDisplayName()} → {EReservationRoomStatus.Checkin.ToDisplayName()}, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
        await LogAsync(reservation.Id, $"{head}: Ngày hệ thống của trạng thái: {ChangeLogText.Quote(UndoDay(room.StatusDateSystem))} → {ChangeLogText.Quote(UndoDay(room.PrevStatusDateSystem))}");
        await LogAsync(reservation.Id, $"{head}: Ngày trạng thái trước: {ChangeLogText.Quote(UndoDay(room.PrevStatusDateSystem))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Giờ rời thực tế: {ChangeLogText.Quote(UndoStamp(oldActual))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Giờ đổi trạng thái: {ChangeLogText.Quote(UndoStamp(room.StatusChangedAt))} → {ChangeLogText.Quote(UndoStamp(now))}");
        await LogAsync(reservation.Id, $"{head}: Trạng thái buồng phòng trước: {ChangeLogText.Quote(oldHousekeeping?.ToDisplayName())} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: dòng giá: Trạng thái: {EReservationRoomStatus.Checkout.ToDisplayName()} → {EReservationRoomStatus.Checkin.ToDisplayName()}");
        if (restore.CheckOutTime != room.CheckOutTime)
        {
            await LogAsync(reservation.Id, $"{head}: Giờ trả: {ChangeLogText.Quote(UndoStamp(room.CheckOutTime))} → {ChangeLogText.Quote(UndoStamp(restore.CheckOutTime))}");
            room.CheckOutTime = restore.CheckOutTime;
        }

        foreach (var night in restore.CutNights)
            await LogAsync(reservation.Id, $"{head}: giá đêm {ReservationRules.ShowDate(night)}: Hiệu lực: Không → Có");
        room.Status = EReservationRoomStatus.Checkin;
        room.StatusDateSystem = room.PrevStatusDateSystem;
        room.PrevStatusDateSystem = null;
        room.PrevHousekeepingStatus = null;
        room.ActualCheckOutTime = null;
        room.StatusChangedAt = now;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);
        await SyncPriceStatusAsync(room.Id, EReservationRoomStatus.Checkin, null, ct, restore.CutRowIds);   // chỉ đêm do lần trả này cắt được lấy lại (R-06-14-11)
        await RederiveReservationAsync(reservation, ReservationUndoRules.KindUndoCheckOut, ct);
        await _events.PublishAsync(new ReservationRoomCheckOutUndoneEvent(reservation.HotelId, reservation.Id, room.Id, room.RoomId ?? 0, systemDate, oldActual, oldHousekeeping, reason, requestId) { CheckedOutAt = checkedOutAt }, ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate, Warnings = warnings };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);   // cảnh báo gắn TRƯỚC khi lưu (A-146)
        return Done(result);
    }

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunUndoCancelAsync(string requestId, UndoReservationRoomCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (CheckUndoInput(model, out var reason) is { } invalid)
            return invalid;
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        await _rowLock.LockAvailabilityAsync(timeout, ct);   // A-109: khoá TRƯỚC khi đọc Tồn / lịch phòng, giữ tới commit (decisions #44)
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (before.RoomId is { } lockRoom)
            await _rowLock.LockRoomsAsync([lockRoom], RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        var previous = room.Status;
        // (1) R-06-15-3, -10
        if (previous is not (EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow) || model.ExpectedStatus != previous
            || !ReservationUndoRules.SameSystemDay(room.StatusDateSystem, systemDate))
            return State<ReservationRoomSaveResultDTO>();
        // (2) R-06-15-4
        if (reason is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);
        // (3) R-06-15-5: CANCEL_FEE hiệu lực qua VW-06 (decisions #38)
        var facts = await _folioBalance.GetRoomFactsAsync(room.Id, null, false, ct);
        if (facts is null)   // R-06-15-9: kiểm tra không trả kết quả = vướng Chặn
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeGateUnavailable, ReservationUndoRules.MsgFolioUnavailable);
        if (facts.CancelFeeTotal is { } fee)
            return Stop<ReservationRoomSaveResultDTO>(ReservationUndoRules.CodeCancelFee, ReservationUndoRules.MsgCancelFee(fee));
        // (4) hoá đơn MOD-09 (R-06-15-7): bill trong hoá đơn còn hiệu lực ⇒ GATE_BLOCKED (A-146 — thay decisions #41). (5) R-06-15-8 / -12
        if (await InvoiceBlockAsync(reservation, ct) is { } invoiceBlock)
            return invoiceBlock;
        var hotel = (await CurrentHotelAsync(ct))!;
        var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
        var (shortage, warning) = await UndoCancelRoomCheckAsync(room, hotel, physical?.Code, _availability.BusinessNow(systemDate), ct);   // #116 W3: MỘT mốc cho Tồn + INV-15
        if (shortage is not null)
            return NoRooms<ReservationRoomSaveResultDTO>(shortage);   // ĐỔI 2026-12-04 theo dev — không cho đặt vượt (decisions #95)
        var release = room.RoomId is not null && warning is not null;   // có phòng + cảnh báo ⇔ phòng đã bị phòng-đơn khác giữ

        // ── Ghi (TX-06 biến thể hoàn tác) ──
        var now = AppClock.Now;
        var head = $"{ReservationUndoRules.KindUndoCancel}: {await RoomNameAsync(room, ct)} của đơn {reservation.BookingReference}";
        await LogAsync(reservation.Id, $"{head}: Trạng thái: {previous.ToDisplayName()} → {EReservationRoomStatus.Booked.ToDisplayName()}, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
        await LogAsync(reservation.Id, $"{head}: Ngày hệ thống của trạng thái: {ChangeLogText.Quote(UndoDay(room.StatusDateSystem))} → {ChangeLogText.Quote(UndoDay(room.PrevStatusDateSystem))}");
        await LogAsync(reservation.Id, $"{head}: Ngày trạng thái trước: {ChangeLogText.Quote(UndoDay(room.PrevStatusDateSystem))} → {ChangeLogText.Quote(string.Empty)}");
        await LogAsync(reservation.Id, $"{head}: Giờ đổi trạng thái: {ChangeLogText.Quote(UndoStamp(room.StatusChangedAt))} → {ChangeLogText.Quote(UndoStamp(now))}");
        if (release)
            await LogAsync(reservation.Id, $"{head}: Phòng: {ChangeLogText.Quote(physical?.Code)} → {ChangeLogText.Quote(string.Empty)} (phòng đang được đơn khác giữ, xếp lại)");
        await LogAsync(reservation.Id, $"{head}: dòng giá: Trạng thái: {previous.ToDisplayName()} → {EReservationRoomStatus.Booked.ToDisplayName()}");
        var releasedRoom = release ? room.RoomId : null;
        room.Status = EReservationRoomStatus.Booked;
        room.StatusDateSystem = room.PrevStatusDateSystem;
        room.PrevStatusDateSystem = null;
        room.StatusChangedAt = now;
        if (release)
            room.RoomId = null;   // ngoại lệ có tên của INV-06 (R-06-15-12)
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);
        await SyncPriceStatusAsync(room.Id, EReservationRoomStatus.Booked, release ? systemDate.Date : null, ct);
        await RederiveReservationAsync(reservation, ReservationUndoRules.KindUndoCancel, ct);
        await _events.PublishAsync(new ReservationRoomCancelUndoneEvent(reservation.HotelId, reservation.Id, room.Id, previous, reason, systemDate, releasedRoom, requestId), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate, Warnings = warning is null ? [] : [warning] };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);   // cảnh báo gắn TRƯỚC khi lưu (A-146)
        return Done(result);
    }

    /// <summary>
    /// GATE-12 điều kiện (4) (R-06-14-6, R-06-15-7; A-146): hỏi MOD-09 qua <see cref="IReservationInvoiceGate"/> DƯỚI khoá X <c>Reservation</c>; vướng ⇒ <c>GATE_BLOCKED</c> với câu NGUYÊN VĂN của MOD-09;
    /// kiểm lỗi ⇒ vướng Chặn <c>GATE_UNAVAILABLE</c> «Không kiểm tra được điều kiện của Hoá đơn điện tử» (R-06-14-7, R-06-15-9). Không vướng ⇒ null. Chỉ đọc.
    /// </summary>
    private async Task<Attempt<ReservationRoomSaveResultDTO>?> InvoiceBlockAsync(Reservation reservation, CancellationToken ct)
        => await InvoiceIssueAsync(reservation, ct) is { } issue ? Stop<ReservationRoomSaveResultDTO>(issue.Code, issue.Message) : null;

    /// <summary>Gọi kiểm GATE-12 (4), đổi lỗi thành vướng <c>GATE_UNAVAILABLE</c>; dùng chung cho lệnh (dưới khoá) và hộp xem trước. Trả (mã Reservation, câu) hoặc null.</summary>
    private async Task<(string Code, string Message)?> InvoiceIssueAsync(Reservation reservation, CancellationToken ct)
    {
        try
        {
            return await _invoiceGate.CheckAsync(reservation.Id, reservation.BookingReference, ct) is { } issue
                ? (ReservationUndoRules.CodeGateBlocked, issue.Message)
                : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Đơn đặt phòng: kiểm GATE-12 (4) của hoá đơn điện tử lỗi");
            return (ReservationUndoRules.CodeGateUnavailable, ReservationUndoRules.MsgInvoiceUnavailable);
        }
    }

    /// <summary>Kiểm ô chung của lệnh hoàn tác TRƯỚC khoá: thiếu <c>ExpectedStatus</c>, lý do quá 500 ký tự (lỗi ô). Lý do TRỐNG kiểm sau theo thứ tự GATE-12 (decisions #42).</summary>
    private static Attempt<ReservationRoomSaveResultDTO>? CheckUndoInput(UndoReservationRoomCommand model, out string? reason)
    {
        reason = null;
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        return ReservationEditRules.CheckReason(model.Reason, false, out reason) is { } tooLong ? StopAt<ReservationRoomSaveResultDTO>(nameof(model.Reason), tooLong) : null;
    }

    /// <summary>
    /// Mã đơn của phòng-đơn Booked / Checkin KHÁC đang giữ phòng của <paramref name="room"/> trong [giờ nhận, <paramref name="to"/>) kèm đệm CF-17 (INV-15); không có phòng / không trùng ⇒ null.
    /// <paramref name="to"/> = giờ trả dự kiến (hoàn tác Huỷ — Booked không quá hạn) hoặc <see cref="UndoCheckOutHeldTo"/> (hoàn tác Check-out — #107 mục 2).
    /// <paramref name="businessNow"/> = giờ nghiệp vụ nơi gọi ĐÃ đọc (cùng mốc tính <paramref name="to"/> và quét Tồn) — Checkin quá hạn của phòng-đơn khác tính theo mốc này,
    /// KHÔNG đọc đồng hồ lần hai (#116 W3 — review lần 6; nối tiếp decisions #109 W5).
    /// </summary>
    private async Task<string?> HolderOfRoomAsync(ReservationRoom room, Hotel hotel, DateTime to, DateTime businessNow, CancellationToken ct)
    {
        if (room.RoomId is not { } roomId
            || await _availability.FindConflictAsync(roomId, room.CheckInTime, to, room.Id, hotel.CleaningBufferMinutes, businessNow, ct) is not { } conflict)
            return null;
        return (await _reservations.FirstOrDefaultAsync(x => x.Id == conflict.ReservationId, cancellationToken: ct))?.BookingReference ?? string.Empty;
    }

    /// <summary>
    /// Giờ trả «hiệu lực» của phòng-đơn SAU khi hoàn tác Check-out (THÊM 2026-12-04 theo dev, decisions #107 mục 2): phòng-đơn quay lại Checkin ⇒ luật quá hạn mục 1 — giờ trả dự kiến &lt; giờ nghiệp vụ
    /// hiện tại ⇒ giữ tới 0:00 sau ngày hệ thống (nếu muộn hơn giờ trả + đệm), không thì giờ trả dự kiến (<see cref="ReservationStockTimeline.HeldUntil(DateTime, bool, DateTime, TimeSpan)"/>).
    /// Trả mốc KHÔNG gồm đệm (INV-15 / Tồn tự cộng đệm CF-17). Thuần.
    /// </summary>
    private static DateTime UndoCheckOutHeldTo(DateTime plannedOut, DateTime businessNow, Hotel hotel)
    {
        var buffer = ReservationStockSettings.Of(hotel).Buffer;
        return ReservationStockTimeline.HeldUntil(plannedOut, true, businessNow, buffer) - buffer;
    }

    /// <summary>
    /// Ngày trả dự kiến có sau hoàn tác Check-out (dev chốt 2026-12-11 — thay phần «không khôi phục» của R-06-14-11 / decisions #40): lần trả sớm / ra trong ngày đã rút ngày trả và bỏ đêm
    /// ⇒ lấy lại đúng các đêm lần đó bỏ (dòng giá «không hiệu lực + Checkout» từ ngày trả hiện tại), ngày trả = đêm cuối + 1, giữ giờ trả; vẫn không sau giờ nhận ⇒ ngày nhận + 1 theo
    /// giờ trả chuẩn. Chỉ đọc.
    /// </summary>
    private async Task<(DateTime CheckOutTime, HashSet<int> CutRowIds, List<DateTime> CutNights)> UndoCheckOutPlanAsync(ReservationRoom room, Hotel hotel, CancellationToken ct)
    {
        var from = room.CheckOutTime.Date;
        var cut = (await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && !x.IsEffective && x.Status == EReservationRoomStatus.Checkout, ct))
            .Where(x => x.Date.Date >= from).OrderBy(x => x.Date).ToList();
        var restored = cut.Count > 0 ? ReservationEditRules.WithDate(room.CheckOutTime, cut[^1].Date.Date.AddDays(1)) : room.CheckOutTime;
        if (restored <= room.CheckInTime)
            restored = room.CheckInTime.Date.AddDays(1).Add((room.StdCheckOutTime ?? FolioRules.ParseTime(hotel.SettingCheckOutTime, new TimeOnly(12, 0))).ToTimeSpan());
        return (restored, cut.Select(x => x.Id).ToHashSet(), cut.Select(x => x.Date.Date).ToList());
    }

    /// <summary>
    /// Điều kiện (5) của hoàn tác Check-out — THÊM 2026-12-04 theo dev (decisions #107 mục 3; cùng luật «không cho đặt vượt» #95 / Tồn theo khoảng #104): phòng-đơn quay lại Checkin CHIẾM lại
    /// [giờ nhận, <paramref name="to"/> + đệm) của loại ⇒ kiểm Tồn THẬT (dưới applock tồn của lệnh); thuê giờ ⇒ không kiểm (#95.1). Loại = loại của PHÒNG THẬT (Tồn đếm phòng-đơn đã xếp theo loại
    /// phòng — R-06-03-15), không có phòng ⇒ loại đã đặt. Chính phòng-đơn đang Checkout nên KHÔNG nằm trong tập đã giữ (không đếm hai lần). Trả mục thiếu (không field) hoặc null. Chỉ đọc.
    /// <paramref name="businessNow"/> = giờ nghiệp vụ nơi gọi ĐÃ đọc để tính <paramref name="to"/> — quét Tồn dùng CÙNG mốc, không đọc đồng hồ lần hai (decisions #109 W5).
    /// </summary>
    private async Task<ReservationStockShortageDTO?> UndoCheckOutStockAsync(ReservationRoom room, Room? physical, Hotel hotel, DateTime plannedOut, DateTime to, DateTime businessNow, CancellationToken ct)
    {
        var settings = ReservationStockSettings.Of(hotel);
        var spans = StockSpans(room.RentalType, room.CheckInTime, to, settings);
        if (spans.Count == 0)
            return null;
        var typeId = physical?.RoomTypeId ?? room.RoomTypeId;
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == typeId, cancellationToken: ct);
        var shownTo = to > plannedOut ? (to + settings.Buffer).Date : plannedOut;   // quá hạn ⇒ «đến» ngày sau ngày hệ thống (giữ đêm ngày hệ thống)
        return await StockCheckAsync(typeId, type?.Name, spans, room.CheckInTime, shownTo, null, settings, businessNow, ct);
    }

    /// <summary>
    /// Điều kiện (5) của hoàn tác Huỷ / NoShow — ĐỔI 2026-12-04 theo dev (decisions #95, thay R-06-15-8 phần CF-16 / cảnh báo): phòng-đơn quay lại Booked GIỮ thêm một phòng của loại ở mọi đêm của nó ⇒ Tồn THẬT
    /// LUÔN kiểm (có hay chưa phòng — [AI-PROPOSED]: phòng trống vật lý chưa chắc còn Tồn; phòng bị giữ thì bỏ gán và vẫn chiếm Tồn), thiếu ⇒ chặn <c>HET_PHONG</c>;
    /// đủ mà có phòng đã bị phòng-đơn khác giữ ⇒ cảnh báo bỏ gán phòng (R-06-15-12). Trả (mục thiếu, câu cảnh báo).
    /// </summary>
    /// <remarks>#116 W3: <paramref name="businessNow"/> = giờ nghiệp vụ nơi gọi đã đọc MỘT lần — dùng chung cho quét Tồn và INV-15.</remarks>
    private async Task<(ReservationStockShortageDTO? Shortage, string? Warning)> UndoCancelRoomCheckAsync(ReservationRoom room, Hotel hotel, string? roomCode, DateTime businessNow, CancellationToken ct)
    {
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct);
        var settings = ReservationStockSettings.Of(hotel);   // Tồn theo khoảng thời gian (decisions #104)
        if (await StockCheckAsync(room.RoomTypeId, type?.Name, StockSpans(room.RentalType, room.CheckInTime, room.CheckOutTime, settings), room.CheckInTime, room.CheckOutTime, null, settings, businessNow, ct) is { } shortage)   // thuê giờ ⇒ không kiểm (#95.1); phòng bị giữ vẫn bỏ gán (INV-15)
            return (shortage, null);
        if (room.RoomId is not null)
            return await HolderOfRoomAsync(room, hotel, room.CheckOutTime, businessNow, ct) is { } holder ? (null, ReservationUndoRules.MsgRoomReleased(roomCode, holder)) : (null, null);
        return (null, null);
    }

    /// <summary>Đồng bộ <c>ReservationRoomPrice.Status</c> theo phòng-đơn; <paramref name="releaseFrom"/> có giá trị ⇒ dòng HIỆU LỰC có <c>Date</c> ≥ ngày đó đặt <c>RoomId</c> trống. KHÔNG đổi giá / <c>IsEffective</c>, không xoá dòng.</summary>
    private async Task SyncPriceStatusAsync(int reservationRoomId, EReservationRoomStatus status, DateTime? releaseFrom, CancellationToken ct, IReadOnlySet<int>? restoreIds = null)
    {
        var rows = await _prices.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct);
        foreach (var row in rows)
        {
            row.Status = status;
            if (restoreIds?.Contains(row.Id) == true)
                row.IsEffective = true;
            if (releaseFrom is { } from && row.IsEffective && row.Date.Date >= from)
                row.RoomId = null;
            _prices.Update(row);
        }

        if (rows.Count > 0)
            await _prices.SaveChangesAsync(ct);
    }

    private static string UndoDay(DateOnly? value) => value?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string UndoStamp(DateTime? value) => value?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
}
