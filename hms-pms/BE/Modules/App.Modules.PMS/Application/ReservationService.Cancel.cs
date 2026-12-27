using System.Globalization;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Huỷ — K08 <c>Cancel</c> và NoShow — K09 <c>NoShow</c> MỘT phòng-đơn (F-06-08, TX-06); ghi phí huỷ qua Folio (<see cref="IFolioCancelFeePoster"/>, TX-05 riêng).</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-06-08-5, -6, -9, -12, -14, -22, -28, -29: bill còn số dư của Folio phòng-đơn và sổ quỹ chung (VW-22), bill đích mặc định + phí gợi ý, đã gán <c>CANCEL_FEE</c>, đơn tạm giữ / người tạo, lý do bắt buộc, NoShow được hay chưa, vướng GATE-04. Không ghi.</remarks>
    public async Task<APIResponse<ReservationCancelPrecheckDTO>> GetCancelPrecheck(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(reservationRoomId, true, ct);
            if (room is null)
                return APIResponseWith<ReservationCancelPrecheckDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (room.Status != EReservationRoomStatus.Booked)
                return APIResponseWith<ReservationCancelPrecheckDTO>.WithMessage(false, ReservationRules.MsgStateChanged);
            var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct))!;
            var physical = room.RoomId is { } roomId ? await _rooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct) : null;
            var dto = new ReservationCancelPrecheckDTO
            {
                ReservationRoomId = room.Id, ReservationId = reservation.Id, BookingReference = reservation.BookingReference, RoomCode = physical?.Code, CheckInTime = room.CheckInTime,
                IsHold = reservation.IsHold, IsCreator = reservation.CreatedUser == _currentUser.UserId, ReasonRequired = room.CheckInUndoCount > 0,
                HasCancelFeeBinding = await _bindings.AnyAsync(x => x.BindingCode == HotelServiceBindingCodes.CancelFee, ct),
            };
            if (await _timeSystem.GetAsync(ct) is not { } system)
            {
                dto.BlockCode = ReservationRules.CodeNoSystemDate;
                dto.BlockMessage = ReservationRules.MsgNoSystemDate;
                return APIResponseWith<ReservationCancelPrecheckDTO>.StatusOk(dto);
            }

            dto.SystemDate = system.Date;
            dto.NoShowAllowed = system.Date.Date >= room.CheckInTime.Date;
            var (bills, billError) = await BillsAsync(reservation.Id, [room.Id, null], ct);
            if (billError is not null)
            {
                dto.BlockCode = ReservationEditRules.CodeBillsUnavailable;
                dto.BlockMessage = billError;
                return APIResponseWith<ReservationCancelPrecheckDTO>.StatusOk(dto);
            }

            dto.Bills = await BillRowsAsync(bills, ct);
            var (folio, page) = ReservationEditRules.DefaultFeeTarget(bills, room.Id);
            dto.DefaultFolioReservationRoomId = folio;
            dto.DefaultPage = page;
            dto.SuggestedFee = ReservationEditRules.SuggestedFee(bills.FirstOrDefault(x => x.FolioReservationRoomId == folio && x.Page == page)?.Balance ?? 0);
            var issues = await _folioGate.CheckCancelAsync(new FolioCancelGateRequest(reservation.Id, [room.Id]), ct);
            dto.Blocks = issues.Where(x => x.Level == FolioGateLevel.Block).Select(IssueText).ToList();
            return APIResponseWith<ReservationCancelPrecheckDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationCancelPrecheckDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K08 (R-06-08-1…22, -29): TX-06 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> (<c>ERR-DAY</c>) → khoá độc quyền <c>Room</c> (khi có) → <c>Reservation</c> → <c>ReservationRoom</c> → <c>ExpectedStatus</c> 1 (<c>ERR-STATE</c>)
    /// → đơn tạm giữ của người khác cần quyền CancelHoldAny (controller kiểm bằng <c>PermissionFilter.Holds</c>) + lý do, thiếu ⇒ <c>CHI_NGUOI_TAO_HUY</c> → lý do bắt buộc khi <c>CheckInUndoCount</c> &gt; 0 → GATE-04 qua <see cref="IFolioCheckoutGate"/> (<c>SO_DU_BILL</c>, DC-16) }.
    /// [Side-effect] <c>Status</c> 2, <c>StatusDateSystem</c>, <c>PrevStatusDateSystem</c>, <c>StatusChangedAt</c>, <c>UpdatedDate/User</c>; dòng giá <c>Status</c> 2; <c>Reservation.Status</c>; nhật ký <c>Cancel</c>; EV-09. KHÔNG ghi tiền, KHÔNG xoá dòng.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> Cancel(CancelReservationRoomCommand model, bool canCancelHoldAny, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCloseRoomAsync(requestId, model, EReservationRoomStatus.Cancel, canCancelHoldAny, timeout, ct), null, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K09 (R-06-08-1, -6, -16…22): như Cancel, thêm: ngày hệ thống nhỏ hơn ngày nhận ⇒ <c>CHUA_DEN_NGAY</c>; KHÔNG áp giới hạn người tạo của đơn tạm giữ (R-06-08-29).
    /// [Side-effect] <c>Status</c> 0, dòng giá <c>Status</c> 0; nhật ký <c>NoShow</c>; EV-09 loại NoShow.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> NoShow(CancelReservationRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunCloseRoomAsync(requestId, model, EReservationRoomStatus.NoShow, false, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunCloseRoomAsync(string requestId, CancelReservationRoomCommand model, EReservationRoomStatus target, bool canCancelHoldAny, TimeSpan timeout, CancellationToken ct)
    {
        var action = target == EReservationRoomStatus.Cancel ? "Cancel" : "NoShow";
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (ReservationEditRules.CheckReason(model.Reason, false, out var reason) is { } tooLong)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.Reason), tooLong);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (before.RoomId is { } lockRoom)
            await _rowLock.LockRoomsAsync([lockRoom], RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        if (room.Status != EReservationRoomStatus.Booked || model.ExpectedStatus != EReservationRoomStatus.Booked)
            return State<ReservationRoomSaveResultDTO>();
        if (target == EReservationRoomStatus.NoShow && systemDate.Date < room.CheckInTime.Date)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeNotYetArrival, $"{ReservationEditRules.MsgNotYetArrival} ({(await PmsRoomLabels.LoadAsync([room], _rooms, _roomTypes, ct)).Room(room.Id)}, ngày nhận {ReservationRules.ShowDate(room.CheckInTime)})");
        var otherCreator = target == EReservationRoomStatus.Cancel && reservation.IsHold && reservation.CreatedUser != _currentUser.UserId;
        if (otherCreator && !canCancelHoldAny)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeOnlyCreator, ReservationEditRules.MsgOnlyCreator);
        if ((otherCreator || room.CheckInUndoCount > 0) && reason is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, ReservationEditRules.MsgReasonRequired);

        // ── GATE-04 (Folio, chỉ đọc, TRONG TX-06): mọi bill của Folio phòng-đơn = 0; phòng cuối ⇒ DC-16 ──
        var issues = await _folioGate.CheckCancelAsync(new FolioCancelGateRequest(reservation.Id, [room.Id]), ct);
        var blocks = issues.Where(x => x.Level == FolioGateLevel.Block).ToList();
        if (blocks.Count > 0)
            return Stop<ReservationRoomSaveResultDTO>(blocks[0].Code, string.Join(Environment.NewLine, blocks.Select(IssueText)));

        // ── Ghi (TX-06) ──
        var now = AppClock.Now;
        // Nhật ký MỖI trường đổi một dòng (R-06-08-21 / R-06-07-38, review #28 đợt 2) — ghi TRƯỚC khi lưu.
        var head = $"{action}: {await RoomNameAsync(room, ct)} của đơn {reservation.BookingReference}";
        var newStatusDate = DateOnly.FromDateTime(systemDate);
        string Day(DateOnly? value) => value?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
        string Stamp(DateTime? value) => value?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
        await LogAsync(reservation.Id, $"{head}: Trạng thái: {EReservationRoomStatus.Booked.ToDisplayName()} → {target.ToDisplayName()}"
            + (reason is not null ? $", lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}" : string.Empty)
            + (otherCreator ? " (huỷ đơn tạm giữ do người khác tạo)" : string.Empty));
        await LogAsync(reservation.Id, $"{head}: Ngày hệ thống của trạng thái: {ChangeLogText.Quote(Day(room.StatusDateSystem))} → {ChangeLogText.Quote(Day(newStatusDate))}");
        await LogAsync(reservation.Id, $"{head}: Ngày trạng thái trước: {ChangeLogText.Quote(Day(room.PrevStatusDateSystem))} → {ChangeLogText.Quote(Day(room.StatusDateSystem))}");
        await LogAsync(reservation.Id, $"{head}: Giờ đổi trạng thái: {ChangeLogText.Quote(Stamp(room.StatusChangedAt))} → {ChangeLogText.Quote(Stamp(now))}");
        room.Status = target;
        room.PrevStatusDateSystem = room.StatusDateSystem;
        room.StatusDateSystem = newStatusDate;
        room.StatusChangedAt = now;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);

        var rows = await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id, ct);
        foreach (var row in rows)
        {
            row.Status = target;
            _prices.Update(row);
        }

        if (rows.Count > 0)
            await _prices.SaveChangesAsync(ct);
        await RederiveReservationAsync(reservation, action, ct);
        await _events.PublishAsync(new ReservationRoomCancelledEvent(reservation.HotelId, reservation.Id, room.Id, target, reason, requestId), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId, SystemDate = systemDate };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] M06-F08-CHARGE_CANCEL_FEE (R-06-08-10…14, -28): Reservation chỉ xác định đơn của phòng-đơn (trong khách sạn đang mở) rồi ỦY QUYỀN cho Folio qua <see cref="IFolioCancelFeePoster"/> — Folio kiểm phòng-đơn Booked,
    /// đơn không tạm giữ, dịch vụ gán <c>CANCEL_FEE</c>, số tiền, bill đích và ghi giao dịch trong TX-05 của chính nó (A-113 mục 4). <c>RequestId</c> RIÊNG, commit TRƯỚC lệnh Huỷ.
    /// [Side-effect] (do Folio) INSERT <c>Transaction</c> <c>CANCEL_FEE</c>, <c>adm.Log</c>, <c>CommandRequest</c>. Reservation KHÔNG ghi gì.
    /// </remarks>
    public async Task<APIResponse<FolioPostResultDTO>> ChargeCancelFee(ChargeCancelFeeCommand model, CancellationToken ct = default)
    {
        try
        {
            var room = await FindRoomAsync(model.ReservationRoomId, true, ct);
            if (room is null)
            {
                var missing = APIResponseWith<FolioPostResultDTO>.WithMessage(false, ReservationRules.MsgNotFound);
                missing.Data = new FolioPostResultDTO { ResultCode = "NOT_FOUND" };
                return missing;
            }

            return await _cancelFee.PostCancelFeeAsync(new FolioCancelFeeRequest(room.ReservationId, room.Id, model.FeeAmount, model.FolioReservationRoomId, model.Page, model.ExpectedDate, model.RequestId), ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioPostResultDTO>(ex); }
    }

    /// <inheritdoc />
    public Task<decimal> QuoteCancelFee(decimal fee, CancellationToken ct = default) => _cancelFee.QuoteCancelFeeTotalAsync(fee, ct);
}
