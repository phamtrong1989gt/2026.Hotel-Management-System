using App.Modules.PMS.Persistence.HotelScope;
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

/// <summary>Check-out — K07 <c>CheckOut</c> (F-06-07, TX-04) và dữ liệu hộp Check-out. Tiền / bill CHỈ qua Folio (<see cref="IFolioCheckoutGate"/>, <see cref="IFolioBalanceView"/>) — A-113 mục 2.</summary>
public partial class ReservationService
{
    /// <summary>Mã vướng «về muộn chưa có phụ phí» của GATE-03 (R-06-07-14) — chép từ hằng riêng của <c>FolioCheckoutGate</c>; kiểm thử chống lệch đọc hằng đó.</summary>
    private const string FolioLateFeeCode = "THIEU_PHU_PHI_EAL_OUT";

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-07-4…6, -20, -26, -30: câu xác nhận, giờ rời mặc định (giờ máy chủ, hoặc giờ ra đã dùng của tiền giờ / phụ phí), rời sớm, công tắc 0 đêm, bill còn số dư của Folio phòng-đơn (VW-22), vướng GATE-03 (chỉ đọc). Không ghi.</remarks>
    public async Task<APIResponse<ReservationCheckOutPrecheckDTO>> GetCheckOutPrecheck(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationCheckOutPrecheckDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (room.Status != EReservationRoomStatus.Checkin)
                return APIResponseWith<ReservationCheckOutPrecheckDTO>.WithMessage(false, ReservationRules.MsgStateChanged);
            var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct))!;
            var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
            var now = AppClock.Now;
            var dto = new ReservationCheckOutPrecheckDTO
            {
                ReservationRoomId = room.Id, ReservationId = reservation.Id, BookingReference = reservation.BookingReference, ExpectedRoomId = room.RoomId, RoomCode = physical?.Code,
                RentalType = room.RentalType, CheckInTime = room.CheckInTime, CheckOutTime = room.CheckOutTime, DefaultCheckOutTime = now,   // [giờ-thật] chưa có ngày hệ thống ⇒ giờ máy chủ (hộp bị chặn NO_SYSTEM_DATE); có ⇒ ghi đè ngay dưới
            };
            if (await _timeSystem.GetAsync(ct) is not { } system)
            {
                dto.BlockCode = ReservationRules.CodeNoSystemDate;
                dto.BlockMessage = ReservationRules.MsgNoSystemDate;
                return APIResponseWith<ReservationCheckOutPrecheckDTO>.StatusOk(dto);
            }

            dto.SystemDate = system.Date;
            dto.TimeMarks = ReservationActualTimeRules.Marks(now, system.Date);   // A-233: chặn trên / giờ hiện tại của hộp
            dto.DefaultCheckOutTime = NotBefore(ReservationActualTimeRules.ActualStamp(now, system.Date), room.ActualCheckInTime);   // ĐỔI 2026-12-04 theo dev (#102 mục 4): NGÀY HỆ THỐNG + giờ hiện tại (không trước giờ nhận thực tế)
            if (room.CheckOutTime.Date < system.Date.Date)
            {
                dto.BlockCode = ReservationEditRules.CodeReturnDatePast;
                dto.BlockMessage = ReturnDatePastMessage(room, system.Date);
                return APIResponseWith<ReservationCheckOutPrecheckDTO>.StatusOk(dto);
            }

            var plan = ReservationEditRules.PlanCheckout(room.RentalType, room.CheckInTime, room.CheckOutTime, system.Date, false)!;
            dto.IsEarlyDeparture = plan.IsEarly;
            dto.EarlyCheckOutDate = plan.IsEarly ? plan.CheckoutDate : null;
            dto.EarlyCutNights = plan.CutNights.Count;
            dto.CanSameDayCheckout = room.RentalType == ERentalType.Day && room.CheckInTime.Date == system.Date.Date;
            var facts = await _folioBalance.GetRoomFactsAsync(room.Id, plan.CheckoutDate, false, ct);
            // dev 2026-12-03 (review vệ tinh A — G5): ngữ cảnh tiền phòng cho khối tiền của hộp (chỉ đọc; máy chủ vẫn kiểm GATE-03 dưới khoá khi lưu).
            dto.RoomTypeName = (await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct))?.Name;
            var hotel = await CurrentHotelAsync(ct);
            dto.CheckOutTimeStandard = room.StdCheckOutTime?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? hotel?.SettingCheckOutTime;
            dto.MinutesBlock = hotel?.MinutesBlock ?? 0;
            if (facts is not null)
            {
                dto.RoomFeeEnough = facts.RoomFeeEnough;
                dto.ChargedNightCount = facts.ChargedNights?.Count ?? 0;
                dto.MissingNights = facts.MissingNights.ToList();
                dto.RoomHourTotal = facts.HasRoomHour || facts.RoomHourTotal != 0 ? facts.RoomHourTotal : null;
            }

            if (ReservationActualTimeRules.LocksCheckOut(facts))
            {
                dto.ActualTimeLocked = true;
                dto.DefaultCheckOutTime = facts.ChargedToTime ?? NotBefore(ReservationActualTimeRules.ActualStamp(now, system.Date), room.ActualCheckInTime);
            }

            var (bills, billError) = await BillsAsync(reservation.Id, [room.Id], ct);
            if (billError is not null)
            {
                dto.BlockCode = ReservationEditRules.CodeBillsUnavailable;
                dto.BlockMessage = billError;
                return APIResponseWith<ReservationCheckOutPrecheckDTO>.StatusOk(dto);
            }

            dto.Bills = await BillRowsAsync(bills, ct);
            var issues = await _folioGate.CheckCheckoutAsync(new FolioCheckoutGateRequest(reservation.Id, room.Id, plan.CheckoutDate, false, dto.DefaultCheckOutTime, system.Date), ct);
            dto.Blocks = issues.Where(x => x.Level == FolioGateLevel.Block).Select(IssueText).ToList();
            dto.Warnings = issues.Where(x => x.Level == FolioGateLevel.Warn).Select(IssueText).ToList();
            dto.LateFeeWarning = issues.Where(x => x.Level == FolioGateLevel.Warn && x.Code == FolioLateFeeCode).Select(IssueText).FirstOrDefault();
            return APIResponseWith<ReservationCheckOutPrecheckDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationCheckOutPrecheckDTO>(ex); }
    }

    private static string ReturnDatePastMessage(ReservationRoom room, DateTime systemDate)
        => $"Ngày trả {ReservationRules.ShowDate(room.CheckOutTime)} nhỏ hơn ngày hệ thống {ReservationRules.ShowDate(systemDate)}. Sửa ngày trả bằng Sửa đơn rồi Check-out lại.";

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K07 (R-06-07-1…40): quyền ShortenStay (rời sớm / Ra trong ngày nhận phòng) do controller kiểm bằng <c>PermissionFilter.Holds</c> rồi truyền cờ; lý do cắt khoảng trắng, ≤ 500.
    /// Mã EditActualCheckOut BỎ theo dev 2026-12-04 (decisions #101 / #102 mục 6): máy chủ KHÔNG đọc nữa; dòng SSO giữ để quản trị tự thu hồi (backlog).
    /// TX-04 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> (<c>ERR-DAY</c>) → khoá độc quyền <c>Room</c> → <c>Reservation</c> → <c>ReservationRoom</c> → <c>ExpectedStatus</c> 3 + <c>ExpectedRoomId</c> (<c>ERR-STATE</c>)
    /// → ngày trả &lt; ngày hệ thống ⇒ <c>RETURN_DATE_PAST</c> → <c>CheckoutDate</c> / <c>SameDayCheckout</c> (R-06-07-30) → rời sớm thiếu lý do ⇒ <c>DEPARTURE_CHANGED</c> → đêm cắt đã có tiền phòng ⇒ <c>NIGHT_HAS_CHARGE</c>
    /// → GATE-03 qua <see cref="IFolioCheckoutGate"/> (vướng Chặn ⇒ dừng, giữ nguyên thông điệp của Folio) }.
    /// [Side-effect] <c>Status</c> 4, <c>ActualCheckOutTime</c>, <c>StatusDateSystem</c>, <c>PrevStatusDateSystem</c>, <c>PrevHousekeepingStatus</c>, <c>StatusChangedAt</c>, <c>UpdatedDate/User</c> (+ phần ngày <c>CheckOutTime</c> khi cắt);
    /// dòng giá <c>Status</c> 4, đêm cắt <c>IsEffective</c> false; <c>Reservation.Status</c>; nhật ký <c>CheckOut</c>; EV-08. KHÔNG ghi <c>Transaction</c>, KHÔNG ghi <c>Room.HousekeepingStatus</c>.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> CheckOut(CheckOutCommand model, bool canShortenStay, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCheckOutAsync(requestId, model, canShortenStay, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunCheckOutAsync(string requestId, CheckOutCommand model, bool canShortenStay, TimeSpan timeout, CancellationToken ct)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (ReservationEditRules.CheckReason(model.EarlyDepartureReason, false, out var earlyReason) is { } earlyTooLong)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.EarlyDepartureReason), earlyTooLong);
        var actualEdited = model.ActualCheckOutTime is not null;
        // dev chốt 2026-12-04 (decisions #101): lý do sửa giờ TUỲ CHỌN (≤ 500), không cần mã EditActualCheckOut — giới hạn giờ giữ nguyên (ReservationActualTimeRules.CheckOutIssue).
        if (ReservationEditRules.CheckReason(model.ActualCheckOutChangeReason, false, out var actualReason) is { } actualReasonError)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ActualCheckOutChangeReason), actualReasonError);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        await _rowLock.LockRoomsAsync(new[] { before.RoomId ?? 0, model.ExpectedRoomId ?? 0 }.Where(x => x > 0).Distinct().ToList(), RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        if (room.Status != EReservationRoomStatus.Checkin || model.ExpectedStatus != EReservationRoomStatus.Checkin || model.ExpectedRoomId != room.RoomId)
            return State<ReservationRoomSaveResultDTO>();
        if (room.CheckOutTime.Date < systemDate.Date)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReturnDatePast, ReturnDatePastMessage(room, systemDate));

        var plan = ReservationEditRules.PlanCheckout(room.RentalType, room.CheckInTime, room.CheckOutTime, systemDate, model.SameDayCheckout);
        if (plan is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeErrState, "Chỉ bật Ra trong ngày nhận phòng cho phòng thuê ngày có ngày hệ thống bằng ngày nhận");
        if (plan.IsEarly || plan.SameDay)
        {
            if (!canShortenStay)
                return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeShortenForbidden, ReservationEditRules.MsgShortenForbiddenCheckout);
            if (earlyReason is null)
                return plan.IsEarly
                    ? Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeDepartureChanged, $"Ngày trả đã đổi thành {ReservationRules.ShowDate(room.CheckOutTime)}, cần xác nhận rời sớm")
                    : Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);
        }

        var now = AppClock.Now;   // giờ THẬT — chỉ cho StatusChangedAt / UpdatedDate / nhật ký (lessons #34)
        var defaultStamp = NotBefore(ReservationActualTimeRules.ActualStamp(now, systemDate), room.ActualCheckInTime);   // ĐỔI 2026-12-04 theo dev (#102 mục 4): NGÀY HỆ THỐNG + giờ hiện tại (không trước giờ nhận)
        var facts = await _folioBalance.GetRoomFactsAsync(room.Id, plan.CheckoutDate, plan.SameDay, ct);
        DateTime actual;
        if (actualEdited)
        {
            if (ReservationActualTimeRules.LocksCheckOut(facts))
                return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeActualTimeInvalid, ReservationEditRules.MsgActualLocked);
            actual = ReservationActualTimeRules.Minute(model.ActualCheckOutTime!.Value);
            if (ReservationActualTimeRules.CheckOutIssue(actual, now, systemDate, room.ActualCheckInTime) is { } actualIssue)
                return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ActualCheckOutTime), actualIssue);   // lỗi đúng ô (trước: mã ACTUAL_TIME_INVALID không gắn ô)
        }
        else
            actual = ReservationActualTimeRules.LocksCheckOut(facts) && facts.ChargedToTime is { } charged ? charged : defaultStamp;   // R-06-07-6; không gửi giờ ⇒ ngày hệ thống + giờ hiện tại (#102), không trước giờ nhận

        if (plan.CutNights.Count > 0 && await FirstChargedNightAsync(room, plan.CutNights, systemDate, ct) is { } chargedNight)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeNightHasCharge, ReservationEditRules.MsgNightHasCharge(chargedNight));

        // ── GATE-03 (Folio, chỉ đọc, TRONG TX-04): vướng Chặn ⇒ dừng; Cảnh báo ⇒ kèm kết quả ──
        var issues = await _folioGate.CheckCheckoutAsync(new FolioCheckoutGateRequest(reservation.Id, room.Id, plan.CheckoutDate, plan.SameDay, actual, systemDate), ct);
        var blocks = issues.Where(x => x.Level == FolioGateLevel.Block).ToList();
        if (blocks.Count > 0)
            return Stop<ReservationRoomSaveResultDTO>(blocks[0].Code, string.Join(Environment.NewLine, blocks.Select(IssueText)));

        // ── Ghi (TX-04) ──
        var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
        var oldOut = room.CheckOutTime;
        var shortened = plan.IsEarly || plan.SameDay;
        // Nhật ký MỖI trường đổi một dòng (R-06-07-38, review #28 đợt 2) — ghi TRƯỚC khi lưu.
        string Stamp(DateTime? value) => value?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
        string Day(DateOnly? value) => value?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
        var head = $"CheckOut: phòng {physical?.Code} {PmsText.RoomMark(room.Id)} của đơn {reservation.BookingReference}";
        var newStatusDate = DateOnly.FromDateTime(systemDate);
        var priceRows = await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id, ct);
        var cutRows = priceRows.Where(x => x.IsEffective && plan.CutNights.Contains(x.Date.Date)).OrderBy(x => x.Date).ToList();
        var lines = new List<string>
        {
            $"{head}: Trạng thái: {EReservationRoomStatus.Checkin.ToDisplayName()} → {EReservationRoomStatus.Checkout.ToDisplayName()}",
            $"{head}: Giờ rời thực tế: {ChangeLogText.Quote(Stamp(room.ActualCheckOutTime))} → {ChangeLogText.Quote(Stamp(actual))}"
                + (actualEdited ? $", giờ trả thực tế {ReservationActualTimeRules.LogText(actual, defaultStamp, now)}" + (actualReason is null ? string.Empty : $", lý do {ChangeLogText.Quote(actualReason, ReservationEditRules.ReasonMaxLength)}") : string.Empty),
            $"{head}: Ngày hệ thống của trạng thái: {ChangeLogText.Quote(Day(room.StatusDateSystem))} → {ChangeLogText.Quote(Day(newStatusDate))}",
            $"{head}: Ngày trạng thái trước: {ChangeLogText.Quote(Day(room.PrevStatusDateSystem))} → {ChangeLogText.Quote(Day(room.StatusDateSystem))}",
            $"{head}: Giờ đổi trạng thái: {ChangeLogText.Quote(Stamp(room.StatusChangedAt))} → {ChangeLogText.Quote(Stamp(now))}",
        };
        if (shortened)
            lines.Add($"{head}: Giờ trả: {ChangeLogText.Quote(ReservationRules.ShowDate(oldOut))} → {ChangeLogText.Quote(ReservationRules.ShowDate(plan.CheckoutDate))}, bỏ {plan.CutNights.Count} đêm"
                + (plan.SameDay ? " (Ra trong ngày nhận phòng)" : " (rời sớm)") + $", lý do {ChangeLogText.Quote(earlyReason, ReservationEditRules.ReasonMaxLength)}");
        foreach (var cutRow in cutRows)
            lines.Add($"{head}: giá đêm {ReservationRules.ShowDate(cutRow.Date)}: Hiệu lực: Có → Không");
        foreach (var line in lines)
            await LogAsync(reservation.Id, line);

        room.Status = EReservationRoomStatus.Checkout;
        room.ActualCheckOutTime = actual;
        room.PrevStatusDateSystem = room.StatusDateSystem;
        room.StatusDateSystem = newStatusDate;
        room.PrevHousekeepingStatus = physical?.HousekeepingStatus;   // ghi TRƯỚC khi EV-08 đặt Dirty (R-06-07-19, A-81)
        room.StatusChangedAt = now;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        if (shortened)
            room.CheckOutTime = ReservationEditRules.WithDate(oldOut, plan.CheckoutDate);
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);

        // Đêm đã bỏ từ TRƯỚC (đổi ngày trả) giữ nguyên Status: «bỏ + Checkout» = đúng các đêm do lần trả này cắt, hoàn tác Check-out khôi phục theo dấu đó.
        foreach (var row in priceRows.Where(x => x.IsEffective))
        {
            row.Status = EReservationRoomStatus.Checkout;
            if (plan.CutNights.Contains(row.Date.Date))
                row.IsEffective = false;   // KHÔNG xoá dòng (R-06-07-22, -27)
            _prices.Update(row);
        }

        await _prices.SaveChangesAsync(ct);
        await RederiveReservationAsync(reservation, "CheckOut", ct);
        await _events.PublishAsync(new ReservationRoomCheckedOutEvent(reservation.HotelId, reservation.Id, room.Id, room.RoomId ?? 0, systemDate, actual, room.PrevHousekeepingStatus) { CheckedOutAt = now }, ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate };
        result.Warnings = issues.Where(x => x.Level == FolioGateLevel.Warn).Select(IssueText).ToList();
        if (plan.SameDay)
            result.Warnings.Add("Ra trong ngày nhận phòng: hệ thống không tự tính tiền phòng, hãy ghi khoản phí trong ngày bằng dịch vụ ở Folio nếu có thu.");
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);   // cảnh báo gắn TRƯỚC khi lưu ⇒ gửi lại (ERR-DUP) vẫn thấy (A-146)
        return Done(result);
    }

    /// <summary>Tính lại <c>Reservation.Status</c> theo BR-M06-004 sau khi đổi trạng thái một phòng-đơn; đổi ⇒ ghi <c>UpdatedDate/User</c> + một dòng nhật ký.</summary>
    private async Task RederiveReservationAsync(Reservation reservation, string action, CancellationToken ct)
    {
        var siblings = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        var derived = DeriveStatus(siblings.Select(x => x.Status).ToList());
        if (derived == reservation.Status)
            return;
        await LogAsync(reservation.Id, $"{action}: đơn {reservation.BookingReference}: Trạng thái: {reservation.Status.ToDisplayName()} → {derived.ToDisplayName()}");
        reservation.Status = derived;
        reservation.UpdatedDate = AppClock.Now;
        reservation.UpdatedUser = _currentUser.UserId;
        _reservations.Update(reservation);
        await _reservations.SaveChangesAsync(ct);
    }
}
