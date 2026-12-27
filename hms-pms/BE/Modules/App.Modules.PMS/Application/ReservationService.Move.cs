using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Đổi phòng — K06 <c>ChangeRoom</c> (F-06-06, TX-02), danh sách phòng đổi được và khối Lịch sử đổi phòng.</summary>
public partial class ReservationService
{
    /// <summary>Khoảng cần trống của phòng mới: từ ngày hệ thống tới ngày trả; ngày trả = ngày hệ thống ⇒ vẫn xét đúng ngày hệ thống (R-06-06-5).</summary>
    private static (DateTime From, DateTime To) MoveRange(ReservationRoom room, DateTime systemDate)
    {
        var from = systemDate.Date;
        var to = room.CheckOutTime > from.AddDays(1) ? room.CheckOutTime : from.AddDays(1);
        return (from, to);
    }

    /// <summary>
    /// Phần Tồn mà phòng-đơn ĐANG Ở sẽ chiếm ở LOẠI ĐÍCH khi đổi sang phòng khác loại (R-06-06-34, decisions #169 — review độc lập 2026-12-25 mục A1-2; cùng luật «không đủ phòng thì không cho» #95):
    /// [giờ nghiệp vụ hiện tại, mốc hết chiếm) — mốc hết chiếm = giờ trả dự kiến + đệm CF-17, ở quá hạn ⇒ 0:00 sau ngày hệ thống (<see cref="ReservationStockTimeline.HeldUntil(ReservationRoom, DateTime, TimeSpan)"/>, #107).
    /// Bắt đầu từ «bây giờ» chứ không từ giờ nhận: phần đã qua khách ở phòng CŨ, không dùng chỗ của loại đích. Thuê giờ ⇒ null (không chiếm Tồn — #95.1). Hàm thuần.
    /// </summary>
    private static (DateTime From, DateTime To)? MoveStockSpan(ReservationRoom room, DateTime businessNow, ReservationStockSettings settings)
    {
        if (room.RentalType == ERentalType.Hour)
            return null;
        var to = ReservationStockTimeline.HeldUntil(room, businessNow, settings.Buffer);
        return to > businessNow ? (businessNow, to) : null;
    }

    /// <summary>
    /// Loại phòng mà Tồn ĐANG đếm phòng-đơn (R-06-06-28) theo <see cref="ReservationStockTimeline.StockTypeOf"/> — MỘT luật với phép quét Tồn: loại của PHÒNG đang ở nếu phòng đó thuộc tập phòng của Tồn
    /// (đang Sử dụng, khu vực loại Hotel — <see cref="RentalRoomsAsync"/>), không thì loại đã đặt. Đổi sang phòng của ĐÚNG loại này không làm loại nào giữ thêm phòng-đơn ⇒ không kiểm Tồn (R-06-06-34). Chỉ đọc.
    /// </summary>
    private async Task<int> StockTypeOfAsync(ReservationRoom room, CancellationToken ct)
    {
        if (room.RoomId is not { } roomId)
            return room.RoomTypeId;
        return ReservationStockTimeline.StockTypeOf(room, (await RentalRoomsAsync(x => x.Id == roomId && x.Status, ct)).ToDictionary(x => x.Id, x => x.RoomTypeId));
    }

    /// <summary>
    /// Các loại phòng ĐÃ HẾT chỗ cho phần phòng-đơn sẽ chiếm khi đổi sang (R-06-06-34) — danh sách phòng đổi được lọc CÙNG luật lệnh ghi. MỘT lần đọc Tồn cho mọi loại đang Sử dụng (không N+1 theo loại);
    /// loại đã Ngừng không nằm trong lượt đọc chung (hiếm) ⇒ hỏi riêng từng loại. Loại mà Tồn đang đếm phòng-đơn (<paramref name="stockType"/>) và phòng-đơn thuê giờ ⇒ không lọc. Chỉ đọc.
    /// </summary>
    private async Task<HashSet<int>> MoveSoldOutTypesAsync(ReservationRoom current, IEnumerable<Room> free, int stockType, DateTime systemDate, Hotel hotel, CancellationToken ct)
    {
        var others = free.Select(x => x.RoomTypeId).Where(x => x != stockType).Distinct().ToList();
        var settings = ReservationStockSettings.Of(hotel);
        if (others.Count == 0 || MoveStockSpan(current, _availability.BusinessNow(systemDate), settings) is not { } span)
            return [];
        var stock = (await _availability.GetByWindowAsync(null, span.From, span.To - settings.Buffer, settings, ct)).ToDictionary(x => x.RoomTypeId, x => x.Available);
        foreach (var typeId in others.Where(x => !stock.ContainsKey(x)))
            stock[typeId] = (await _availability.GetByWindowAsync(typeId, span.From, span.To - settings.Buffer, settings, ct)).FirstOrDefault()?.Available ?? 0;
        return others.Where(x => stock.GetValueOrDefault(x) < 1).ToHashSet();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-06-5/6, -33, -34: phòng Sử dụng của khách sạn (mọi loại phòng cùng kiểu lưu trú / «Không lưu trú» với phòng đang ở) thuộc khu vực loại Hotel (cùng tập phòng của Tồn — <see cref="RentalRoomsAsync"/>, A-146), TRỪ phòng hiện tại, không khoá hiệu lực, không trùng lịch Booked / Checkin cho [ngày hệ thống, ngày trả) kèm đệm CF-17, không phòng-đơn Checkin khác; sắp Inspected → Clean → còn lại, rồi tầng / thứ tự / mã. Không ghi.</remarks>
    public async Task<APIResponse<ReservationEmptyRoomsDTO>> GetMoveRooms(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            var current = await FindRoomAsync(reservationRoomId, true, ct);
            if (current is null)
                return APIResponseWith<ReservationEmptyRoomsDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            if (current.Status != EReservationRoomStatus.Checkin)
                return APIResponseWith<ReservationEmptyRoomsDTO>.WithMessage(false, ReservationRules.MsgStateChanged);
            if (await _timeSystem.GetAsync(ct) is not { } system)
                return APIResponseWith<ReservationEmptyRoomsDTO>.WithMessage(false, ReservationRules.MsgNoSystemDate);

            var (from, to) = MoveRange(current, system.Date);
            var hotel = (await CurrentHotelAsync(ct))!;
            var rental = await RentalRoomsAsync(x => x.Status, ct);
            var stockType = ReservationStockTimeline.StockTypeOf(current, rental.ToDictionary(x => x.Id, x => x.RoomTypeId));   // từ tập đã nạp — không đọc lại khu vực + phòng (R-06-06-34)
            var candidates = rental.Where(x => x.Id != current.RoomId).ToList();
            var ids = candidates.Select(x => x.Id).ToList();
            var holders = ids.Count == 0 ? [] : await _reservationRooms.GetAllAsync(x => x.RoomId != null && ids.Contains(x.RoomId.Value) && x.Id != current.Id
                && (x.Status == EReservationRoomStatus.Booked || x.Status == EReservationRoomStatus.Checkin), ct);
            var blocked = await _availability.FindBlockedRoomIdsAsync(ids, from, to, system.Date, ct);   // MỘT lần đọc khoá phòng (không N+1)
            var free = new List<Room>();
            foreach (var room in candidates)
            {
                var mine = holders.Where(h => h.RoomId == room.Id).ToList();
                if (mine.Any(h => h.Status == EReservationRoomStatus.Checkin))
                    continue;
                if (mine.Any(h => ReservationRules.Overlaps(from, to, h.CheckInTime, h.CheckOutTime, hotel.CleaningBufferMinutes)))
                    continue;
                if (!blocked.Contains(room.Id))
                    free.Add(room);
            }

            var floorIds = free.Select(x => x.FloorId).Distinct().ToList();
            var floors = floorIds.Count == 0 ? [] : (await _floors.GetAllAsync(x => floorIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var zoneIds = free.Select(x => x.ZoneId).Distinct().ToList();
            var zones = zoneIds.Count == 0 ? [] : (await _zones.GetAllAsync(x => zoneIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            static int Rank(EHousekeepingStatus status) => status switch { EHousekeepingStatus.Inspected => 0, EHousekeepingStatus.Clean => 1, _ => 2 };
            // dev 2026-12-03 (review vệ tinh A — G3): loại phòng của phòng trống — hộp Đổi phòng chỉ hỏi «Cách tính giá» khi khác loại hiện tại (một lần đọc loại, không N+1).
            var typeIds = free.Select(x => x.RoomTypeId).Append(current.RoomTypeId).Distinct().ToList();
            var types = (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            bool NonLodging(int typeId) => types.GetValueOrDefault(typeId)?.IsNonLodging == true;
            // R-06-06-34: phòng KHÁC loại mà Tồn đang đếm phòng-đơn này chỉ hiện khi loại đó còn chỗ cho phần còn lại (phòng trống thật chưa đủ khi phòng-đơn Booked chưa xếp đã giữ hết) — cùng luật lệnh ghi.
            var soldOut = await MoveSoldOutTypesAsync(current, free, stockType, system.Date, hotel, ct);
            var hiddenByStock = free.Any(x => NonLodging(x.RoomTypeId) == NonLodging(current.RoomTypeId) && soldOut.Contains(x.RoomTypeId));
            var rooms = free
                .Where(x => NonLodging(x.RoomTypeId) == NonLodging(current.RoomTypeId))   // R-06-06-33: chỉ phòng cùng kiểu lưu trú / không lưu trú
                .Where(x => !soldOut.Contains(x.RoomTypeId))
                .OrderBy(x => Rank(x.HousekeepingStatus))
                .ThenBy(x => floors.TryGetValue(x.FloorId, out var floor) ? floor.Order : int.MaxValue).ThenBy(x => x.Order).ThenBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x => new ReservationEmptyRoomDTO
                {
                    RoomId = x.Id, Code = x.Code, FloorName = floors.TryGetValue(x.FloorId, out var f) ? f.Name : null, ZoneName = zones.GetValueOrDefault(x.ZoneId), HousekeepingStatus = x.HousekeepingStatus,
                    RoomTypeId = x.RoomTypeId, RoomTypeName = types.GetValueOrDefault(x.RoomTypeId)?.Name,
                }).ToList();
            return APIResponseWith<ReservationEmptyRoomsDTO>.StatusOk(new ReservationEmptyRoomsDTO
            {
                ReservationRoomId = current.Id, CurrentRoomId = current.RoomId, Rooms = rooms,
                // Rỗng CHỈ vì lọc Tồn (còn phòng trống thật nhưng loại đã bị đơn chưa xếp giữ hết) ⇒ câu riêng, để lễ tân không tưởng khách sạn hết phòng trống.
                Message = rooms.Count > 0 ? null : hiddenByStock ? ReservationEditRules.MsgMoveTypesSoldOut : "Không còn phòng trống cho khoảng còn lại",
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationEmptyRoomsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-06-31: các dòng <c>RoomMoveHistory</c> của phòng-đơn theo <c>MovedDate</c> tăng dần; phòng-đơn khách sạn khác / không còn ⇒ «Dữ liệu không tồn tại». Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ReservationRoomMoveDTO>>> GetRoomMoves(int reservationRoomId, CancellationToken ct = default)
    {
        try
        {
            if (await FindRoomAsync(reservationRoomId, true, ct) is null)
                return APIResponseWith<List<ReservationRoomMoveDTO>>.WithMessage(false, ReservationRules.MsgNotFound);
            var moves = (await _moves.GetAllAsync(x => x.ReservationRoomId == reservationRoomId, ct)).OrderBy(x => x.MovedDate).ThenBy(x => x.Id).ToList();
            var roomIds = moves.SelectMany(x => new[] { x.FromRoomId, x.ToRoomId }).Distinct().ToList();
            var codes = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
            var typeIds = moves.SelectMany(x => new[] { x.FromRoomTypeId, x.ToRoomTypeId }).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
            var types = typeIds.Count == 0 ? [] : (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            var rows = moves.Select(x => new ReservationRoomMoveDTO
            {
                Id = x.Id, ReservationRoomId = x.ReservationRoomId, FromRoomId = x.FromRoomId, FromRoomCode = codes.GetValueOrDefault(x.FromRoomId), ToRoomId = x.ToRoomId, ToRoomCode = codes.GetValueOrDefault(x.ToRoomId),
                FromRoomTypeName = x.FromRoomTypeId is { } a ? types.GetValueOrDefault(a) : null, ToRoomTypeName = x.ToRoomTypeId is { } b ? types.GetValueOrDefault(b) : null,
                MovedDate = x.MovedDate, MovedDateSystem = x.MovedDateSystem, Reason = x.Reason, CreatedUser = x.CreatedUser,
            }).ToList();
            return APIResponseWith<List<ReservationRoomMoveDTO>>.StatusOk(rows);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationRoomMoveDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K06 (R-06-06-3…32): lý do bắt buộc (≤ 500); TX-02 { khoá chia sẻ <c>TimeSystem</c> → applock tồn (A-109) → khoá độc quyền <c>Room</c> cũ + mới (Id tăng dần) → khoá độc quyền <c>Reservation</c>
    /// → khoá độc quyền <c>ReservationRoom</c> (A-146: Reservation TRƯỚC ReservationRoom như K05 / K07 / Folio A-136)
    /// → <c>ExpectedStatus</c> 3 + <c>ExpectedRoomId</c> (<c>ERR-STATE</c>) → phòng mới: cùng khách sạn, Sử dụng, khác phòng cũ (<c>SAME_ROOM</c>), không khoá hiệu lực, không phòng-đơn Checkin khác, không trùng lịch Booked (<c>ERR-ROOM</c>)
    /// → phòng mới khác loại Tồn đang đếm phòng-đơn: Tồn THẬT của loại ĐÍCH cho phần còn lại (<c>HET_PHONG</c> ô <c>RoomId</c>, R-06-06-34; thuê giờ không kiểm)
    /// → thuê giờ khác loại: tra thử bảng giá giờ (<c>THIEU_MOC_GIO</c>); thuê ngày khác loại: <c>PriceMode</c> BẮT BUỘC 0 / 1 (thiếu ⇒ lỗi ô, lessons #13, A-146), 1 ⇒ giá VW-08 từ ngày hệ thống (<c>THIEU_GIA</c>) }. KHÔNG <c>ExpectedDate</c> (R-06-06-32).
    /// [Side-effect] INSERT MỘT <c>RoomMoveHistory</c>; UPDATE <c>RoomId</c> + <c>RoomTypeId</c> + <c>UpdatedDate/User</c> (KHÔNG <c>StatusDateSystem</c> / <c>PrevStatusDateSystem</c> / <c>StatusChangedAt</c>);
    /// dòng giá hiệu lực ≥ ngày hệ thống đổi <c>RoomId</c> (+ <c>Price</c>); nhật ký <c>ChangeRoom</c>; EV-04. KHÔNG ghi <c>Transaction</c>, <c>Room.HousekeepingStatus</c>. Vỡ <c>UX_ReservationRoom_RoomId_Checkin</c> ⇒ <c>ERR-ROOM</c>.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoom(ChangeRoomCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunChangeRoomAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunChangeRoomAsync(string requestId, ChangeRoomCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.RoomId is not > 0)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), "Bạn chưa chọn phòng mới");
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (ReservationEditRules.CheckReason(model.Reason, true, out var reason) is { } reasonError)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, reasonError);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        await _rowLock.LockAvailabilityAsync(timeout, ct);
        await _rowLock.LockRoomsAsync(new[] { model.RoomId.Value, before.RoomId ?? 0, model.ExpectedRoomId ?? 0 }.Where(x => x > 0).Distinct().ToList(), RowLockMode.Exclusive, timeout, ct);
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;   // đọc lại DƯỚI khoá
        if (room.Status != EReservationRoomStatus.Checkin || model.ExpectedStatus != EReservationRoomStatus.Checkin || model.ExpectedRoomId != room.RoomId || room.RoomId is not { } oldRoomId)
            return State<ReservationRoomSaveResultDTO>();
        var targetId = model.RoomId.Value;
        if (targetId == oldRoomId)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), ReservationEditRules.MsgSameRoom);

        await _rooms.RequireSameHotelAsync(targetId, ct);
        var target = await _rooms.FirstOrDefaultAsync(x => x.Id == targetId, cancellationToken: ct);
        if (target is null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeHotelMismatch, ReservationRules.MsgRoomOtherHotel);
        if (!target.Status)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeRoomUnavailable, string.Format(ReservationRules.MsgRoomInactive, target.Code));
        var (from, to) = MoveRange(room, systemDate);
        if (await _availability.FindBlockAsync(target.Id, from, to, systemDate, ct) is { } block)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeRoomUnavailable,
                string.Format(ReservationRules.MsgRoomBlocked, target.Code, block.Reason, ReservationRules.ShowDate(from), ReservationRules.ShowDate(to)));
        var hotel = (await CurrentHotelAsync(ct))!;
        var businessNow = _availability.BusinessNow(systemDate);   // đọc giờ nghiệp vụ MỘT lần, dùng CHUNG cho INV-15 và quét Tồn loại đích (cùng mẫu decisions #108, #116 W3)
        if (await _reservationRooms.FirstOrDefaultAsync(x => x.RoomId == target.Id && x.Status == EReservationRoomStatus.Checkin && x.Id != room.Id, cancellationToken: ct) is not null
            || await _availability.FindConflictAsync(target.Id, from, to, room.Id, hotel.CleaningBufferMinutes, businessNow, ct) is not null)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeErrRoom, ReservationRules.MsgRoomTaken);   // R-06-06-24, -26

        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, cancellationToken: ct))!;
        var oldTypeId = room.RoomTypeId;
        var typeChanged = target.RoomTypeId != oldTypeId;
        var newType = await _roomTypes.FirstOrDefaultAsync(x => x.Id == target.RoomTypeId, cancellationToken: ct);
        var oldType = await _roomTypes.FirstOrDefaultAsync(x => x.Id == oldTypeId, cancellationToken: ct);
        // [Guard] Đổi qua lại giữa phòng lưu trú và phòng «Không lưu trú» → chặn dưới ô Phòng mới, không ghi (R-06-06-33).
        if ((oldType?.IsNonLodging == true) != (newType?.IsNonLodging == true))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomId), ReservationEditRules.MsgAcrossLodging);
        // [Guard] Tồn THẬT của loại ĐÍCH (R-06-06-34, decisions #169 — review độc lập 2026-12-25 mục A1-2; «không đủ phòng thì không cho» #95): phòng đích trống thật CHƯA đủ khi phòng-đơn Booked
        // chưa xếp cùng loại đã giữ hết chỗ. Chỉ kiểm khi lệnh làm loại đích GIỮ THÊM một phòng-đơn (loại Tồn đang đếm phòng-đơn này ≠ loại đích); chính phòng-đơn đang được đếm ở loại CŨ nên không tự chồng.
        // Dưới applock tồn của lệnh, TRƯỚC lần ghi đầu (lessons #26); thiếu ⇒ HET_PHONG ô RoomId, không ghi, không lưu theo RequestId. Thuê giờ ⇒ không kiểm (#95.1).
        var stockSettings = ReservationStockSettings.Of(hotel);
        if (target.RoomTypeId != await StockTypeOfAsync(room, ct) && MoveStockSpan(room, businessNow, stockSettings) is { } stockSpan)
        {
            var shownTo = stockSpan.To > room.CheckOutTime + stockSettings.Buffer ? stockSpan.To : room.CheckOutTime;   // quá hạn ⇒ «đến» ngày sau ngày hệ thống (giữ đêm ngày hệ thống — như hoàn tác Check-out)
            if (await StockCheckAsync(target.RoomTypeId, newType?.Name, [stockSpan], systemDate, shownTo, nameof(model.RoomId), stockSettings, businessNow, ct) is { } shortage)
                return NoRooms<ReservationRoomSaveResultDTO>(shortage);
        }

        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
        var changes = new List<PriceChange>();
        if (typeChanged && room.RentalType == ERentalType.Hour)
        {
            var hour = await QuoteAsync(hotel.Id, target.RoomTypeId, reservation.PartnerGroupId, ERentalType.Hour, systemDate, systemDate, hotel.MinutesBlock, ct);
            if (hour.MissingCode is not null)
                return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingTier,
                    $"Chưa có bảng giá giờ cho {newType?.Name}, {group?.Name}. Thêm bảng giá giờ ở Bảng giá rồi đổi phòng lại.");   // R-06-06-22
        }
        else if (typeChanged && model.PriceMode is not (0 or 1))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.PriceMode), "Chọn cách tính giá");   // thuê ngày khác loại: client bỏ trường KHÔNG được lặng lẽ giữ giá (lessons #13, A-146)
        else if (typeChanged && model.PriceMode == 1)
        {
            var (priced, missing) = await RepriceAsync(room, hotel.Id, target.RoomTypeId, reservation.PartnerGroupId, systemDate, newType?.Name, group?.Name, ct);
            if (priced is null)
                return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingPrice, missing!);
            changes = priced;
        }

        // ── Ghi (TX-02) ──
        var now = AppClock.Now;
        var oldRoom = await _rooms.FirstOrDefaultAsync(x => x.Id == oldRoomId, cancellationToken: ct);
        await LogAsync(reservation.Id, $"ChangeRoom: phòng {oldRoom?.Code} {PmsText.RoomMark(room.Id)} của đơn {reservation.BookingReference}: Phòng: {ChangeLogText.Quote(oldRoom?.Code)} → {ChangeLogText.Quote(target.Code)}"
            + (typeChanged ? $"; Loại phòng: {ChangeLogText.Quote(oldType?.Name)} → {ChangeLogText.Quote(newType?.Name)}" : string.Empty)
            + $"; lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
        if (changes.Any(c => c.Old != c.New))
            await LogAsync(reservation.Id, $"ChangeRoom: phòng {target.Code} {PmsText.RoomMark(room.Id)}: giá " + string.Join(", ", changes.Where(c => c.Old != c.New)
                .Select(c => $"{ReservationRules.ShowDate(c.Row.Date)} {ReservationEditRules.Money(c.Old)} → {ReservationEditRules.Money(c.New)}")));
        await _moves.AddAsync(new RoomMoveHistory
        {
            ReservationRoomId = room.Id, FromRoomId = oldRoomId, ToRoomId = target.Id, FromRoomTypeId = oldTypeId, ToRoomTypeId = target.RoomTypeId,
            MovedDate = now, MovedDateSystem = DateOnly.FromDateTime(systemDate), Reason = reason!, CreatedDate = now, CreatedUser = _currentUser.UserId,
        }, ct);
        await _moves.SaveChangesAsync(ct);

        room.RoomId = target.Id;
        room.RoomTypeId = target.RoomTypeId;
        room.UpdatedDate = now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);   // UX_ReservationRoom_RoomId_Checkin: chốt cuối (R-06-06-25)

        var repriced = changes.ToDictionary(x => x.Row.Id);   // đọc lại MỘT lần, gộp giá mới theo Id (không gắn hai thể hiện cùng khoá vào DbContext)
        foreach (var row in await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective && x.Date >= systemDate.Date, ct))
        {
            if (repriced.TryGetValue(row.Id, out var change))
            {
                row.Price = change.New;
                row.IsNET = change.IsNET;
            }

            row.RoomId = target.Id;   // R-06-06-17: đêm trước ngày hệ thống GIỮ phòng cũ
            _prices.Update(row);
        }

        await _prices.SaveChangesAsync(ct);
        await _events.PublishAsync(new ReservationRoomMovedEvent(hotel.Id, reservation.Id, room.Id, oldRoomId, target.Id, oldTypeId, target.RoomTypeId, now), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId };
        if (!target.HousekeepingStatus.Equals(EHousekeepingStatus.Clean) && !target.HousekeepingStatus.Equals(EHousekeepingStatus.Inspected))
            result.Warnings.Add($"Phòng {target.Code} chưa sạch (trạng thái buồng phòng: {target.HousekeepingStatus.ToDisplayName()})");
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }
}
