using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// B2 — SỬA GIÁ THEO ĐÊM (F-06-04 R-06-04-17 ĐỔI 2026-12-03 theo dev, UI-06-01-14; quyền <c>EditRoomPrice</c> = M06-F04-EDIT_ROOM_PRICE, nhạy cảm): nhiều (phòng-đơn, đêm, giá) trong MỘT lệnh,
/// giá tay (IsNET + IsManual) hoặc «tra lại bảng giá» (VW-08 theo nhóm nguồn khách hiện tại, IsManual = false). Chỉ đêm <c>Date</c> ≥ ngày hệ thống VÀ chưa có tiền phòng hiệu lực (VW-06), phòng-đơn
/// Booked / Checkin thuê ngày. MỘT lý do cho cả lần lưu; nhật ký TỪNG đêm kèm lý do; RequestId chống lặp; Expected* chống ghi đè (R-06-04-7, A-146) dưới chuỗi khoá TimeSystem (S) → Reservation (X) → ReservationRoom (X, Id tăng dần).
/// Xem trước dùng CÙNG hàm lập kế hoạch, không khoá, không ghi.
/// </summary>
public partial class ReservationService
{
    /// <summary>Một dòng giá sẽ ghi (kế hoạch đã kiểm xong, chưa ghi).</summary>
    private sealed record PriceWrite(ReservationRoomPrice Row, ReservationRoom Room, decimal NewPrice, bool? NewIsNet, bool NewIsManual);

    /// <summary>Kết quả lập kế hoạch: DTO cho giao diện + dòng sẽ ghi + phòng-đơn đã đọc.</summary>
    private sealed record PricePlan(ReservationRoomPricesResultDTO Result, List<PriceWrite> Writes, Dictionary<int, ReservationRoom> Rooms);

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-04-17 ĐỔI 2026-12-03 (Xem trước): KHÔNG khoá, KHÔNG ghi; liệt kê đêm sẽ đổi + chênh lệch, đêm bị loại (khoá — CÙNG lý do của lưới B1), đêm «tra lại bảng giá» thiếu giá VW-08.</remarks>
    public async Task<APIResponse<ReservationRoomPricesResultDTO>> PreviewRoomPrices(EditRoomPricesCommand model, CancellationToken ct = default)
    {
        try
        {
            if (CheckPriceInput(model, forSave: false) is { } inputError)
                return inputError;
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == model.ReservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationRoomPricesResultDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var (plan, error) = await PlanRoomPricesAsync(reservation, model, systemDate, ct);
            if (error is not null)
                return APIResponseWith<ReservationRoomPricesResultDTO>.WithMessage(false, error, nameof(model.Items));
            return APIResponseWith<ReservationRoomPricesResultDTO>.StatusOk(plan!.Result);
        }
        catch (HotelAccessDeniedException)
        {
            return APIResponseWith<ReservationRoomPricesResultDTO>.WithMessage(false, ReservationRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationRoomPricesResultDTO>(ex); }
    }

    /// <inheritdoc />
    public Task<APIResponse<ReservationRoomPricesResultDTO>> EditRoomPrices(EditRoomPricesCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomPricesResultDTO>(model.RequestId, (requestId, timeout) => RunEditRoomPricesAsync(requestId, model, timeout, ct), null, ct);

    /// <summary>
    /// Hàm làm gì: thân giao dịch của EditRoomPrices — kiểm MỌI điều kiện trước lần ghi đầu (lessons #26), rồi ghi nhật ký từng đêm, ghi giá, đóng dấu phòng-đơn, lưu kết quả theo RequestId.
    /// Tham số: mã yêu cầu đã chuẩn hoá, lệnh, thời hạn khoá, token huỷ. Trả về: Attempt (OK / từ chối / ERR-STATE). Tác dụng phụ: khoá hàng, ghi <c>ReservationRoomPrice</c>, <c>ReservationRoom</c>, <c>adm.Log</c>, <c>CommandRequest</c>.
    /// </summary>
    private async Task<Attempt<ReservationRoomPricesResultDTO>> RunEditRoomPricesAsync(string requestId, EditRoomPricesCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (CheckPriceInput(model, forSave: true) is { } inputError)
            return new Attempt<ReservationRoomPricesResultDTO>(inputError);
        ReservationEditRules.CheckReason(model.Reason, true, out var reason);

        // ── Khoá: TimeSystem (S) → Reservation (X) → ReservationRoom (X, Id tăng dần) — A-146 ──
        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomPricesResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomPricesResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        if (!await _rowLock.LockReservationAsync(model.ReservationId, timeout, ct))
            return Stop<ReservationRoomPricesResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == model.ReservationId, false, ct);
        if (reservation is null)
            return Stop<ReservationRoomPricesResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        foreach (var id in model.Items.Select(x => x.ReservationRoomId).Distinct().Order())
            if (!await _rowLock.LockReservationRoomAsync(id, timeout, ct))
                return Stop<ReservationRoomPricesResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);

        // ── Đọc lại DƯỚI khoá + kế hoạch ──
        var (plan, error) = await PlanRoomPricesAsync(reservation, model, systemDate, ct);
        if (error is not null)
            return StopAt<ReservationRoomPricesResultDTO>(nameof(model.Items), error);
        foreach (var item in model.Items)
        {
            var room = plan!.Rooms[item.ReservationRoomId];
            if (room.Status != item.ExpectedStatus || !ReservationEditRules.SameStamp(item.ExpectedUpdatedDate, room.UpdatedDate))
                return State<ReservationRoomPricesResultDTO>();   // người khác đã sửa phòng-đơn sau khi lưới nạp ⇒ ERR-STATE, KHÔNG ghi đè im lặng (R-06-04-7)
        }

        var result = plan!.Result;
        if (result.Excluded.Count > 0)
            return Refuse(ReservationPriceGridRules.CodeNightLocked, ReservationPriceGridRules.MsgNightLocked, result);   // không lưu nửa vời — hộp hiện lại danh sách mới
        if (result.MissingRate.Count > 0)
            return Refuse(ReservationRules.CodeMissingPrice, string.Join(Environment.NewLine, result.MissingRate.Take(ReservationRules.MaxMissingNights).Select(x => x.Message)), result);
        if (plan.Writes.Count == 0)
            return Stop<ReservationRoomPricesResultDTO>(ReservationPriceGridRules.CodeNoChange, ReservationPriceGridRules.MsgNoChange);

        // ── Ghi: nhật ký TRƯỚC (một dòng mỗi đêm, MỘT lần lưu — AddLogsAsync), rồi giá, rồi đóng dấu phòng-đơn ──
        var quotedReason = ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength);
        var names = await PmsRoomLabels.LoadAsync(plan.Rooms.Values, _rooms, _roomTypes, ct);
        var lines = result.Changes.Select(c =>
            $"EditRoomPrice: {names.Room(c.ReservationRoomId)} {PmsText.RoomMark(c.ReservationRoomId)}: giá {ReservationRules.ShowDate(c.Date)}: {ChangeLogText.Quote(ReservationEditRules.Money(c.OldPrice))} → {ChangeLogText.Quote(ReservationEditRules.Money(c.NewPrice))}"
            + $" ({(c.Source == ReservationPriceGridRules.SourceManual ? "giá tay, đã gồm thuế phí" : "tra lại bảng giá")}), lý do {quotedReason}").ToList();

        var now = AppClock.Now;
        var touched = plan.Writes.Select(x => x.Room).DistinctBy(x => x.Id).ToList();
        var manualLeft = await ManualNightsAfterAsync(touched.Select(x => x.Id).ToList(), plan.Writes, ct);
        foreach (var room in touched.Where(x => !x.IsDefaultPrice && !manualLeft.Contains(x.Id)))
            lines.Add($"EditRoomPrice: {names.Room(room.Id)} {PmsText.RoomMark(room.Id)}: Theo bảng giá: {ChangeLogText.Quote("Không")} → {ChangeLogText.Quote("Có")} (mọi đêm đã theo bảng giá), lý do {quotedReason}");
        await LogManyAsync(reservation.Id, lines);

        foreach (var write in plan.Writes)
        {
            write.Row.Price = write.NewPrice;
            write.Row.IsNET = write.NewIsNet;
            write.Row.IsManual = write.NewIsManual;
            _prices.Update(write.Row);
        }

        await _prices.SaveChangesAsync(ct);
        foreach (var room in touched)
        {
            if (!room.IsDefaultPrice && !manualLeft.Contains(room.Id))
            {
                room.IsDefaultPrice = true;   // phòng-đơn quay về bảng giá — cờ HIỂN THỊ (decisions #86); đêm thêm về sau LUÔN tra VW-08 bất kể cờ (decisions #97)
                room.Price = 0;
            }

            room.UpdatedDate = now;   // dấu phiên bản mới — lưới / hộp khác đang mở sẽ nhận ERR-STATE khi ghi (R-06-04-7)
            room.UpdatedUser = _currentUser.UserId;
            _reservationRooms.Update(room);
        }

        await _reservationRooms.SaveChangesAsync(ct);

        result.ResultCode = CommandRequestGuard.CodeOk;
        var slim = new ReservationRoomPricesResultDTO { ReservationId = result.ReservationId, SystemDate = result.SystemDate, Diff = result.Diff, ChangedNights = result.ChangedNights, ChangedRooms = result.ChangedRooms };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(slim), ct);   // chỉ số tổng (tới 5000 đêm) — gửi lại cùng RequestId ⇒ ERR-DUP với số tổng, giao diện nạp lại lưới
        return Done(result);
    }

    /// <summary>Từ chối KÈM danh sách (đêm bị loại / thiếu giá) — không ghi, KHÔNG lưu theo RequestId (người dùng sửa rồi gửi lại cùng ý định).</summary>
    private static Attempt<ReservationRoomPricesResultDTO> Refuse(string code, string message, ReservationRoomPricesResultDTO data)
    {
        data.ResultCode = code;
        var response = APIResponseWith<ReservationRoomPricesResultDTO>.WithMessage(false, message);
        response.Data = data;
        return new Attempt<ReservationRoomPricesResultDTO>(response);
    }

    /// <summary>
    /// Hàm làm gì: kiểm hình dạng lệnh TRƯỚC khi đọc CSDL — rỗng, trùng, vượt trần, giá sai; khi Lưu thêm RequestId (do RunWriteAsync), lý do, ExpectedStatus từng phòng-đơn.
    /// Trả về: phản hồi lỗi theo ô, hoặc null khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    private static APIResponse<ReservationRoomPricesResultDTO>? CheckPriceInput(EditRoomPricesCommand model, bool forSave)
    {
        APIResponse<ReservationRoomPricesResultDTO> Fail(string code, string message, string field)
        {
            var response = APIResponseWith<ReservationRoomPricesResultDTO>.WithMessage(false, message, field);
            response.Data = new ReservationRoomPricesResultDTO { ReservationId = model.ReservationId, ResultCode = code };
            return response;
        }

        var items = model.Items ?? [];
        if (items.Count == 0 || items.Any(x => x.Nights is not { Count: > 0 }))
            return Fail(ReservationPriceGridRules.CodeInputInvalid, ReservationPriceGridRules.MsgEmpty, nameof(model.Items));
        if (items.Count > ReservationPriceGridRules.MaxRooms || items.Sum(x => x.Nights.Count) > ReservationPriceGridRules.MaxCells)
            return Fail(ReservationRules.CodeErrLimit, ReservationPriceGridRules.MsgTooMany, nameof(model.Items));
        if (items.Select(x => x.ReservationRoomId).Distinct().Count() != items.Count || items.Any(x => x.Nights.Select(n => n.Date.Date).Distinct().Count() != x.Nights.Count))
            return Fail(ReservationPriceGridRules.CodeInputInvalid, ReservationPriceGridRules.MsgDuplicateNight, nameof(model.Items));
        if (items.SelectMany(x => x.Nights).Any(n => n.Price is { } p && !ReservationPriceGridRules.PriceValid(p)))
            return Fail(ReservationPriceGridRules.CodePriceInvalid, ReservationPriceGridRules.MsgPriceInvalid, nameof(model.Items));
        if (!forSave)
            return null;
        if (ReservationEditRules.CheckReason(model.Reason, true, out _) is { } reasonError)
            return Fail(ReservationEditRules.CodeReasonRequired, reasonError, nameof(model.Reason));
        if (items.Any(x => x.ExpectedStatus is null))
            return Fail(ReservationEditRules.CodeErrState, ReservationRules.MsgStateChanged, "ExpectedStatus");
        return null;
    }

    /// <summary>
    /// Hàm làm gì: lập kế hoạch sửa giá (dùng CHUNG cho Xem trước và Lưu): đọc phòng-đơn (phải thuộc đơn), dòng giá hiệu lực, đêm đã có tiền phòng (VW-06 MỘT lần), giá bảng VW-08 (MỘT lần
    /// cho mọi loại phòng / khoảng đêm cần «tra lại»). Mỗi đêm: khoá ⇒ Excluded (lý do như lưới B1, đêm không có dòng giá ⇒ NOT_IN_STAY); tra lại mà thiếu giá ⇒ MissingRate; không đổi gì ⇒ bỏ.
    /// Trả về: kế hoạch hoặc câu lỗi (phòng-đơn không thuộc đơn). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(PricePlan? Plan, string? Error)> PlanRoomPricesAsync(Reservation reservation, EditRoomPricesCommand model, DateTime? systemDate, CancellationToken ct)
    {
        var roomIds = model.Items.Select(x => x.ReservationRoomId).Distinct().ToList();
        var rooms = (await _reservationRooms.GetAllAsync(x => roomIds.Contains(x.Id) && x.ReservationId == reservation.Id, ct)).ToDictionary(x => x.Id);
        if (rooms.Count != roomIds.Count)
            return (null, ReservationPriceGridRules.MsgRoomNotInReservation);

        var physicalIds = rooms.Values.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var codes = physicalIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => physicalIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        string? CodeOf(ReservationRoom room) => room.RoomId is { } id ? codes.GetValueOrDefault(id) : null;

        var prices = (await _prices.GetAllAsync(x => roomIds.Contains(x.ReservationRoomId) && x.IsEffective, ct)).ToDictionary(x => (x.ReservationRoomId, x.Date.Date));
        var charged = await _folioBalance.GetChargedNightsAsync(reservation.Id, roomIds, ct);

        // Phân loại từng đêm trước (khoá / không có dòng / sửa được) để biết đêm nào cần tra bảng giá.
        var result = new ReservationRoomPricesResultDTO { ReservationId = reservation.Id, SystemDate = systemDate };
        var editable = new List<(ReservationRoom Room, ReservationRoomPrice Row, decimal? Price)>();
        foreach (var item in model.Items)
        {
            var room = rooms[item.ReservationRoomId];
            var posted = charged.GetValueOrDefault(room.Id);
            foreach (var night in item.Nights.OrderBy(x => x.Date))
            {
                var date = night.Date.Date;
                prices.TryGetValue((room.Id, date), out var row);
                var reasonCode = ReservationPriceGridRules.CellLock(room.Status, room.RentalType, date, systemDate, posted?.Contains(date) == true);
                if (reasonCode == ReservationPriceGridRules.LockNone && row is null)
                    reasonCode = ReservationPriceGridRules.LockNotInStay;
                if (reasonCode != ReservationPriceGridRules.LockNone)
                {
                    result.Excluded.Add(new ReservationRoomPriceExcludedDTO
                    {
                        ReservationRoomId = room.Id, RoomCode = CodeOf(room), Date = date, Reason = reasonCode, Message = ReservationPriceGridRules.LockMessage(reasonCode, date, systemDate),
                    });
                    continue;
                }

                editable.Add((room, row!, night.Price));
            }
        }

        // VW-08 MỘT lần cho mọi (loại phòng, đêm) cần «tra lại bảng giá» (không N+1).
        var lookups = editable.Where(x => x.Price is null).ToList();
        var rates = new Dictionary<(int TypeId, DateTime Date), DayPriceRangeRow>();
        var typeNames = new Dictionary<int, string>();
        string? groupName = null;
        if (lookups.Count > 0)
        {
            var typeIds = lookups.Select(x => x.Room.RoomTypeId).Distinct().ToList();
            var range = await _dayPrices.GetDayPriceRangeAsync(new DayPriceRangeQuery(reservation.HotelId, typeIds, reservation.PartnerGroupId,
                lookups.Min(x => x.Row.Date.Date), lookups.Max(x => x.Row.Date.Date)), ct);
            if (range.IsAccepted)
                foreach (var cell in range.Rows)
                    rates[(cell.RoomTypeId, cell.Date.Date)] = cell;
            typeNames = (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            groupName = (await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct))?.Name;
        }

        var writes = new List<PriceWrite>();
        foreach (var (room, row, price) in editable)
        {
            decimal newPrice;
            bool? newNet;
            bool manual;
            if (price is { } typed)
            {
                (newPrice, newNet, manual) = (typed, true, true);   // giá nhập tay LUÔN đã gồm thuế phí (BR-M06-204)
            }
            else if (rates.GetValueOrDefault((room.RoomTypeId, row.Date.Date)) is { Price: { } rate } found)
            {
                (newPrice, newNet, manual) = (rate, found.IsNET, false);
            }
            else
            {
                result.MissingRate.Add(new ReservationRoomPriceExcludedDTO
                {
                    ReservationRoomId = room.Id, RoomCode = CodeOf(room), Date = row.Date.Date, Reason = ReservationRules.CodeMissingPrice,
                    Message = $"Chưa có giá của loại phòng {typeNames.GetValueOrDefault(room.RoomTypeId)}, nhóm đối tác {groupName}, đêm {ReservationRules.ShowDate(row.Date)}. Cập nhật bảng giá hoặc nhập giá thủ công.",
                });
                continue;
            }

            if (newPrice == row.Price && newNet == row.IsNET && manual == row.IsManual)
                continue;   // không đổi gì ⇒ không ghi, không nhật ký
            writes.Add(new PriceWrite(row, room, newPrice, newNet, manual));
            result.Changes.Add(new ReservationRoomPriceChangeDTO
            {
                ReservationRoomId = room.Id, RoomCode = CodeOf(room), Date = row.Date.Date, OldPrice = row.Price, NewPrice = newPrice, OldIsManual = row.IsManual, IsNET = newNet,
                Source = manual ? ReservationPriceGridRules.SourceManual : ReservationPriceGridRules.SourceRate,
            });
        }

        result.Diff = result.Changes.Sum(x => x.NewPrice - x.OldPrice);
        result.ChangedNights = result.Changes.Count;
        result.ChangedRooms = result.Changes.Select(x => x.ReservationRoomId).Distinct().Count();
        return (new PricePlan(result, writes, rooms), null);
    }

    /// <summary>Phòng-đơn (trong <paramref name="roomIds"/>) CÒN đêm hiệu lực giá tay sau khi áp <paramref name="writes"/> — để đưa phòng-đơn giá tay về bảng giá khi không còn đêm tay nào (decisions #86).</summary>
    private async Task<HashSet<int>> ManualNightsAfterAsync(List<int> roomIds, IReadOnlyCollection<PriceWrite> writes, CancellationToken ct)
    {
        var after = writes.ToDictionary(x => x.Row.Id, x => x.NewIsManual);
        var rows = await _prices.GetAllAsync(x => roomIds.Contains(x.ReservationRoomId) && x.IsEffective, ct);
        return rows.Where(x => after.TryGetValue(x.Id, out var manual) ? manual : x.IsManual).Select(x => x.ReservationRoomId).ToHashSet();
    }

    /// <summary>Ghi NHIỀU dòng nhật ký dưới ĐƠN CHA trong MỘT lần lưu (A-67; một dòng mỗi đêm đổi giá — R-06-04-17).</summary>
    private Task LogManyAsync(int reservationId, IReadOnlyCollection<string> texts)
    {
        var id = reservationId.ToString(CultureInfo.InvariantCulture);
        return _logService.AddLogsAsync(texts.Select(text => new LogLine("Reservation", id, text)).ToList());
    }
}
