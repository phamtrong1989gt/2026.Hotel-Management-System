using PTCore.Application;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Ba thao tác NHẠY CẢM của F-06-04 (mỗi thao tác một quyền, lý do bắt buộc — CR-13): đổi nhóm nguồn khách, đổi đối tác, đổi loại phòng. TX-01.</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-16: lý do bắt buộc (≤ 500); TX-01 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> → khoá độc quyền <c>Reservation</c> → <c>Expected*</c> → đơn có phòng-đơn Checkout ⇒ <c>PRICE_GROUP_LOCKED</c>
    /// → nhóm cùng khách sạn (<c>HOTEL_MISMATCH</c>) → khoá các <c>ReservationRoom</c> Booked / Checkin theo Id tăng dần → tính lại giá VW-08 CHỈ dòng ≥ ngày hệ thống, giá bảng, thuê ngày, trừ đêm đã có tiền phòng (VW-06); thiếu ⇒ <c>THIEU_GIA</c> }.
    /// [Side-effect] UPDATE <c>Reservation.PartnerGroupId</c> + <c>UpdatedDate/User</c>, <c>ReservationRoomPrice.Price</c> / <c>IsNET</c>; nhật ký nhóm trước / sau + giá trước / sau mỗi phòng-đơn; EV-20 <c>DOI_NHOM_NGUON_KHACH</c> mỗi phòng-đơn bị ảnh hưởng. Giao dịch tiền KHÔNG đổi.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> ChangePriceGroup(ChangeReservationPriceGroupCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId,
            (requestId, timeout) => RunRegroupAsync(requestId, model.ReservationId, model.ExpectedStatus, model.ExpectedUpdatedDate, model.ExpectedDate, model.Reason, null, model.PartnerGroupId, true, timeout, ct), null, ct);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-18: như đổi nhóm, thêm: đơn có phòng-đơn Checkout ⇒ <c>PARTNER_LOCKED</c>; đơn TỪNG có giao dịch Receivable (VW-06 <c>EverHadReceivable</c>) ⇒ <c>PARTNER_HAS_RECEIVABLE</c>; đối tác đang Sử dụng cùng khách sạn;
    /// <c>PartnerGroupId</c> theo nhóm của đối tác mới, tính lại giá như đổi nhóm.
    /// ĐỔI 2026-12-04 theo dev (GỘP với đổi nhóm — decisions #100): lệnh nhận thêm <c>PartnerGroupId</c> (ô Nhóm đối tác chọn TRƯỚC); đối tác KHÔNG thuộc nhóm đã chọn ⇒ <c>PARTNER_NOT_IN_GROUP</c> (như Tạo đơn #84);
    /// nhóm của đơn đổi (nhóm của đối tác mới ≠ nhóm hiện tại) mà người gọi không giữ thêm quyền <c>ChangePriceGroup</c> ⇒ <c>NOT_ALLOWED</c> (kiểm TRƯỚC mọi lần ghi). Chỉ đổi đối tác cùng nhóm ⇒ KHÔNG tính lại giá.
    /// [Side-effect] UPDATE <c>PartnerId</c>, <c>PartnerGroupId</c>, giá; nhật ký <c>PartnerId</c> trước / sau (INV-21) + <c>PartnerGroupId</c> trước / sau kèm số đêm tính lại; EV-20 <c>DOI_DOI_TAC</c>.
    /// </remarks>
    public Task<APIResponse<ReservationSaveResultDTO>> ChangePartner(ChangeReservationPartnerCommand model, bool canChangePriceGroup, CancellationToken ct = default)
        => RunWriteAsync<ReservationSaveResultDTO>(model.RequestId,
            (requestId, timeout) => RunRegroupAsync(requestId, model.ReservationId, model.ExpectedStatus, model.ExpectedUpdatedDate, model.ExpectedDate, model.Reason, model.PartnerId, model.PartnerGroupId, canChangePriceGroup, timeout, ct), null, ct);

    /// <summary>
    /// Thân chung của đổi nhóm (<paramref name="partnerId"/> trống) và đổi đối tác (<paramref name="partnerId"/> có giá trị; <paramref name="groupId"/> = nhóm đã chọn ở ô 1, trống = nhóm của đối tác).
    /// <paramref name="canChangeGroup"/> = người gọi được đổi nhóm của đơn (quyền ChangePriceGroup — dev 2026-12-04).
    /// </summary>
    private async Task<Attempt<ReservationSaveResultDTO>> RunRegroupAsync(string requestId, int reservationId, EReservationRoomStatus? expectedStatus, DateTime? expectedUpdated, string? expectedDate,
        string? rawReason, int? partnerId, int? groupId, bool canChangeGroup, TimeSpan timeout, CancellationToken ct)
    {
        var isPartner = partnerId is not null;
        var action = isPartner ? "ChangePartner" : "ChangePriceGroup";
        if (expectedStatus is null)
            return StopAt<ReservationSaveResultDTO>("ExpectedStatus", ReservationRules.MsgStateChanged);
        if (ReservationEditRules.CheckReason(rawReason, true, out var reason) is { } reasonError)
            return Stop<ReservationSaveResultDTO>(ReservationEditRules.CodeReasonRequired, reasonError);
        if (!isPartner && groupId is not > 0)
            return StopAt<ReservationSaveResultDTO>("PartnerGroupId", "Nhóm đối tác không được để trống");
        if (isPartner && partnerId is not > 0)
            return StopAt<ReservationSaveResultDTO>("PartnerId", ReservationRules.MsgPartnerRequired);

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationSaveResultDTO>(expectedDate, systemDate) is { } dayError)
            return dayError;
        // A-146: khoá CHIA SẺ đối tác (rồi nhóm của nó) / nhóm sắp gắn TRƯỚC khoá đơn — thứ tự TimeSystem → danh mục → Reservation; kiểm tồn tại / Sử dụng ở dưới, đọc dưới khoá.
        if (isPartner)
        {
            await _rowLock.LockCatalogRowsAsync(partnerId, null, null, null, null, timeout, ct);
            var partnerGroupId = (await _partners.FirstOrDefaultAsync(x => x.Id == partnerId!.Value, cancellationToken: ct))?.PartnerGroupId;
            await _rowLock.LockCatalogRowsAsync(null, partnerGroupId, null, null, null, timeout, ct);
        }
        else
            await _rowLock.LockCatalogRowsAsync(null, groupId, null, null, null, timeout, ct);
        if (!await _rowLock.LockReservationAsync(reservationId, timeout, ct))
            return Stop<ReservationSaveResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, false, ct);
        if (reservation is null)
            return Stop<ReservationSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        if (reservation.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) || reservation.Status != expectedStatus
            || !ReservationEditRules.SameStamp(expectedUpdated, reservation.UpdatedDate))
            return State<ReservationSaveResultDTO>();

        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        if (rooms.Any(x => x.Status == EReservationRoomStatus.Checkout))
            return isPartner
                ? Stop<ReservationSaveResultDTO>(ReservationEditRules.CodePartnerLocked, ReservationEditRules.MsgPartnerLocked)
                : Stop<ReservationSaveResultDTO>(ReservationEditRules.CodePriceGroupLocked, ReservationEditRules.MsgPriceGroupLocked);

        Partner? partner = null;
        if (isPartner)
        {
            if ((await _folioBalance.GetOrderBalanceAsync(reservation.Id, null, ct))?.EverHadReceivable == true)
                return Stop<ReservationSaveResultDTO>(ReservationEditRules.CodePartnerHasReceivable, ReservationEditRules.MsgPartnerHasReceivable);
            // Khác khách sạn ⇒ HotelAccessDeniedException ⇒ RunWriteAsync trả HOTEL_MISMATCH (403); không còn ⇒ từ chối theo ô (A-146 — nhánh này trước đây không bao giờ chạy).
            if (!await _partners.ExistsInSameHotelAsync(partnerId!.Value, ct))
                return StopAt<ReservationSaveResultDTO>("PartnerId", ReservationRules.MsgPartnerGone);
            partner = (await _partners.FirstOrDefaultAsync(x => x.Id == partnerId.Value, cancellationToken: ct))!;
            if (!partner.Status)
                return StopAt<ReservationSaveResultDTO>("PartnerId", ReservationRules.MsgPartnerInactive);
            if (groupId is > 0 && groupId != partner.PartnerGroupId)   // dev 2026-12-04: đối tác PHẢI thuộc nhóm đã chọn (như Tạo đơn #84) — không còn đơn lệch nhóm
                return Stop<ReservationSaveResultDTO>(ReservationRules.CodePartnerNotInGroup, ReservationRules.MsgPartnerNotInGroup);
            groupId = partner.PartnerGroupId;
            if (groupId != reservation.PartnerGroupId && !canChangeGroup)
                return Stop<ReservationSaveResultDTO>(ReservationEditRules.CodeNotAllowed, ReservationEditRules.MsgPriceGroupNotAllowed);
        }

        if (!await _partnerGroups.ExistsInSameHotelAsync(groupId!.Value, ct))
            return StopAt<ReservationSaveResultDTO>("PartnerGroupId", ReservationRules.MsgPartnerGroupGone);
        var group = (await _partnerGroups.FirstOrDefaultAsync(x => x.Id == groupId.Value, cancellationToken: ct))!;
        if (!group.Status && group.Id != reservation.PartnerGroupId)   // nhóm Ngừng: chặn khi CHỌN MỚI, giữ được nhóm đang gắn (A-146 mục 7)
            return StopAt<ReservationSaveResultDTO>(isPartner ? "PartnerId" : "PartnerGroupId", ReservationRules.MsgPartnerGroupInactive);

        // ── Khoá phòng-đơn bị ảnh hưởng theo Id tăng dần rồi tính lại giá (dừng TRƯỚC mọi lần ghi nếu thiếu giá) ──
        var affected = rooms.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin).OrderBy(x => x.Id).ToList();
        foreach (var room in affected)
            await _rowLock.LockReservationRoomAsync(room.Id, timeout, ct);
        var hotel = (await CurrentHotelAsync(ct))!;
        var typeIds = affected.Select(x => x.RoomTypeId).Distinct().ToList();
        var typeNames = typeIds.Count == 0 ? [] : (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var plan = new List<(ReservationRoom Room, List<PriceChange> Changes)>();
        if (groupId.Value != reservation.PartnerGroupId)
            foreach (var room in affected)
            {
                var (changes, missing) = await RepriceAsync(room, hotel.Id, room.RoomTypeId, group.Id, systemDate, typeNames.GetValueOrDefault(room.RoomTypeId), group.Name, ct);
                if (changes is null)
                    return Stop<ReservationSaveResultDTO>(ReservationRules.CodeMissingPrice, missing!);
                plan.Add((room, changes));
            }

        // ── Ghi ──
        var oldGroup = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
        var prefix = $"{action}: đơn {reservation.BookingReference}";
        var partnerChanged = partner is not null && partner.Id != reservation.PartnerId;   // chọn lại đối tác đang có ⇒ KHÔNG coi là đổi (review #28 đợt 2)
        if (partnerChanged)
        {
            var oldPartner = await _partners.FirstOrDefaultAsync(x => x.Id == reservation.PartnerId, cancellationToken: ct);
            await LogAsync(reservation.Id, $"{prefix}: Đối tác: {ChangeLogText.Quote(oldPartner?.Name)} → {ChangeLogText.Quote(partner!.Name)}, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
            reservation.PartnerId = partner!.Id;
        }

        if (group.Id != reservation.PartnerGroupId)
            await LogAsync(reservation.Id, $"{prefix}: Nhóm đối tác: {ChangeLogText.Quote(oldGroup?.Name)} → {ChangeLogText.Quote(group.Name)}, tính lại {plan.Sum(x => x.Changes.Count).ToString(CultureInfo.InvariantCulture)} đêm, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}");
        var repriced = plan.Where(x => x.Changes.Any(c => c.Old != c.New)).ToList();
        // Đọc tên phòng MỘT lần cho cả danh sách: đang giữ khoá, không đọc từng phòng trong vòng lặp.
        var roomNames = await PmsRoomLabels.LoadAsync(repriced.Select(x => x.Room).ToList(), _rooms, _roomTypes, ct);
        foreach (var (room, changes) in repriced)
            await LogAsync(reservation.Id, $"{prefix}: {roomNames.Room(room.Id)} {PmsText.RoomMark(room.Id)}: giá " + string.Join(", ", changes.Where(c => c.Old != c.New)
                .Select(c => $"{ReservationRules.ShowDate(c.Row.Date)} {ReservationEditRules.Money(c.Old)} → {ReservationEditRules.Money(c.New)}")));

        var changed = reservation.PartnerGroupId != group.Id || partnerChanged;
        if (changed)
        {
            reservation.PartnerGroupId = group.Id;
            reservation.UpdatedDate = AppClock.Now;
            reservation.UpdatedUser = _currentUser.UserId;
            _reservations.Update(reservation);
            await _reservations.SaveChangesAsync(ct);
            if (plan.Sum(x => ApplyPrices(x.Changes)) > 0)
                await _prices.SaveChangesAsync(ct);
            var kind = isPartner ? ReservationEditRules.KindPartner : ReservationEditRules.KindPriceGroup;
            foreach (var room in affected)
                await _events.PublishAsync(new ReservationChangedEvent(hotel.Id, reservation.Id, room.Id, kind, room.CheckInTime, room.CheckOutTime, room.CheckInTime, room.CheckOutTime, requestId), ct);
        }

        var result = new ReservationSaveResultDTO { ReservationId = reservation.Id, BookingReference = reservation.BookingReference, ReservationRoomIds = affected.Select(x => x.Id).ToList() };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return Done(result);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-20: CHỈ phòng-đơn Booked; lý do bắt buộc; TX-01 { khoá chia sẻ <c>TimeSystem</c> → <c>ExpectedDate</c> → applock tồn (A-109) → khoá <c>Room</c> → khoá độc quyền <c>Reservation</c> → khoá độc quyền <c>ReservationRoom</c>
    /// → <c>Expected*</c> → loại mới đang Sử dụng cùng khách sạn, khác loại hiện tại, cùng kiểu lưu trú / «Không lưu trú» (R-06-04-34) → Tồn THẬT của loại mới (<c>HET_PHONG</c>, ĐỔI 2026-12-04 — decisions #95) → <c>PriceMode</c> 1 ⇒ giá VW-08 theo loại mới từ ngày hệ thống (<c>THIEU_GIA</c>) }.
    /// [Side-effect] UPDATE <c>RoomTypeId</c>; phòng đã gán khác loại ⇒ <c>RoomId</c> về trống (cả dòng giá hiệu lực); nhật ký trước / sau; EV-20 <c>DOI_LOAI_PHONG</c>, KHÔNG EV-09.
    /// </remarks>
    public Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoomType(ChangeReservationRoomTypeCommand model, CancellationToken ct = default)
        => RunWriteAsync<ReservationRoomSaveResultDTO>(model.RequestId, (requestId, timeout) => RunChangeRoomTypeAsync(requestId, model, timeout, ct), null, ct);

    private async Task<Attempt<ReservationRoomSaveResultDTO>> RunChangeRoomTypeAsync(string requestId, ChangeReservationRoomTypeCommand model, TimeSpan timeout, CancellationToken ct)
    {
        if (model.ExpectedStatus is null)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.ExpectedStatus), ReservationRules.MsgStateChanged);
        if (ReservationEditRules.CheckReason(model.Reason, true, out var reason) is { } reasonError)
            return Stop<ReservationRoomSaveResultDTO>(ReservationEditRules.CodeReasonRequired, reasonError);
        if (model.RoomTypeId is not > 0)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), ReservationRules.MsgRoomTypeInvalid);
        if (model.PriceMode is not (0 or 1))
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.PriceMode), "Chọn cách tính giá");

        if (await _rowLock.LockSystemDateAsync(timeout, ct) is not { } systemDate)
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);
        if (CheckDay<ReservationRoomSaveResultDTO>(model.ExpectedDate, systemDate) is { } dayError)
            return dayError;
        var before = await FindRoomAsync(model.ReservationRoomId, true, ct);
        if (before is null)
            return Stop<ReservationRoomSaveResultDTO>("NOT_FOUND", ReservationRules.MsgNotFound);
        await _rowLock.LockAvailabilityAsync(timeout, ct);
        if (before.RoomId is { } lockRoom)
            await _rowLock.LockRoomsAsync([lockRoom], RowLockMode.Exclusive, timeout, ct);
        await _rowLock.LockCatalogRowsAsync(null, null, null, null, [model.RoomTypeId.Value], timeout, ct);   // A-146: loại phòng mới khoá CHIA SẺ trước khi kiểm (Room → danh mục → Reservation)
        if (!await _rowLock.LockReservationAsync(before.ReservationId, timeout, ct) || !await _rowLock.LockReservationRoomAsync(before.Id, timeout, ct))
            return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);

        var room = (await FindRoomAsync(before.Id, false, ct))!;
        var reservation = (await _reservations.FirstOrDefaultAsync(x => x.Id == room.ReservationId, false, ct))!;
        if (room.Status != EReservationRoomStatus.Booked || model.ExpectedStatus != EReservationRoomStatus.Booked || !ReservationEditRules.SameStamp(model.ExpectedUpdatedDate, room.UpdatedDate))
            return State<ReservationRoomSaveResultDTO>();

        await _roomTypes.RequireSameHotelAsync(model.RoomTypeId.Value, ct);   // khác khách sạn ⇒ HOTEL_MISMATCH, không còn ⇒ NOT_FOUND (RunWriteAsync — A-146)
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == model.RoomTypeId.Value, cancellationToken: ct);
        if (type is not { Status: true })
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), ReservationRules.MsgRoomTypeInvalid);
        if (type.Id == room.RoomTypeId)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), "Loại phòng mới phải khác loại phòng hiện tại");
        var oldType = await _roomTypes.FirstOrDefaultAsync(x => x.Id == room.RoomTypeId, cancellationToken: ct);
        // [Guard] Đổi loại phòng qua lại giữa lưu trú và «Không lưu trú» → chặn dưới ô Loại phòng mới, không ghi (R-06-04-34).
        if ((oldType?.IsNonLodging == true) != type.IsNonLodging)
            return StopAt<ReservationRoomSaveResultDTO>(nameof(model.RoomTypeId), ReservationEditRules.MsgAcrossLodging);

        var hotel = (await CurrentHotelAsync(ct))!;
        var warnings = new List<string>();
        // Tồn THẬT của loại MỚI cho mọi đêm giữ (ĐỔI 2026-12-04 theo dev — decisions #95): thiếu ⇒ HET_PHONG ô RoomTypeId, không ghi.
        var settings = ReservationStockSettings.Of(hotel);   // Tồn theo khoảng thời gian (decisions #104)
        if (await StockCheckAsync(type.Id, type.Name, StockSpans(room.RentalType, room.CheckInTime, room.CheckOutTime, settings), room.CheckInTime, room.CheckOutTime, nameof(model.RoomTypeId), settings, ct) is { } shortage)   // thuê giờ ⇒ không kiểm (#95.1)
            return NoRooms<ReservationRoomSaveResultDTO>(shortage);

        var changes = new List<PriceChange>();
        if (model.PriceMode == 1)
        {
            var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
            var (priced, missing) = await RepriceAsync(room, hotel.Id, type.Id, reservation.PartnerGroupId, systemDate, type.Name, group?.Name, ct);
            if (priced is null)
                return Stop<ReservationRoomSaveResultDTO>(ReservationRules.CodeMissingPrice, missing!);
            changes = priced;
        }

        // ── Ghi ──
        var physical = room.RoomId is { } assigned ? await _rooms.FirstOrDefaultAsync(x => x.Id == assigned, cancellationToken: ct) : null;
        var unassign = physical is not null && physical.RoomTypeId != type.Id;
        var roomName = await RoomNameAsync(room, ct);
        await LogAsync(reservation.Id, $"ChangeRoomType: {roomName}: Loại phòng: {ChangeLogText.Quote(oldType?.Name)} → {ChangeLogText.Quote(type.Name)}, cách tính giá {(model.PriceMode == 1 ? "tính lại theo loại mới từ ngày hệ thống" : "giữ giá đã bán")}, lý do {ChangeLogText.Quote(reason, ReservationEditRules.ReasonMaxLength)}"
            + (unassign ? $"; Phòng: {ChangeLogText.Quote(physical!.Code)} → {ChangeLogText.Quote(null)}" : string.Empty));
        if (changes.Any(c => c.Old != c.New))
            await LogAsync(reservation.Id, $"ChangeRoomType: {roomName}: giá " + string.Join(", ", changes.Where(c => c.Old != c.New)
                .Select(c => $"{ReservationRules.ShowDate(c.Row.Date)} {ReservationEditRules.Money(c.Old)} → {ReservationEditRules.Money(c.New)}")));
        room.RoomTypeId = type.Id;
        if (unassign)
            room.RoomId = null;
        room.UpdatedDate = AppClock.Now;
        room.UpdatedUser = _currentUser.UserId;
        _reservationRooms.Update(room);
        await _reservationRooms.SaveChangesAsync(ct);

        var repriced = changes.ToDictionary(x => x.Row.Id);   // đọc lại MỘT lần, gộp giá mới và RoomId theo Id (không gắn hai thể hiện cùng khoá)
        var touched = 0;
        foreach (var row in await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective, ct))
        {
            var dirty = false;
            if (repriced.TryGetValue(row.Id, out var change) && (change.Old != change.New || row.IsNET != change.IsNET))
            {
                row.Price = change.New;
                row.IsNET = change.IsNET;
                dirty = true;
            }

            if (unassign && row.RoomId is not null)
            {
                row.RoomId = null;
                dirty = true;
            }

            if (dirty)
            {
                _prices.Update(row);
                touched++;
            }
        }

        if (touched > 0)
            await _prices.SaveChangesAsync(ct);
        await _events.PublishAsync(new ReservationChangedEvent(hotel.Id, reservation.Id, room.Id, ReservationEditRules.KindRoomType, room.CheckInTime, room.CheckOutTime, room.CheckInTime, room.CheckOutTime, requestId), ct);

        var result = new ReservationRoomSaveResultDTO { ReservationRoomId = room.Id, ReservationId = reservation.Id, Status = room.Status, RoomId = room.RoomId };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        result.Warnings = warnings;
        return Done(result);
    }
}
