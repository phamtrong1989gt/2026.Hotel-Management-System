using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-08-06 Tính tiền phòng hàng loạt — K14 <c>PostRoomCharge</c> (ĐỢT 3, A-136 mục 1): ĐƯỜNG DUY NHẤT ghi tiền phòng hệ thống (R-08-06-2; PostService chặn bốn mã gán — R-08-06-29). Bốn biến thể ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT dùng CHUNG
/// MỘT hàm báo giá (<see cref="QuoteRoomChargesAsync"/>) cho xem trước và cho từng dòng lúc ghi; giá giờ / phụ phí tra qua VW-08 của MOD-04 (<see cref="IHourPriceLookup"/>, <see cref="IEarlyLatePriceLookup"/>) — Folio KHÔNG tự làm tròn giờ,
/// KHÔNG tự chọn mốc (R-08-06-6); giá đêm đọc <c>ReservationRoomPrice</c> (R-08-06-5). Đếm trùng theo MỘT định nghĩa với VW-06 và kiểm NA-06 (<see cref="FolioRules.IsRoomChargeRoot"/>).
/// GATE-09 phần hoá đơn MOD-09 qua IFolioInvoiceLockGate (#35, F-09-06 R-09-06-45). Bỏ qua (chưa có module chủ): EV-05 tới MOD-12 (giao dịch tiền phòng không có dòng sản phẩm), EV-26 (chờ A-55).
/// </summary>
public partial class FolioService
{
    /// <summary>Báo giá MỘT phòng-đơn của một biến thể; <see cref="RowCode"/> trống = hợp lệ.</summary>
    private sealed record RoomChargeQuote(string? RowCode, string? RowMessage, decimal? Price, bool IsNet, string? PriceBasis, string? Notice, int? ChargedHours, int? Minutes, DateTime? ChargedTo, FolioAmounts? Amounts);

    /// <summary>Khoảng thời gian tính tiền của một phòng-đơn: số phút, mốc tính tới (chỉ tiền giờ và về muộn) và cờ «chưa có giờ ra, chỉ xem».</summary>
    private sealed record RoomChargeSpan(ReservationRoom Room, int PartnerGroupId, int? Minutes, DateTime? ChargedTo, bool ViewOnly);

    /// <summary>Giá tìm được của một phòng-đơn, hoặc mã dòng và câu báo khi không có giá.</summary>
    private sealed record RoomChargePrice(string? RowCode, string? RowMessage, decimal? Price = null, bool? IsNet = null, string? Basis = null, string? Notice = null, int? Hours = null);

    /// <summary>Dữ kiện đọc theo tập: giá đêm đã chốt của ngày hệ thống và các giao dịch tiền phòng GỐC đã ghi (cùng mã gán) của các phòng-đơn.</summary>
    private sealed record RoomChargeFacts(Dictionary<int, (decimal Price, bool? IsNet)> NightPrices, ILookup<int, (DateTime DateSystem, DateTime CreatedDate)> Charges);

    /// <inheritdoc />
    public async Task<APIResponse<FolioRoomChargePreviewDTO>> RoomChargePreview(FolioRoomChargePreviewQuery query, CancellationToken ct = default)
    {
        try
        {
            var code = (query.BindingCode ?? string.Empty).Trim().ToUpperInvariant();
            if (!FolioRules.RoomBindings.Contains(code))
                return APIResponseWith<FolioRoomChargePreviewDTO>.WithMessage(false, "Loại tiền phòng không hợp lệ", nameof(query.BindingCode));
            if (query.CheckoutTime is not null && query.ReservationRoomId is null)
                return APIResponseWith<FolioRoomChargePreviewDTO>.WithMessage(false, "Giờ ra tính tiền chỉ dùng khi mở từ hộp Check-out của một phòng", nameof(query.CheckoutTime));
            if (query.ReservationId is { } scopeId)
                await _reservations.RequireSameHotelAsync(scopeId, ct);
            if (query.ReservationRoomId is { } rrScope)
                await _reservationRooms.RequireSameHotelAsync(rrScope, ct);

            var systemDate = (await _timeSystem.GetAsync(ct))?.Date.Date;
            var result = new FolioRoomChargePreviewDTO { BindingCode = code, Title = FolioRules.RoomChargeTitle(code), SystemDate = systemDate, MaxRowsPerBatch = await BatchSizeAsync(ct) };
            var (service, notConfigured) = await RoomChargeServiceAsync(code, ct);
            result.ServiceId = service?.Id;
            result.ServiceName = service?.Name;
            result.TaxRate = service?.TaxRate ?? 0;
            result.ServiceRate = service?.ServiceCharge ?? 0;
            result.NotConfiguredMessage = notConfigured;
            if (service is null || systemDate is not { } date)
            {
                result.NotConfiguredMessage ??= FolioRules.MsgNoSystemDate;
                return APIResponseWith<FolioRoomChargePreviewDTO>.StatusOk(result);
            }

            var rentalWanted = code == FolioRules.BindingRoomHour ? ERentalType.Hour : ERentalType.Day;
            if (query.RentalType is { } rt && rt != (byte)rentalWanted)
                return APIResponseWith<FolioRoomChargePreviewDTO>.StatusOk(result);   // lọc Loại thuê khác biến thể ⇒ rỗng
            var candidates = await _reservationRooms.GetAllAsync(x => x.Status == EReservationRoomStatus.Checkin && x.RentalType == rentalWanted
                && (query.ReservationId == null || x.ReservationId == query.ReservationId) && (query.ReservationRoomId == null || x.Id == query.ReservationRoomId), ct);
            if (candidates.Count > FolioRules.MaxPreviewCandidates)
                return APIResponseWith<FolioRoomChargePreviewDTO>.WithMessage(false, $"Có hơn {FolioRules.MaxPreviewCandidates} phòng đang ở, hãy thu hẹp bộ lọc (Tầng / Đơn)");
            candidates = candidates.Where(x => FolioRules.IsRoomChargeCandidate(code, x, date)).ToList();

            var resIds = candidates.Select(x => x.ReservationId).Distinct().ToList();
            var reservations = (await _reservations.GetAllAsync(x => resIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var roomIds = candidates.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
            var rooms = (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var booking = FolioRules.Clean(query.Booking);
            candidates = candidates.Where(x => reservations.ContainsKey(x.ReservationId)
                && (query.FloorId is null || (x.RoomId is { } rid && rooms.TryGetValue(rid, out var room) && room.FloorId == query.FloorId))
                && (booking is null || string.Equals(reservations[x.ReservationId].BookingReference, booking, StringComparison.OrdinalIgnoreCase)
                    || (int.TryParse(booking, out var bookingId) && bookingId == x.ReservationId)))
                .OrderBy(x => x.Id).ToList();

            if (query.CheckoutTime is { } checkout && candidates.FirstOrDefault() is { } only && CheckCheckoutTime(only, checkout) is { } badTime)
                return APIResponseWith<FolioRoomChargePreviewDTO>.WithMessage(false, badTime, nameof(query.CheckoutTime));

            var hotel = await CurrentHotelRowAsync(ct);
            var facts = await LoadRoomChargeFactsAsync(code, candidates.Select(x => x.Id).ToList(), date, ct);
            var now = AppClock.Now;
            result.TimeMarks = ReservationActualTimeRules.Marks(now, date);   // A-233, R-08-06-10: cận ô «Giờ ra» của hộp — giao diện không đọc đồng hồ máy trạm
            // Đúng MỘT phòng-đơn thiếu giờ ra ⇒ hộp hiện ô «Giờ ra», mặc định cùng mốc với hộp Check-out, không trước giờ vào (R-08-06-10).
            if (code is FolioRules.BindingRoomHour or FolioRules.BindingLateOut && candidates.Count(x => x.ActualCheckOutTime is null) == 1)
            {
                var staying = candidates.Single(x => x.ActualCheckOutTime is null);
                var stamp = ReservationActualTimeRules.ActualStamp(now, date);
                result.CheckoutRoomId = staying.Id;
                result.DefaultCheckoutTime = staying.ActualCheckInTime is { } inAt && stamp < inAt ? inAt : stamp;
            }

            // Báo giá cả tập một lượt: số truy vấn không tăng theo số phòng. Phòng vắng mặt = phụ phí không vượt MinutesBlock ⇒ không liệt kê (R-08-06-7, 8).
            var quotes = await QuoteRoomChargesAsync(code, service, candidates.Select(x => (x, reservations[x.ReservationId].PartnerGroupId)).ToList(), hotel, date, query.CheckoutTime, now, facts, ct);
            var rows = candidates.Where(x => quotes.ContainsKey(x.Id))
                .Select(x => ToRow(x, reservations[x.ReservationId], x.RoomId is { } r ? rooms.GetValueOrDefault(r) : null, quotes[x.Id])).ToList();

            result.CountAll = rows.Count;
            result.CountValid = rows.Count(x => x.Selectable);
            result.CountDuplicate = rows.Count(x => x.RowCode == FolioRules.RowDuplicate);
            result.CountViewOnly = rows.Count(x => x.RowCode == FolioRules.RowNoCheckout);
            result.CountError = rows.Count - result.CountValid - result.CountDuplicate - result.CountViewOnly;
            result.CanCommit = result.CountValid > 0;   // R-08-06-16

            var filtered = (query.RowFilter ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                FolioRules.RowValid => rows.Where(x => x.Selectable).ToList(),
                "LOI" => rows.Where(x => !x.Selectable && x.RowCode is not (FolioRules.RowDuplicate or FolioRules.RowNoCheckout)).ToList(),
                FolioRules.RowDuplicate => rows.Where(x => x.RowCode == FolioRules.RowDuplicate).ToList(),
                _ => rows,
            };
            var pageSize = ListStandard.ClampPageSize(query.PageSize, FolioRules.DefaultPageSize, FolioRules.MaxPageSize);   // lõi (core-utilities coreFirstHelpers)
            var pageIndex = Math.Max(1, query.PageIndex);
            result.TotalCount = filtered.Count;
            result.Rows = filtered.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
            if (query.SelectAll)
            {
                result.Selection = filtered.Where(x => x.Selectable).Take(FolioRules.MaxBatchRows).ToList();
                result.SelectionTotal = result.Selection.Sum(x => x.Total ?? 0);
                result.SelectionBatchCount = (result.Selection.Count + result.MaxRowsPerBatch - 1) / result.MaxRowsPerBatch;
            }

            return APIResponseWith<FolioRoomChargePreviewDTO>.StatusOk(result);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<FolioRoomChargePreviewDTO>.WithMessage(false, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioRoomChargePreviewDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-06-17…28: kiểm hình dạng (mã lô ≤ 48 không «#», ExpectedDate, biến thể, trang 1..CF-08 ≠ 100, ghi chú ≤ 500, dòng không trùng phòng-đơn — bài học #29, ≤ 1000 dòng; phạm vi đơn ≤ CF-10 ⇒ ERR-LIMIT) → mọi phòng-đơn cùng khách sạn (khác ⇒ 403 TRƯỚC khi tạo lô)
    /// → sắp theo mã phòng-đơn tăng dần → khung lô <see cref="RunBatchAsync"/>; mỗi dòng TX-05 riêng: khoá TimeSystem(S) → Reservation(X — mọi lệnh ghi tiền, A-238) → ReservationRoom của đơn(S) → báo giá LẠI dưới khoá → trùng / lệch / Folio / trang → INSERT → nhật ký <c>PostRoomCharge</c> → CommandRequest OK của khoá con.
    /// [Side-effect] BatchOperation / BatchOperationItem; mỗi dòng: Transaction, adm.Log, CommandRequest.
    /// </remarks>
    public async Task<APIResponse<FolioBatchResultDTO>> PostRoomCharge(PostFolioRoomChargeCommand model, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(model.RequestId);
            var retryOf = FolioRules.Clean(model.RetryOfRequestId);
            if (ValidateBatchRequestId(requestId, retryOf) is { } badId)
                return badId;
            if (model.ExpectedDate is not { } expected || expected == default)
                return BatchReject(FolioRules.CodeErrInput, FolioRules.MsgErrInput);
            var code = (model.BindingCode ?? string.Empty).Trim().ToUpperInvariant();
            if (!FolioRules.RoomBindings.Contains(code))
                return BatchReject(FolioRules.CodeErrInput, "Loại tiền phòng không hợp lệ", nameof(model.BindingCode));
            var (maxPage, _) = await LimitsAsync(ct);
            if (model.Page is not { } page || page < 1 || page > maxPage || page == FolioRules.CancelledPage)
                return BatchReject(FolioRules.CodePageInvalid, FolioRules.MsgPageInvalid, nameof(model.Page));
            if (model.Note is { } note && note.Trim().Length > FolioRules.ReasonMaxLength)
                return BatchReject(FolioRules.CodeErrInput, FolioRules.MsgNoteTooLong, nameof(model.Note));
            var lines = model.Lines ?? [];
            if (lines.Count == 0)
                return BatchReject(FolioRules.CodeNoSelection, FolioRules.MsgCancelNoSelection, nameof(model.Lines));
            if (lines.Any(x => x is null || x.ReservationRoomId is null || x.ExpectedTotal is null))
                return BatchReject(FolioRules.CodeErrInput, FolioRules.MsgNullLine, nameof(model.Lines));
            if (lines.Select(x => x.ReservationRoomId!.Value).Distinct().Count() != lines.Count)
                return BatchReject(FolioRules.CodeErrInput, "Mỗi phòng chỉ một dòng trong một lần tạo", nameof(model.Lines));   // bài học #29: không ghi gấp đôi bằng dòng lặp
            var batchSize = await BatchSizeAsync(ct);
            if (lines.Count > FolioRules.MaxBatchRows || (model.ReservationId is not null && lines.Count > batchSize))
                return BatchReject(FolioRules.CodeErrLimit, FolioRules.MsgBatchLimit(model.ReservationId is not null ? batchSize : FolioRules.MaxBatchRows), nameof(model.Lines));
            if (model.CheckoutTime is not null && lines.Count != 1)
                return BatchReject(FolioRules.CodeCheckoutTimeInvalid, "Giờ ra tính tiền chỉ dùng cho MỘT phòng (mở từ hộp Check-out)", nameof(model.CheckoutTime));

            var (service, notConfigured) = await RoomChargeServiceAsync(code, ct);
            if (service is null)
                return BatchReject(FolioRules.CodeNotConfigured, notConfigured ?? FolioRules.MsgRoomChargeNotConfigured(code));

            // R-08-06-1: phòng-đơn / đơn khách sạn khác ⇒ HOTEL_MISMATCH TRƯỚC khi tạo lô — kiểm THEO TẬP (repository có phạm vi đếm thiếu), không gọi từng Id.
            if (model.ReservationId is { } scopeId)
                await _reservations.RequireSameHotelAsync(scopeId, ct);
            var ids = lines.Select(x => x.ReservationRoomId!.Value).ToList();
            var rooms = (await _reservationRooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            if (rooms.Count != ids.Count || (model.ReservationId is { } only && rooms.Values.Any(x => x.ReservationId != only)))
                return BatchReject(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
            if (model.CheckoutTime is { } checkout && CheckCheckoutTime(rooms[ids[0]], checkout) is { } badTime)
                return BatchReject(FolioRules.CodeCheckoutTimeInvalid, badTime, nameof(model.CheckoutTime));
            var resIds = rooms.Values.Select(x => x.ReservationId).Distinct().ToList();
            var autoMain = (await _reservations.GetAllAsync(x => resIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.AutoMoveToMain);

            var cleanNote = FolioRules.Clean(model.Note);
            var plans = lines.Select((line, index) => (line, index))
                .OrderBy(x => x.line.ReservationRoomId)   // R-08-06-24: theo mã phòng-đơn tăng dần
                .Select(x =>
                {
                    var rr = rooms[x.line.ReservationRoomId!.Value];
                    var expectedTotal = x.line.ExpectedTotal!.Value;
                    var basis = FolioRules.Clean(x.line.ExpectedPriceBasis);
                    return new FolioBatchPlan(rr.Id, x.index, rr.ReservationId, autoMain.GetValueOrDefault(rr.ReservationId) ? null : rr.Id, page, expectedTotal,
                        child => ExecuteAsync<FolioPostResultDTO>(child, () => null,
                            timeout => RunRoomChargeLineAsync(child, code, service.Id, rr.Id, rr.ReservationId, expectedTotal, basis, page, cleanNote, expected, model.CheckoutTime, timeout, CancellationToken.None),
                            CancellationToken.None, onUniqueViolation: () => Reject<FolioPostResultDTO>(FolioRules.RowDuplicate, FolioRules.MsgRoomChargeDuplicate)));
                })
                .ToList();
            return await RunBatchAsync(FolioRules.OperationRoomCharge, code, requestId, retryOf, expected.Date, plans, ct);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return BatchReject(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioBatchResultDTO>(ex); }
    }

    /// <summary>
    /// MỘT dòng tiền phòng trong TX-05 riêng (CMD-02 chế độ Normal; R-08-06-12, 13, 17, 18, 20, 28): ngày / khoá → phòng-đơn còn Checkin và còn là ứng viên DƯỚI khoá → dịch vụ còn gán → báo giá LẠI → trùng (TRUNG) → chưa có giờ ra (chỉ xem)
    /// → lệch số tiền / cơ sở giá ⇒ CAN_XAC_NHAN_LAI (không ghi) → Folio đích DC-17 + trang (GATE-09 phần Folio / trang) → INSERT (Quantity 1, không chiết khấu, ShiftId trống, PostMode 0, ChargedToTime cho ROOM_HOUR / EAL_OUT) → nhật ký → OK.
    /// </summary>
    private async Task<FolioAttempt<FolioPostResultDTO>> RunRoomChargeLineAsync(string childId, string code, int serviceId, int reservationRoomId, int reservationId, decimal expectedTotal, string? expectedBasis, int page, string? note,
        DateTime expectedDate, DateTime? checkoutTime, TimeSpan timeout, CancellationToken ct)
    {
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(reservationId, expectedDate, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;
        var rr = ctx.Rooms.FirstOrDefault(x => x.Id == reservationRoomId);
        if (rr is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (rr.Status != EReservationRoomStatus.Checkin)
            return Stop(FolioRules.RowNotCheckin, FolioRules.MsgNotCheckin);   // đọc DƯỚI khoá phòng-đơn (A-136 mục 4)
        if (!FolioRules.IsRoomChargeCandidate(code, rr, date))
            return Stop("NOT_CANDIDATE", "Phòng không còn phù hợp loại tiền phòng này, hãy tải lại màn hình");

        var service = await _services.FirstOrDefaultAsync(x => x.Id == serviceId, cancellationToken: ct);
        if (service is null || !service.Status || await BindingCodeOfAsync(serviceId, ct) != code)
            return Stop(FolioRules.CodeNotConfigured, FolioRules.MsgRoomChargeNotConfigured(code));

        var hotel = await CurrentHotelRowAsync(ct);
        var facts = await LoadRoomChargeFactsAsync(code, [rr.Id], date, ct);
        var quotes = await QuoteRoomChargesAsync(code, service, [(rr, ctx.Reservation.PartnerGroupId)], hotel, date, checkoutTime, AppClock.Now, facts, ct);
        if (!quotes.TryGetValue(rr.Id, out var quote))
            return Stop("NOT_CANDIDATE", "Phòng không còn phù hợp loại tiền phòng này, hãy tải lại màn hình");
        if (quote.RowCode == FolioRules.RowDuplicate)
            return Stop(FolioRules.RowDuplicate, $"Tiền phòng ngày {FolioRules.FormatDate(date)} của {ctx.Names.Room(rr.Id)} đã ghi");   // R-08-06-18 lớp 1 (dưới khoá)
        if (quote.RowCode == FolioRules.RowNoCheckout)
            return Stop(FolioRules.RowNoCheckout, FolioRules.MsgNoCheckoutYet);   // R-08-06-10: máy chủ kiểm lại lúc Commit
        if (quote.RowCode is { } rowCode)
            return Stop(rowCode, quote.RowMessage ?? rowCode);
        var amounts = quote.Amounts!;
        if (amounts.Total != expectedTotal || (expectedBasis is not null && !string.Equals(expectedBasis, quote.PriceBasis, StringComparison.OrdinalIgnoreCase)))
        {
            var reconfirm = Reject<FolioPostResultDTO>(FolioRules.RowReconfirm, FolioRules.MsgReconfirm(expectedTotal, amounts.Total));
            reconfirm.Data.RecomputedTotal = amounts.Total;
            return FolioAttempt<FolioPostResultDTO>.Done(reconfirm);
        }

        var folioRoomId = ctx.Reservation.AutoMoveToMain ? (int?)null : rr.Id;   // DC-17 (R-08-06-20)
        var (maxPage, _) = await LimitsAsync(ct);
        if (CheckTarget(ctx, folioRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, folioRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);
        if (Math.Abs(amounts.Total) > FolioRules.MaxTotal || quote.Price > FolioRules.MaxPrice)
            return Stop("TOTAL_LIMIT", FolioRules.MsgTotalLimit);

        var row = NewRevenue(ctx, service, code, rr, folioRoomId, page, quote.Price!.Value, 1, 0, 0, amounts, note, date, (byte)EBillType.Default);
        row.IsNET = quote.IsNet;
        row.ChargedToTime = code is FolioRules.BindingRoomHour or FolioRules.BindingLateOut ? quote.ChargedTo : null;   // R-08-06-9: chỉ ROOM_HOUR / EAL_OUT
        await InsertAsync(row, null, ct);
        await LogAsync("Transaction", row.Id, "PostRoomCharge",
            [$"{service.Name}: {ctx.Names.Room(rr.Id)} {PmsText.RoomMark(rr.Id)}, {ctx.Names.Folio(folioRoomId)} trang {page}, thành tiền {FolioRules.FormatMoney(row.Total)}" + (quote.PriceBasis is { } b ? $", cơ sở giá {b}" : string.Empty)]);
        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(childId, [row], BillBalance(bills, folioRoomId, page), date, [], ct);
    }

    /// <summary>Dịch vụ gán cho mã của biến thể (CF-01) và đang Sử dụng; thiếu ⇒ (null, «Khách sạn chưa cấu hình dịch vụ [loại]») — R-08-06-4.</summary>
    private async Task<(Service? Service, string? Error)> RoomChargeServiceAsync(string code, CancellationToken ct)
    {
        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == code, cancellationToken: ct);
        var service = binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
        return service is { Status: true } ? (service, null) : (null, FolioRules.MsgRoomChargeNotConfigured(code));
    }

    /// <summary>Dòng khách sạn đang mở (giờ vào / giờ ra chuẩn và <c>MinutesBlock</c> cho báo giá); null khi không còn dòng.</summary>
    private async Task<Hotel?> CurrentHotelRowAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Giờ ra tính tiền do hộp Check-out truyền phải nằm giữa giờ vào thực và giờ máy chủ (+5 phút lệch đồng hồ) [AI-PROPOSED: chặn giờ tương lai làm sai số tiền].</summary>
    private static string? CheckCheckoutTime(ReservationRoom rr, DateTime checkout)
        => checkout < (rr.ActualCheckInTime ?? rr.CheckInTime) || checkout > AppClock.Now.AddMinutes(5)
            ? "Giờ ra tính tiền phải sau giờ vào và không vượt giờ hiện tại"
            : null;

    /// <summary>
    /// Nạp MỘT lượt dữ kiện báo giá của các phòng-đơn <paramref name="ids"/>: giá đêm đang hiệu lực của <paramref name="date"/> (chỉ biến thể tiền phòng ngày; nhiều dòng ⇒ dòng mới nhất)
    /// và các lần đã tính tiền phòng cùng mã còn hiệu lực (trang ≠ 100) để nhận ra dòng TRÙNG. Chỉ đọc.
    /// </summary>
    private async Task<RoomChargeFacts> LoadRoomChargeFactsAsync(string code, IReadOnlyCollection<int> ids, DateTime date, CancellationToken ct)
    {
        var next = date.Date.AddDays(1);
        var prices = new Dictionary<int, (decimal, bool?)>();
        if (code == FolioRules.BindingRoomDay && _roomPrices is not null && ids.Count > 0)
        {
            var rows = await _roomPrices.SearchAsync(predicate: x => ids.Contains(x.ReservationRoomId) && x.Date >= date.Date && x.Date < next && x.IsEffective,
                select: x => new { x.Id, x.ReservationRoomId, x.Price, x.IsNET }, cancellationToken: ct);
            foreach (var g in rows.GroupBy(x => x.ReservationRoomId))
            {
                var last = g.OrderByDescending(x => x.Id).First();
                prices[g.Key] = (last.Price, last.IsNET);
            }
        }

        var charges = await _transactions.SearchAsync(
            predicate: x => x.UseReservationRoomId != null && ids.Contains(x.UseReservationRoomId.Value) && x.BindingCode == code && x.Page != FolioRules.CancelledPage,
            select: x => new { x.UseReservationRoomId, x.DateSystem, x.CreatedDate, x.Page, x.ReferentType, x.PostMode }, cancellationToken: ct);
        var lookup = charges.Where(x => FolioRules.IsRoomChargeRoot(x.Page, x.ReferentType, x.PostMode))
            .ToLookup(x => x.UseReservationRoomId!.Value, x => (x.DateSystem, x.CreatedDate));
        return new RoomChargeFacts(prices, lookup);
    }

    /// <summary>
    /// Hàm làm gì: báo giá các phòng-đơn <paramref name="rooms"/> của một biến thể (R-08-06-5…15): khoảng tính tiền → giá (giá đêm / VW-08 giờ / VW-08 phụ phí, tra MỘT lượt cho cả tập) → cờ NET (dòng giá, trống ⇒ dịch vụ) → MỘT hàm thuế phí (Quantity 1, không chiết khấu) → trùng / chỉ xem.
    /// Trả về: báo giá theo mã phòng-đơn; phụ phí không vượt MinutesBlock thì VẮNG MẶT (không liệt kê). Tác dụng phụ: chỉ đọc (qua VW-08).
    /// </summary>
    private async Task<Dictionary<int, RoomChargeQuote>> QuoteRoomChargesAsync(string code, Service service, IReadOnlyCollection<(ReservationRoom Room, int PartnerGroupId)> rooms, Hotel? hotel, DateTime date, DateTime? checkoutTime,
        DateTime now, RoomChargeFacts facts, CancellationToken ct)
    {
        var spans = rooms.Select(x => MeasureRoomCharge(code, x.Room, x.PartnerGroupId, hotel, checkoutTime, now)).OfType<RoomChargeSpan>().ToList();
        var prices = await FindRoomChargePricesAsync(code, spans, date, facts, ct);
        return spans.Select((span, i) => (span, price: prices[i])).ToDictionary(x => x.span.Room.Id, x =>
        {
            var (span, price) = x;
            var isNet = price.IsNet ?? service.IsNET;   // R-08-06-12: cờ của dòng giá, trống ⇒ theo dịch vụ gán
            var amounts = price.Price is { } p ? FolioMath.Compute(p, 1, 0, 0, service.TaxRate, service.ServiceCharge, isNet) : null;
            var (rowCode, message) = IsAlreadyCharged(code, span.Room, date, facts) ? (FolioRules.RowDuplicate, FolioRules.MsgRoomChargeDuplicate)
                : price.RowCode is null && span.ViewOnly ? (FolioRules.RowNoCheckout, FolioRules.MsgNoCheckoutYet)
                : (price.RowCode, price.RowMessage);
            return new RoomChargeQuote(rowCode, message, price.Price, isNet, price.Basis, price.Notice, price.Hours, span.Minutes, span.ChargedTo, amounts);
        });
    }

    /// <summary>Ô tiền phòng này đã có giao dịch gốc chưa (R-08-06-14): thuê giờ tính theo phòng-đơn kể từ giờ vào thực; ngày / phụ phí tính theo ô (phòng-đơn, ngày, mã).</summary>
    private static bool IsAlreadyCharged(string code, ReservationRoom rr, DateTime date, RoomChargeFacts facts)
        => code == FolioRules.BindingRoomHour
            ? facts.Charges[rr.Id].Any(x => x.CreatedDate >= (rr.ActualCheckInTime ?? rr.CheckInTime))
            : facts.Charges[rr.Id].Any(x => x.DateSystem.Date == date.Date);

    /// <summary>
    /// Khoảng tính tiền của một phòng-đơn: tiền giờ từ giờ vào tới giờ ra, phụ phí là số phút lệch giờ chuẩn; chưa có giờ ra ⇒ tạm tính tới <paramref name="now"/> và chỉ xem (R-08-06-10). Tiền phòng ngày không có khoảng.
    /// null ⇒ phụ phí không vượt MinutesBlock, không liệt kê (R-08-06-7, 8).
    /// </summary>
    private static RoomChargeSpan? MeasureRoomCharge(string code, ReservationRoom rr, int partnerGroupId, Hotel? hotel, DateTime? checkoutTime, DateTime now)
    {
        var outTime = checkoutTime ?? rr.ActualCheckOutTime;
        var chargedTo = outTime ?? now;
        var span = code switch
        {
            FolioRules.BindingRoomHour => new RoomChargeSpan(rr, partnerGroupId, FolioRules.WholeMinutes(rr.ActualCheckInTime ?? rr.CheckInTime, chargedTo), chargedTo, outTime is null),
            FolioRules.BindingLateOut => new RoomChargeSpan(rr, partnerGroupId, FolioRules.LateMinutes(rr, hotel?.SettingCheckOutTime, chargedTo), chargedTo, outTime is null),
            FolioRules.BindingEarlyIn => new RoomChargeSpan(rr, partnerGroupId, FolioRules.EarlyMinutes(rr, hotel?.SettingCheckInTime), null, false),
            _ => new RoomChargeSpan(rr, partnerGroupId, null, null, false),
        };
        return code is FolioRules.BindingEarlyIn or FolioRules.BindingLateOut && span.Minutes <= (hotel?.MinutesBlock ?? 0) ? null : span;
    }

    /// <summary>Giá của từng khoảng tính tiền, theo ĐÚNG thứ tự <paramref name="spans"/>: giá đêm lấy từ dữ kiện đã nạp; giá giờ và phụ phí tra VW-08 MỘT lượt cho cả tập (R-08-06-6: Folio không tự làm tròn giờ, không tự chọn mốc). Chỉ đọc.</summary>
    private async Task<IReadOnlyList<RoomChargePrice>> FindRoomChargePricesAsync(string code, List<RoomChargeSpan> spans, DateTime date, RoomChargeFacts facts, CancellationToken ct)
    {
        if (spans.Count == 0)
            return [];
        switch (code)
        {
            case FolioRules.BindingRoomHour when _hourPrices is not null:
                var hours = await _hourPrices.LookupManyAsync(spans.Select(x => new HourPriceRequest(x.Room.HotelId, x.Room.RoomTypeId, x.PartnerGroupId, x.Minutes, date)).ToList(), ct);
                return hours.Select(r => r.Success
                    ? new RoomChargePrice(null, null, r.Price, r.IsNET, r.PriceBasis, r.Notice, r.ChargedHours)
                    : new RoomChargePrice(r.Reason == HourPriceResult.MissingTier ? FolioRules.RowMissingTier : FolioRules.RowMissingPrice, r.Message)).ToList();

            case FolioRules.BindingEarlyIn or FolioRules.BindingLateOut when _earlyLatePrices is not null:
                var type = code == FolioRules.BindingEarlyIn ? 0 : 1;
                var fees = await _earlyLatePrices.LookupManyAsync(spans.Select(x => new EarlyLatePriceRequest(x.Room.HotelId, x.Room.RoomTypeId, x.PartnerGroupId, type, x.Minutes, date)).ToList(), ct);
                return fees.Select(r => r.Success
                    ? new RoomChargePrice(null, null, r.Price, r.IsNET, r.PriceBasis, r.Notice, r.ChargedHours)
                    : new RoomChargePrice(r.Reason == EarlyLatePriceResult.MissingTier ? FolioRules.RowMissingTier : FolioRules.RowMissingPrice, r.Message)).ToList();

            case FolioRules.BindingRoomDay:
                return spans.Select(x => facts.NightPrices.TryGetValue(x.Room.Id, out var night)
                    ? new RoomChargePrice(null, null, night.Price, night.IsNet)
                    : new RoomChargePrice(FolioRules.RowMissingPrice, FolioRules.MsgMissingNightPrice(date))).ToList();

            default:
                return spans.Select(_ => new RoomChargePrice(FolioRules.CodeNotConfigured, FolioRules.MsgBatchNotWired)).ToList();   // VW-08 chưa nối dây
        }
    }

    /// <summary>Một dòng của bảng xem trước từ phòng-đơn và báo giá; chỉ chọn được khi không có mã dòng và đã tính ra tiền. Folio nhận là MAIN khi đơn bật «tự chuyển về MAIN», còn lại là Folio của phòng.</summary>
    private static FolioRoomChargeRowDTO ToRow(ReservationRoom rr, Reservation reservation, Room? room, RoomChargeQuote quote) => new()
    {
        ReservationRoomId = rr.Id, ReservationId = rr.ReservationId, BookingReference = reservation.BookingReference, RoomCode = room?.Code, FloorId = room?.FloorId, RentalType = (byte)rr.RentalType,
        FolioReservationRoomId = reservation.AutoMoveToMain ? null : rr.Id, InTime = rr.ActualCheckInTime ?? rr.CheckInTime, ChargedToTime = quote.ChargedTo, Minutes = quote.Minutes, ChargedHours = quote.ChargedHours,
        Price = quote.Price, IsNET = quote.IsNet, TotalTax = quote.Amounts?.TotalTax ?? 0, TotalService = quote.Amounts?.TotalService ?? 0, TotalFirstTax = quote.Amounts?.TotalFirstTax, Total = quote.Amounts?.Total,
        PriceBasis = quote.PriceBasis, Notice = quote.Notice, RowCode = quote.RowCode, RowMessage = quote.RowMessage, Selectable = quote.RowCode is null && quote.Amounts is not null,
    };
}
