using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// XEM TRƯỚC lô (M06-F11-PREVIEW, R-06-11-22): KHÔNG ghi, KHÔNG giữ khoá, KHÔNG giữ chỗ. Kiểm điều kiện bằng các hàm xem trước CÓ SẴN của lệnh đơn lẻ
/// (<c>GetCheckInPrecheck</c> GATE-02, <c>GetCheckOutPrecheck</c> GATE-03, <c>GetCancelPrecheck</c> GATE-04, <c>GetPriceQuote</c> VW-08) — không nhân bản luật; lúc chạy mỗi dòng kiểm lại dưới khoá.
/// Riêng điều kiện CỦA LÔ (trạng thái đầu vào, CF-10, ngày trả mới chung R-06-11-21, phí huỷ R-06-11-15, quyền từng dòng R-06-11-6) kiểm ở đây.
/// </summary>
public partial class ReservationBatchService
{
    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchPreviewDTO>> Preview(ReservationBatchPreviewCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default)
    {
        try
        {
            var (preview, error, field) = await BuildPreviewAsync(command, permissions, ct);
            return preview is not null ? APIResponseWith<ReservationBatchPreviewDTO>.StatusOk(preview) : APIResponseWith<ReservationBatchPreviewDTO>.WithMessage(false, error!, field);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchPreviewDTO>(ex); }
    }

    /// <summary>
    /// Dựng bảng xem trước (dùng chung cho Xem trước, Chạy và Thử lại). Trả về: (bảng, null) hoặc (null, câu từ chối cả lệnh, ô).
    /// </summary>
    private async Task<(ReservationBatchPreviewDTO? Preview, string? Error, string? Field)> BuildPreviewAsync(ReservationBatchPreviewCommand command, ReservationBatchPermissions permissions, CancellationToken ct)
    {
        if (command.OperationType is not { } type || type == EReservationBatchOperation.ImportGuests)
            return (null, "Chưa chọn loại thao tác", nameof(command.OperationType));
        var rowPermission = ReservationBatchPermissions.RowPermission(type);
        if (!permissions.Has(rowPermission))
            return (null, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgForbidden, rowPermission), null);
        var reservation = await FindReservationAsync(command.ReservationId, ct);
        if (reservation is null)
            return (null, ReservationBatchRules.MsgNotFound, nameof(command.ReservationId));
        if (!Open(reservation))
            return (null, ReservationBatchRules.MsgReadOnlyOrder, null);
        var hotel = await CurrentHotelAsync(ct);
        var limit = hotel?.MaxRoomsPerReservation ?? 100;
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
        if (systemDate is null)
            return (null, ReservationRules.MsgNoSystemDate, null);

        var preview = new ReservationBatchPreviewDTO { ReservationId = reservation.Id, BookingReference = reservation.BookingReference, OperationType = type, SystemDate = systemDate };
        if (type == EReservationBatchOperation.AddRooms)
        {
            var refused = await PreviewAddRoomsAsync(preview, reservation, command.AddRoomLines, limit, systemDate.Value, ct);
            if (refused is not null)
                return (null, refused, nameof(command.AddRoomLines));
        }
        else
        {
            var ids = type == EReservationBatchOperation.AutoAssign ? command.Assignments.Select(x => x.ReservationRoomId).ToList() : command.ReservationRoomIds;
            ids = ids.Distinct().Order().ToList();
            if (ids.Count == 0)
                return (null, ReservationBatchRules.MsgSelectRows, nameof(command.ReservationRoomIds));
            if (ids.Count > limit)
                return (null, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgLimit, limit), nameof(command.ReservationRoomIds));
            // [Guard] phí huỷ / phòng gợi ý khai trùng phòng-đơn hoặc phí ngoài tập chọn ⇒ từ chối cả lệnh; Xem trước và Chạy dùng CHUNG một từ điển (review R3 major 2, A-146).
            if (ReservationBatchRules.LineParametersError(command.Fees, command.Assignments, ids) is { } lineError)
                return (null, lineError, type == EReservationBatchOperation.AutoAssign ? nameof(command.Assignments) : nameof(command.Fees));
            var fees = ReservationBatchRules.FeeMap(command.Fees);
            var assignments = ReservationBatchRules.AssignmentMap(command.Assignments);
            var rooms = (await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id && ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var refused = ValidateCommon(type, command, rooms.Values.ToList(), ids.Count, permissions.Has("ChargeCancelFee"), ReservationActualTimeRules.BusinessNow(PTCore.Common.AppClock.Now, systemDate.Value));
            if (refused is { } r)
                return (null, r.Message, r.Field);
            var codes = await RoomCodesAsync(rooms.Values.Select(x => x.RoomId).Concat(command.Assignments.Select(x => (int?)x.RoomId)), ct);
            var itemNo = 0;
            foreach (var id in ids)
            {
                var row = new ReservationBatchPreviewRowDTO { ItemNo = ++itemNo, ReservationRoomId = id };
                if (!rooms.TryGetValue(id, out var rr))
                {
                    Block(row, "NOT_FOUND", ReservationBatchRules.MsgNotFound);   // phòng-đơn của đơn khác / khách sạn khác (IDOR)
                }
                else
                {
                    row.RoomTypeId = rr.RoomTypeId;
                    row.RoomCode = rr.RoomId is { } roomId ? codes.GetValueOrDefault(roomId) : null;
                    await PreviewRowAsync(type, row, rr, command, fees, assignments, permissions, systemDate.Value, codes, ct);
                }
                preview.Rows.Add(row);
            }
            if (type is EReservationBatchOperation.Cancel or EReservationBatchOperation.NoShow)
                preview.ReasonRequired = ReservationBatchRules.CancelReasonRequired(ids.Count, rooms.Values.Any(x => x.CheckInUndoCount > 0));
        }

        if (preview.Rows.Any(x => x.Warnings.Contains(ReservationBatchRules.MsgReasonNeeded)))
            preview.ReasonRequired = true;   // R-06-11-11: rời sớm / rút ngày trả gộp MỘT lý do chung, bắt buộc
        preview.Warnings = preview.Rows.Where(x => x.Level == EReservationBatchRowLevel.Warning).SelectMany(x => x.Warnings).Distinct().ToList();
        preview.RunnableCount = preview.Rows.Count(x => x.Level is EReservationBatchRowLevel.Valid or EReservationBatchRowLevel.Warning);
        return (preview, null, null);
    }

    /// <summary>Tham số chung của lô (R-06-11-10, -13, -15, -21; trùng phòng gợi ý F-06-12): sai ⇒ từ chối cả lệnh.</summary>
    /// <param name="businessNow">«Bây giờ» theo NGÀY HỆ THỐNG (ĐỔI 2026-12-04 theo dev, #102 mục 5) — cận trên của giờ thực tế chung.</param>
    private static (string Message, string Field)? ValidateCommon(EReservationBatchOperation type, ReservationBatchPreviewCommand command, List<ReservationRoom> rooms, int count, bool canChargeFee, DateTime businessNow)
    {
        switch (type)
        {
            case EReservationBatchOperation.Cancel or EReservationBatchOperation.NoShow:
                if (ReservationBatchRules.CancelReasonRequired(count, rooms.Any(x => x.CheckInUndoCount > 0)) && ReservationBatchRules.NormalizeReason(command.Reason) is null)
                    return (ReservationBatchRules.MsgReasonRequired, nameof(command.Reason));
                if (command.Fees.Any(x => !ReservationBatchRules.FeeValid(x.Amount)))
                    return (ReservationBatchRules.MsgFee, nameof(command.Fees));
                if (!canChargeFee && command.Fees.Any(x => x.Amount > 0))
                    return (ReservationBatchRules.MsgFeeForbidden, nameof(command.Fees));   // phí > 0 cần quyền ChargeCancelFee (OQ-M06-028, R-06-08-31)
                break;
            case EReservationBatchOperation.ChangeCheckOutDate when command.NewCheckOutDate is null:
                return ("Ngày trả mới không được để trống", nameof(command.NewCheckOutDate));
            case EReservationBatchOperation.CheckOut when command.ActualCheckOutTime is { } actual && ReservationActualTimeRules.Minute(actual) > ReservationActualTimeRules.Minute(businessNow):
                return (ReservationBatchRules.MsgCheckOutFuture, nameof(command.ActualCheckOutTime));
            case EReservationBatchOperation.CheckIn when command.ActualCheckInTime is { } actualIn && ReservationActualTimeRules.Minute(actualIn) > ReservationActualTimeRules.Minute(businessNow):
                return (ReservationActualTimeRules.MsgCheckInAfterNow, nameof(command.ActualCheckInTime));   // decisions #101; «trước ngày hệ thống» kiểm ở lệnh đơn lẻ dưới khoá (dòng Lỗi)
            case EReservationBatchOperation.AutoAssign:
                var duplicate = command.Assignments.GroupBy(x => x.RoomId).FirstOrDefault(g => g.Count() > 1);
                if (duplicate is not null)
                    return (string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgDuplicateRoom, duplicate.Key), nameof(command.Assignments));
                break;
        }
        return null;
    }

    /// <summary>Xem trước MỘT phòng-đơn theo loại — gọi hàm xem trước có sẵn của lệnh đơn lẻ.</summary>
    private async Task PreviewRowAsync(EReservationBatchOperation type, ReservationBatchPreviewRowDTO row, ReservationRoom rr, ReservationBatchPreviewCommand command,
        Dictionary<int, decimal> fees, Dictionary<int, int> assignments, ReservationBatchPermissions permissions, DateTime systemDate, Dictionary<int, string> codes, CancellationToken ct)
    {
        switch (type)
        {
            case EReservationBatchOperation.CheckIn:
                if (rr.Status == EReservationRoomStatus.Checkin) { Skip(row); return; }
                if (rr.Status != EReservationRoomStatus.Booked) { Block(row, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged); return; }
                var checkIn = await _single.GetCheckInPrecheck(rr.Id, ct);
                if (!checkIn.Status || checkIn.Data is null) { Block(row, "GATE_UNAVAILABLE", checkIn.Message ?? ReservationRules.MsgStateChanged); return; }
                if (!checkIn.Data.CanCheckIn) { Block(row, checkIn.Data.BlockCode ?? "BLOCKED", checkIn.Data.BlockMessage); return; }
                Warn(row, checkIn.Data.Warnings);
                return;

            case EReservationBatchOperation.CheckOut:
                if (rr.Status == EReservationRoomStatus.Checkout) { Skip(row); return; }
                if (rr.Status != EReservationRoomStatus.Checkin) { Block(row, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged); return; }
                var checkOut = await _single.GetCheckOutPrecheck(rr.Id, ct);
                if (!checkOut.Status || checkOut.Data is null) { Block(row, "GATE_UNAVAILABLE", checkOut.Message ?? ReservationRules.MsgStateChanged); return; }
                // decisions #106 mục 2 (phương án a): đã có tiền giờ / phụ phí ⇒ dòng dùng giờ ra ĐÃ TÍNH TIỀN (không áp giờ chung — như lệnh chạy) ⇒ không so giờ chung với giờ nhận; ghi chú dòng.
                var timeLocked = checkOut.Data.ActualTimeLocked;
                if (!timeLocked && command.ActualCheckOutTime is { } actual && rr.ActualCheckInTime is { } inAt && inAt > actual) { Block(row, "ACTUAL_BEFORE_CHECKIN", ReservationBatchRules.MsgCheckOutBeforeIn); return; }
                row.Balance = checkOut.Data.Bills.Sum(x => x.Balance);
                if (checkOut.Data.BlockCode is { } outBlock) { Block(row, outBlock, checkOut.Data.BlockMessage); return; }
                if (checkOut.Data.IsEarlyDeparture && !permissions.Has("ShortenStay")) { Block(row, ReservationBatchRules.CodeShortenForbidden, ReservationBatchRules.MsgShortenForbidden); return; }
                var outNotes = checkOut.Data.IsEarlyDeparture ? checkOut.Data.Warnings.Append(ReservationBatchRules.MsgReasonNeeded) : checkOut.Data.Warnings;
                Warn(row, timeLocked ? outNotes.Append(ReservationBatchRules.MsgChargedTimeUsed(checkOut.Data.DefaultCheckOutTime)) : outNotes);
                return;

            case EReservationBatchOperation.Cancel or EReservationBatchOperation.NoShow:
                if (rr.Status is EReservationRoomStatus.Cancel or EReservationRoomStatus.NoShow) { Skip(row); return; }
                if (rr.Status != EReservationRoomStatus.Booked) { Block(row, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged); return; }
                var cancel = await _single.GetCancelPrecheck(rr.Id, ct);
                if (!cancel.Status || cancel.Data is null) { Block(row, "GATE_UNAVAILABLE", cancel.Message ?? ReservationRules.MsgStateChanged); return; }
                var fee = fees.GetValueOrDefault(rr.Id);
                row.FeeAmount = fee;
                row.Balance = cancel.Data.Bills.Sum(x => x.Balance);
                if (type == EReservationBatchOperation.NoShow && !cancel.Data.NoShowAllowed) { Block(row, ReservationBatchRules.CodeNotArrived, ReservationBatchRules.MsgNotArrived); return; }
                if (cancel.Data.IsHold && !cancel.Data.IsCreator && !permissions.Has("CancelHoldAny")) { Block(row, ReservationBatchRules.CodeHoldOwner, ReservationBatchRules.MsgHoldOwner); return; }
                if (fee > 0 && cancel.Data.IsHold) { Block(row, "HOLD_NO_FEE", ReservationBatchRules.MsgHoldNoFee); return; }
                if (fee > 0 && !cancel.Data.HasCancelFeeBinding) { Block(row, "FEE_BINDING_MISSING", ReservationBatchRules.MsgNoCancelFeeBinding); return; }
                if (cancel.Data.BlockCode is { } cancelBlock && fee == 0) { Block(row, cancelBlock, cancel.Data.BlockMessage); return; }
                return;

            case EReservationBatchOperation.ChangeCheckOutDate:
                if (rr.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin)) { Block(row, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged); return; }
                var newDate = command.NewCheckOutDate!.Value.Date;
                var tooEarly = rr.Status == EReservationRoomStatus.Checkin && rr.RentalType == ERentalType.Day ? newDate < systemDate.Date.AddDays(1) : false;
                if (newDate <= rr.CheckInTime.Date || tooEarly) { Block(row, ReservationBatchRules.CodeBadCheckOut, ReservationBatchRules.MsgBadCheckOut); return; }
                if (newDate == rr.CheckOutTime.Date) { Skip(row); return; }
                if (rr.Status == EReservationRoomStatus.Checkin && newDate < rr.CheckOutTime.Date)
                {
                    if (!permissions.Has("ShortenStay")) { Block(row, ReservationBatchRules.CodeShortenForbidden, ReservationBatchRules.MsgShortenForbidden); return; }
                    Warn(row, [ReservationBatchRules.MsgReasonNeeded]);
                }
                return;

            case EReservationBatchOperation.AutoAssign:
                if (rr.Status != EReservationRoomStatus.Booked || rr.RoomId is not null) { Block(row, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged); return; }
                var target = assignments[rr.Id];
                row.RoomCode = codes.GetValueOrDefault(target);
                return;
        }
    }

    /// <summary>Xem trước «Thêm nhiều phòng» (R-06-11-18…20): trải số lượng thành dòng; CF-10 tính mọi trạng thái; ô sai ⇒ từ chối cả lệnh; giá VW-08 thiếu ⇒ Chặn THIEU_GIA.</summary>
    private async Task<string?> PreviewAddRoomsAsync(ReservationBatchPreviewDTO preview, Reservation reservation, List<ReservationBatchAddRoomLine> lines, int limit, DateTime systemDate, CancellationToken ct)
    {
        if (lines.Count == 0)
            return "Thêm ít nhất một dòng";
        var existing = await _reservationRooms.CountAsync(x => x.ReservationId == reservation.Id, ct);
        var left = Math.Max(0, limit - existing);
        var typeIds = lines.Where(x => x.RoomTypeId is not null).Select(x => x.RoomTypeId!.Value).Distinct().ToList();
        var types = typeIds.Count == 0 ? [] : (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var total = 0;
        foreach (var line in lines)
        {
            if (line.RoomTypeId is not { } typeId)
                return ReservationBatchRules.MsgRoomTypeRequired;
            if (line.Quantity is not { } quantity || quantity < 1 || quantity > Math.Max(left, 1))
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgQuantity, left);
            if (line.CheckInTime is not { } inAt || line.CheckOutTime is not { } outAt)
                return "Ngày nhận và ngày trả không được để trống";
            if (inAt.Date < systemDate.Date)
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgCheckInPast, ReservationRules.ShowDate(systemDate));
            if (reservation.RentalType == ERentalType.Day ? outAt.Date <= inAt.Date : outAt <= inAt)
                return ReservationBatchRules.MsgCheckOutAfterIn;
            if (new[] { line.Adults, line.Childrens, line.Babies }.Any(x => x is < 0 or > 100))
                return ReservationBatchRules.MsgGuests;
            if (line.IsBreakfast is null)
                return "Thiếu ô Bữa sáng";
            total += quantity;
            if (total > ReservationBatchRules.AddRoomsHardCap)
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgLimit, limit);
        }

        var itemNo = 0;
        foreach (var line in lines)
        {
            var quote = await _single.GetPriceQuote(new ReservationPriceQuoteQuery
            {
                RoomTypeId = line.RoomTypeId!.Value, PartnerGroupId = reservation.PartnerGroupId, PartnerId = reservation.PartnerId, RentalType = reservation.RentalType,
                From = line.CheckInTime, To = line.CheckOutTime,
            }, ct);
            for (var i = 0; i < line.Quantity!.Value; i++)
            {
                var row = new ReservationBatchPreviewRowDTO { ItemNo = ++itemNo, RoomTypeId = line.RoomTypeId };
                if (!types.TryGetValue(line.RoomTypeId.Value, out var roomType) || !roomType.Status)
                    Block(row, "REF_INVALID", ReservationRules.MsgRoomTypeInvalid);
                else if (existing + itemNo > limit)
                    Block(row, ReservationRules.CodeErrLimit, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgLimit, limit));
                else if (!quote.Status || quote.Data?.MissingCode is not null)
                    Block(row, quote.Data?.MissingCode ?? ReservationRules.CodeMissingPrice, quote.Data?.MissingMessage ?? quote.Message);
                preview.Rows.Add(row);
            }
        }
        return null;
    }

    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<int?> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        return ids.Count == 0 ? [] : (await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }

    private static void Block(ReservationBatchPreviewRowDTO row, string code, string? message)
    {
        row.Level = EReservationBatchRowLevel.Block;
        row.Code = code;
        row.Message = message;
    }

    private static void Skip(ReservationBatchPreviewRowDTO row)
    {
        row.Level = EReservationBatchRowLevel.Skip;
        row.Code = ReservationBatchRules.CodeAlreadyDone;
        row.Message = "Phòng-đơn đã ở trạng thái đích";
    }

    private static void Warn(ReservationBatchPreviewRowDTO row, IEnumerable<string> warnings)
    {
        row.Warnings = warnings.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        if (row.Warnings.Count > 0)
            row.Level = EReservationBatchRowLevel.Warning;
    }
}
