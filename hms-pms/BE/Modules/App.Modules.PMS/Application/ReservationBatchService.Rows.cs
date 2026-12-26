using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// GỌI ĐÚNG lệnh đơn lẻ đợt 1–2 cho MỘT dòng (A-137 mục 1; R-06-11-7, -26): Check-in TX-03 · Check-out TX-04 · Huỷ / NoShow TX-06 (+ phí huỷ CMD-02 commit riêng TRƯỚC) ·
/// Thêm phòng / Đổi ngày trả TX-01 · Xếp phòng TX-02 · gán khách TX-10. Mã chống lặp của lệnh con XÁC ĐỊNH theo (BatchId, ItemNo); phí huỷ theo (BatchId, phòng-đơn, FEE).
/// Mã / thông điệp từ chối là NGUYÊN VĂN của lệnh đơn lẻ (R-06-11-8). Sự kiện của dòng do chính lệnh đơn lẻ phát (EV-02 / 03 / 08 / 09 / 19 / 20 — R-06-11-33).
/// </summary>
public partial class ReservationBatchService
{
    /// <summary>
    /// Bước trước giao dịch của dòng: Huỷ / NoShow có phí &gt; 0 và chưa ghi ⇒ CMD-02 (Folio TX-05, commit riêng, RequestId xác định ⇒ Thử lại KHÔNG ghi lại phí) rồi lưu số phí vào dòng;
    /// Nhập khách ⇒ kiểm ô + CMD-04 <c>Apply</c> NGOÀI giao dịch của module (như F-06-09 AddNewGuest).
    /// </summary>
    private async Task<RowPrep> PrepareRowAsync(BatchOperation batch, BatchOperationItem item, EReservationBatchOperation type, ReservationBatchParams parameters,
        ReservationBatchPermissions permissions, ImportContext? import, CancellationToken ct)
    {
        if (type is EReservationBatchOperation.Cancel or EReservationBatchOperation.NoShow
            && parameters.Fees.TryGetValue((int)item.TargetId, out var fee) && fee > 0 && item.FeeAmount is null)
        {
            // [Guard] Phí > 0 cần quyền ChargeCancelFee của người ĐANG chạy (Tiếp tục / gửi lại không qua xem trước — OQ-M06-028, R-06-08-31).
            if (!permissions.Has("ChargeCancelFee"))
                return new RowPrep(new RowCall(false, ReservationBatchRules.CodeForbidden, ReservationBatchRules.MsgFeeForbidden));
            // Bill đích mặc định của phí huỷ theo F-06-08 (DC-17: bill của cọc, số dư nhỏ nhất) — đọc từ hàm xem trước CÓ SẴN, không tự chọn bill.
            var bill = await _single.GetCancelPrecheck((int)item.TargetId, ct);
            // Kiểm TRƯỚC khi ghi phí: phí commit riêng, không tự lùi khi lệnh huỷ bị từ chối (bill có thể đã đổi sau bước xem trước).
            if (bill.Data is { } precheck && await RefusedBeforeFeeAsync(type, (int)item.TargetId, precheck, fee, ct) is { } refused)
                return new RowPrep(refused);
            var posted = await _single.ChargeCancelFee(new ChargeCancelFeeCommand
            {
                ReservationRoomId = (int)item.TargetId, FeeAmount = fee, ExpectedDate = batch.ExpectedDate,
                FolioReservationRoomId = bill.Data?.DefaultFolioReservationRoomId, Page = bill.Data?.DefaultPage ?? 1,
                RequestId = ReservationBatchRules.FeeRequestId(batch.Id, (int)item.TargetId),
            }, ct);
            if (!posted.Status)
                return new RowPrep(new RowCall(false, posted.Data?.ResultCode is { Length: > 0 } code && code != CommandRequestGuard.CodeOk ? code : "FEE_ERROR", posted.Message));
            var saved = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (!await _claim.TryClaimBatchAsync(batch.Id, ct))
                    return false;
                await _items.ReloadEntityAsync(item, ct);
                item.FeeAmount = fee;   // R-06-11-17: phí đã ghi — ô Phí huỷ của dòng chỉ đọc từ đây
                _items.Update(item);
                await _items.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.ReadCommitted, ct);
            return saved ? new RowPrep() : new RowPrep(Elsewhere: true);
        }
        if (type == EReservationBatchOperation.ImportGuests)
            return await PrepareImportRowAsync(batch, item, parameters, import, ct);
        return new RowPrep();
    }

    /// <summary>
    /// Hàm làm gì: lệnh huỷ của dòng có chắc bị từ chối không (chưa đến ngày nhận khi NoShow; số dư cộng phí khác 0). Phòng đã có phí còn hiệu lực ⇒ bỏ qua: để lệnh ghi phí tự trả
    /// kết quả cũ (cùng mã) hoặc từ chối (R-06-11-16). Chỉ đọc.
    /// </summary>
    private async Task<RowCall?> RefusedBeforeFeeAsync(EReservationBatchOperation type, int roomId, ReservationCancelPrecheckDTO precheck, decimal fee, CancellationToken ct)
    {
        if (precheck.BlockCode is { } code)
            return new RowCall(false, code, precheck.BlockMessage);
        if (type == EReservationBatchOperation.NoShow && !precheck.NoShowAllowed)
            return new RowCall(false, ReservationBatchRules.CodeNotArrived, ReservationBatchRules.MsgNotArrived);
        var room = await _reservationRooms.FirstOrDefaultAsync(x => x.Id == roomId, cancellationToken: ct);
        if (room is null || (await _folioBalance.GetRoomFactsAsync(roomId, null, false, ct))?.CancelFeeTotal is not null)
            return null;
        var check = await CheckFeeCancelAsync(room, precheck, fee, ct);
        return check.Code is null ? null : new RowCall(false, check.Code, check.Message);
    }

    /// <summary>Gọi lệnh đơn lẻ của loại (trong giao dịch của dòng — giao dịch lồng của lệnh con NHẬP vào giao dịch này).</summary>
    private async Task<RowCall> ExecuteRowAsync(BatchOperation batch, BatchOperationItem item, EReservationBatchOperation type, ReservationBatchParams parameters,
        ReservationBatchPermissions permissions, RowPrep prep, CancellationToken ct)
    {
        var requestId = ReservationBatchRules.RowRequestId(batch.Id, item.ItemNo);
        var expectedDate = batch.ExpectedDate is { } day ? ReservationRules.FormatDate(day) : null;
        var rrId = (int)item.TargetId;
        var rr = rrId > 0 ? await _reservationRooms.FirstOrDefaultAsync(x => x.Id == rrId, asNoTracking: true, cancellationToken: ct) : null;
        if (type != EReservationBatchOperation.AddRooms && rr is null)
            return new RowCall(false, "NOT_FOUND", ReservationBatchRules.MsgNotFound);

        switch (type)
        {
            case EReservationBatchOperation.CheckIn:
            {
                var response = await _single.CheckIn(new CheckInCommand
                {
                    ReservationRoomId = rrId, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = rr!.RoomId, ExpectedDate = expectedDate,
                    AcknowledgedWarnings = parameters.AcknowledgedRooms.Contains(rrId), ActualCheckInTime = parameters.ActualCheckInTime, RequestId = requestId,
                }, ct);
                var call = Map(response);
                return call.Code == "CONFIRM_REQUIRED" ? call with { Code = ReservationBatchRules.CodeReconfirm, Message = ReservationBatchRules.MsgReconfirm + ": " + call.Message } : call;
            }
            case EReservationBatchOperation.CheckOut:
            {
                // SỬA 2026-12-04 (review độc lập, dev chốt phương án a — decisions #106 mục 2): phòng-đơn ĐÃ có tiền giờ / phụ phí về muộn (ReservationActualTimeRules.LocksCheckOut; dev 2026-12-13: phụ phí đến sớm không khoá)
                // KHÔNG nhận giờ chung của lô ⇒ không gửi giờ, máy chủ dùng giờ ra đã tính tiền (ChargedToTime) như lệnh đơn / hộp Check-out đơn (R-06-07-6). Quyết định LÚC CHẠY dòng
                // ⇒ Thử lại / Tiếp tục lô cũ (ParamsJson có giờ chung) cũng qua.
                var locked = ReservationActualTimeRules.LocksCheckOut(await _folioBalance.GetRoomFactsAsync(rrId, null, false, ct));
                return Map(await _single.CheckOut(new CheckOutCommand
                {
                    ReservationRoomId = rrId, ExpectedStatus = EReservationRoomStatus.Checkin, ExpectedRoomId = rr!.RoomId, ExpectedDate = expectedDate,
                    ActualCheckOutTime = locked ? null : parameters.ActualCheckOutTime, ActualCheckOutChangeReason = locked ? null : parameters.ActualCheckOutChangeReason,
                    EarlyDepartureReason = parameters.Reason, RequestId = requestId,
                }, permissions.Has("ShortenStay"), ct));
            }
            case EReservationBatchOperation.Cancel:
                return Map(await _single.Cancel(new CancelReservationRoomCommand
                {
                    ReservationRoomId = rrId, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = expectedDate, Reason = parameters.Reason, RequestId = requestId,
                }, permissions.Has("CancelHoldAny"), ct));
            case EReservationBatchOperation.NoShow:
                return Map(await _single.NoShow(new CancelReservationRoomCommand
                {
                    ReservationRoomId = rrId, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = expectedDate, Reason = parameters.Reason, RequestId = requestId,
                }, ct));
            case EReservationBatchOperation.AddRooms:
            {
                var index = item.ItemNo - 1;
                if (index < 0 || index >= parameters.AddRoomLines.Count)
                    return new RowCall(false, ReservationBatchRules.CodeRowError, ReservationBatchRules.MsgRowError);
                var line = parameters.AddRoomLines[index];
                var reservation = await FindReservationAsync(batch.ReservationId ?? 0, ct);
                if (reservation is null)
                    return new RowCall(false, "NOT_FOUND", ReservationBatchRules.MsgNotFound);
                var call = Map(await _single.AddRoom(new AddReservationRoomCommand
                {
                    ReservationId = reservation.Id, ExpectedStatus = reservation.Status, ExpectedUpdatedDate = reservation.UpdatedDate, ExpectedDate = expectedDate,
                    RoomTypeId = line.RoomTypeId, CheckInTime = line.CheckInTime, CheckOutTime = line.CheckOutTime, Adults = line.Adults, Childrens = line.Childrens, Babies = line.Babies,
                    IsBreakfast = line.IsBreakfast, RequestId = requestId,
                }, canSetManualPrice: false, ct));   // lô Thêm phòng không mang giá tay
                return call;
            }
            case EReservationBatchOperation.ChangeCheckOutDate:
            {
                var newDate = parameters.NewCheckOutDate!.Value.Date;
                return Map(await _single.EditRoom(new EditReservationRoomCommand
                {
                    ReservationRoomId = rrId, ExpectedStatus = rr!.Status, ExpectedUpdatedDate = rr.UpdatedDate, ExpectedDate = expectedDate,
                    CheckInTime = rr.CheckInTime, CheckOutTime = ReservationEditRules.WithDate(rr.CheckOutTime, newDate), RoomId = rr.RoomId, Adults = rr.Adults, Childrens = rr.Childrens, Babies = rr.Babies,
                    IsBreakfast = rr.IsBreakfast, Note = rr.Note, ShortenStayReason = parameters.Reason, RequestId = requestId,
                }, permissions.Has("ShortenStay"), ct));
            }
            case EReservationBatchOperation.AutoAssign:
            {
                if (await DayChangedAsync(batch, ct) is { } dayChanged)
                    return dayChanged;   // AssignRoom đơn lẻ không mang ExpectedDate ⇒ lô tự so ngày trong giao dịch của dòng (R-06-12-13)
                if (!parameters.Assignments.TryGetValue(rrId, out var roomId))
                    return new RowCall(false, ReservationBatchRules.CodeRowError, ReservationBatchRules.MsgRowError);
                return Map(await _single.AssignRoom(new AssignRoomCommand
                {
                    ReservationRoomId = rrId, RoomId = roomId, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedRoomId = null, RequestId = requestId,
                }, ct));
            }
            default:
            {
                if (await DayChangedAsync(batch, ct) is { } dayChanged)
                    return dayChanged;   // AddGuest đơn lẻ không mang ExpectedDate (R-06-13-24)
                if (prep.CustomerId is not { } customerId)
                    return new RowCall(false, ReservationBatchRules.CodeRowError, ReservationBatchRules.MsgRowError);
                var expected = parameters.ExpectedStatuses.TryGetValue(rrId, out var status) ? status : rr!.Status;
                var call = Map(await _single.AddGuest(new AddGuestCommand
                {
                    ReservationRoomId = rrId, CustomerId = customerId, CheckInTime = ReservationBatchRules.ParseTime(prep.Line?.CheckInTime), ExpectedStatus = expected, RequestId = requestId,
                }, ct)) with { CustomerId = customerId };
                return call.Code == ReservationBatchRules.CodeAlreadyInRoom ? call with { Skip = true } : call;   // khách đã ở chính phòng-đơn ⇒ Bỏ qua (R-06-13-13)
            }
        }
    }

    /// <summary>So ngày hệ thống (VW-01) với <c>ExpectedDate</c> của lô cho lệnh đơn lẻ không mang ngày.</summary>
    private async Task<RowCall?> DayChangedAsync(BatchOperation batch, CancellationToken ct)
    {
        // khoá S TimeSystem TRONG giao dịch của dòng rồi mới so (như lệnh đơn lẻ có ExpectedDate — review minor 6); chờ quá CF-31 + 5 giây ⇒ ERR-BUSY.
        var now = await _rowLock.LockSystemDateAsync(ReservationRules.LockTimeout((await CurrentHotelAsync(ct))?.GateRunTimeoutSeconds), ct);
        if (now is null)
            return new RowCall(false, ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (batch.ExpectedDate is { } expected && expected.Date != now.Value.Date)
            return new RowCall(false, ReservationRules.CodeErrDay, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgDayChanged,
                ReservationRules.ShowDate(expected), ReservationRules.ShowDate(now.Value)));
        return null;
    }

    /// <summary>Đổi phản hồi của lệnh đơn lẻ thành kết quả dòng: Thành công (kể cả phát lại ERR-DUP) ⇒ Ok + phòng-đơn; ngược lại mã của lệnh (thiếu mã ⇒ <c>VALIDATION</c>) + câu nguyên văn.</summary>
    private static RowCall Map<TResult>(APIResponse<TResult> response) where TResult : class, ICommandRequestResult
    {
        if (response.Status)
            return new RowCall(true, TargetId: response.Data is DTO.ReservationRoomSaveResultDTO saved && saved.ReservationRoomId > 0 ? saved.ReservationRoomId : null);
        var code = response.Data?.ResultCode;
        return new RowCall(false, string.IsNullOrEmpty(code) || code == CommandRequestGuard.CodeOk ? "VALIDATION" : code, response.Message);
    }
}
