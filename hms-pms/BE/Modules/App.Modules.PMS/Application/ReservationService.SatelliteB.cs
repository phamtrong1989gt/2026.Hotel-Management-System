using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC thêm cho các hộp vệ tinh nhóm B (dev chốt 2026-12-03, `ui-review-ve-tinh-B.md` mục 6.4 — CHỈ THÊM, không đổi lệnh ghi):
/// xem trước thao tác nhạy cảm (GAP-3 / GAP-4), tóm tắt ứng viên trùng hồ sơ (GAP-1), ô chọn khách có sẵn có số giấy tờ (GAP-1b).
/// </summary>
public partial class ReservationService
{
    /// <summary>Thao tác của xem trước.</summary>
    internal const string PreviewPriceGroup = "PriceGroup";
    internal const string PreviewPartner = "Partner";
    internal const string PreviewRoomType = "RoomType";

    private static readonly string[] _guestOptionColumns = ["Id", "FullName", "IdentificationCard", "IdentificationType", "NationalityId", "Phone", "Email", "IsAnonymized", "MergedIntoId"];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-06-04-16 / -18 / -20 (xem trước, dev 2026-12-03): KHÔNG khoá, KHÔNG ghi; CÙNG hàm lập kế hoạch giá với lệnh ghi (<see cref="PlanRepriceAsync"/>). Điều kiện chặn đọc lúc mở hộp:
    /// đơn có phòng-đơn Checkout (<c>PRICE_GROUP_LOCKED</c> / <c>PARTNER_LOCKED</c>), đơn từng ghi công nợ (<c>PARTNER_HAS_RECEIVABLE</c>, VW-06), phòng-đơn không còn Booked (đổi loại phòng).
    /// Đơn / phòng-đơn khác khách sạn ⇒ «không tồn tại» (repository có phạm vi).
    /// </remarks>
    public async Task<APIResponse<ReservationChangePreviewDTO>> PreviewChange(ReservationChangePreviewQuery query, CancellationToken ct = default)
    {
        try
        {
            var mode = query.Mode?.Trim();
            if (mode is not (PreviewPriceGroup or PreviewPartner or PreviewRoomType))
                return APIResponseWith<ReservationChangePreviewDTO>.WithMessage(false, "Thao tác xem trước không hợp lệ", nameof(query.Mode));
            var reservation = await _reservations.FirstOrDefaultAsync(x => x.Id == query.ReservationId, cancellationToken: ct);
            if (reservation is null)
                return APIResponseWith<ReservationChangePreviewDTO>.WithMessage(false, ReservationRules.MsgNotFound);
            var result = new ReservationChangePreviewDTO { Mode = mode, CurrentPartnerGroupId = reservation.PartnerGroupId };
            var system = await _timeSystem.GetAsync(ct);
            if (system is null)
            {
                result.BlockCode = ReservationRules.CodeNoSystemDate;
                result.BlockMessage = ReservationRules.MsgNoSystemDate;
                return APIResponseWith<ReservationChangePreviewDTO>.StatusOk(result);
            }

            var systemDate = system.Date.Date;
            result.SystemDate = systemDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            result.CurrentPartnerGroupName = (await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct))?.Name;
            var hotel = await CurrentHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<ReservationChangePreviewDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            if (mode == PreviewRoomType)
                await PreviewRoomTypeAsync(result, reservation, hotel, query, systemDate, ct);
            else
                await PreviewRegroupAsync(result, reservation, hotel, query, mode == PreviewPartner, systemDate, ct);
            return APIResponseWith<ReservationChangePreviewDTO>.StatusOk(result);
        }
        catch (HotelAccessDeniedException)
        {
            return APIResponseWith<ReservationChangePreviewDTO>.WithMessage(false, ReservationRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationChangePreviewDTO>(ex); }
    }

    /// <summary>Xem trước đổi nhóm đối tác / đổi đối tác: chặn như lệnh ghi (RunRegroupAsync), nhóm sẽ áp, kế hoạch giá từng phòng-đơn Booked / Checkin.</summary>
    private async Task PreviewRegroupAsync(ReservationChangePreviewDTO result, Reservation reservation, Hotel hotel, ReservationChangePreviewQuery query, bool isPartner, DateTime systemDate, CancellationToken ct)
    {
        var rooms = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct);
        if (rooms.Any(x => x.Status == EReservationRoomStatus.Checkout))
        {
            result.BlockCode = isPartner ? ReservationEditRules.CodePartnerLocked : ReservationEditRules.CodePriceGroupLocked;
            result.BlockMessage = isPartner ? ReservationEditRules.MsgPartnerLocked : ReservationEditRules.MsgPriceGroupLocked;
            return;
        }

        if (isPartner)
        {
            result.EverHadReceivable = (await _folioBalance.GetOrderBalanceAsync(reservation.Id, null, ct))?.EverHadReceivable == true;
            if (result.EverHadReceivable)
            {
                result.BlockCode = ReservationEditRules.CodePartnerHasReceivable;
                result.BlockMessage = ReservationEditRules.MsgPartnerHasReceivable;
                return;
            }
        }

        int? groupId;
        if (isPartner)
        {
            if (query.PartnerId is not > 0)
                return;
            var partner = await _partners.FirstOrDefaultAsync(x => x.Id == query.PartnerId.Value, cancellationToken: ct);
            if (partner is null)
                return;
            result.PartnerName = partner.Name;
            groupId = partner.PartnerGroupId;
            // dev 2026-12-04 (hộp gộp): đối tác phải thuộc nhóm đã chọn ở ô 1 — không thuộc ⇒ cờ lỗi (lệnh ghi trả PARTNER_NOT_IN_GROUP), không lập kế hoạch giá.
            if (query.PartnerGroupId is > 0 && query.PartnerGroupId != groupId)
            {
                result.PartnerOutsideGroup = true;
                return;
            }
        }
        else
        {
            if (query.PartnerGroupId is not > 0)
                return;
            groupId = query.PartnerGroupId;
            var current = await _partners.FirstOrDefaultAsync(x => x.Id == reservation.PartnerId, cancellationToken: ct);
            result.PartnerName = current?.Name;
            result.PartnerOutsideGroup = current is not null && current.PartnerGroupId != groupId;   // Q2 dev 2026-12-03: VẪN cho đổi, hộp cảnh báo
        }

        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == groupId!.Value, cancellationToken: ct);
        if (group is null)
            return;
        result.NewPartnerGroupId = group.Id;
        result.NewPartnerGroupName = group.Name;
        if (group.Id == reservation.PartnerGroupId)
            return;   // cùng nhóm ⇒ lệnh ghi không tính lại giá

        var affected = rooms.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin).OrderBy(x => x.Id).ToList();
        result.AffectedRooms = affected.Count;
        var names = await PreviewNamesAsync(affected, ct);
        foreach (var room in affected)
        {
            var plan = await PlanRepriceAsync(room, hotel.Id, room.RoomTypeId, group.Id, systemDate, names.Types.GetValueOrDefault(room.RoomTypeId), group.Name, ct);
            AddPlan(result, room, plan, names);
        }
    }

    /// <summary>Xem trước đổi loại phòng của MỘT phòng-đơn Booked: Tồn THẬT của loại mới (decisions #95), phòng sẽ bỏ xếp, giá giữ hoặc tính lại.</summary>
    private async Task PreviewRoomTypeAsync(ReservationChangePreviewDTO result, Reservation reservation, Hotel hotel, ReservationChangePreviewQuery query, DateTime systemDate, CancellationToken ct)
    {
        var room = query.ReservationRoomId is > 0 ? await FindRoomAsync(query.ReservationRoomId.Value, true, ct) : null;
        if (room is null || room.ReservationId != reservation.Id)
        {
            result.BlockCode = ReservationRules.CodeNotFound;
            result.BlockMessage = ReservationRules.MsgNotFound;
            return;
        }

        if (room.Status != EReservationRoomStatus.Booked)
        {
            result.BlockCode = ReservationRules.ReasonStateChanged;
            result.BlockMessage = ReservationRules.MsgStateChanged;
            return;
        }

        result.AffectedRooms = 1;
        if (query.RoomTypeId is not > 0 || query.RoomTypeId == room.RoomTypeId)
            return;
        var type = await _roomTypes.FirstOrDefaultAsync(x => x.Id == query.RoomTypeId.Value, cancellationToken: ct);
        if (type is null)
            return;
        // CÙNG luật lệnh ghi (ĐỔI 2026-12-04 theo dev — decisions #95): thiếu ⇒ StockError (câu HET_PHONG); StockWarning không còn (vượt Tồn không còn là cảnh báo), giữ trường cho bên gọi cũ.
        var settings = ReservationStockSettings.Of(hotel);   // Tồn theo khoảng thời gian (decisions #104)
        var shortage = await StockCheckAsync(type.Id, type.Name, StockSpans(room.RentalType, room.CheckInTime, room.CheckOutTime, settings), room.CheckInTime, room.CheckOutTime, nameof(query.RoomTypeId), settings, ct);   // thuê giờ ⇒ không kiểm (#95.1)
        result.StockError = shortage?.Message;
        result.StockWarning = null;
        if (room.RoomId is { } assigned && await _rooms.FirstOrDefaultAsync(x => x.Id == assigned, cancellationToken: ct) is { } physical && physical.RoomTypeId != type.Id)
            result.UnassignRoomCode = physical.Code;

        var names = await PreviewNamesAsync([room], ct);
        if (query.PriceMode == 1)
        {
            var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == reservation.PartnerGroupId, cancellationToken: ct);
            AddPlan(result, room, await PlanRepriceAsync(room, hotel.Id, type.Id, reservation.PartnerGroupId, systemDate, type.Name, group?.Name, ct), names);
            return;
        }

        // Giữ giá đã bán: tổng các đêm hiệu lực không đổi.
        var total = (await _prices.GetAllAsync(x => x.ReservationRoomId == room.Id && x.IsEffective, ct)).Sum(x => x.Price);
        result.OldTotal = total;
        result.NewTotal = total;
    }

    /// <summary>Tên loại phòng / mã phòng cho các dòng xem trước (một lần đọc mỗi loại).</summary>
    private async Task<(Dictionary<int, string?> Types, Dictionary<int, string?> Rooms)> PreviewNamesAsync(IReadOnlyCollection<ReservationRoom> rooms, CancellationToken ct)
    {
        var typeIds = rooms.Select(x => x.RoomTypeId).Distinct().ToList();
        var roomIds = rooms.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var types = typeIds.Count == 0 ? [] : (await _roomTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => (string?)x.Name);
        var codes = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => (string?)x.Code);
        return (types, codes);
    }

    /// <summary>Cộng kế hoạch giá của một phòng-đơn vào kết quả xem trước (đêm tính lại, đêm giữ, đêm thiếu giá, tổng cũ / mới).</summary>
    private static void AddPlan(ReservationChangePreviewDTO result, ReservationRoom room, RepricePlan plan, (Dictionary<int, string?> Types, Dictionary<int, string?> Rooms) names)
    {
        var code = room.RoomId is { } id ? names.Rooms.GetValueOrDefault(id) : null;
        var typeName = names.Types.GetValueOrDefault(room.RoomTypeId);
        foreach (var change in plan.Changes)
        {
            result.Changed.Add(new ReservationChangePreviewNightDTO { ReservationRoomId = room.Id, RoomCode = code, RoomTypeName = typeName, Date = change.Row.Date.Date, OldPrice = change.Old, NewPrice = change.New });
            result.OldTotal += change.Old;
            result.NewTotal += change.New;
        }

        foreach (var (row, reason) in plan.Kept)
        {
            result.Kept.Add(new ReservationChangePreviewNightDTO { ReservationRoomId = room.Id, RoomCode = code, RoomTypeName = typeName, Date = row.Date.Date, OldPrice = row.Price, NewPrice = row.Price, Reason = reason });
            result.OldTotal += row.Price;
            result.NewTotal += row.Price;
        }

        result.RecalculatedNights += plan.Changes.Count;
        result.MissingDates.AddRange(plan.MissingDates.Where(d => !result.MissingDates.Contains(d)));
        if (plan.Missing.Count > 0)
            result.MissingMessage = string.Join(Environment.NewLine, new[] { result.MissingMessage }.Where(x => x is not null).Concat(plan.Missing).Take(ReservationRules.MaxMissingNights));
    }

    /// <summary>Tóm tắt ứng viên trùng (GAP-1) qua VW-09 Reader Mod06 — giữ thứ tự <paramref name="ids"/>; hồ sơ không đọc được bị bỏ.</summary>
    private async Task<List<ReservationGuestCandidateDTO>> CandidateSummariesAsync(int hotelId, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
            return [];
        var rows = await LoadCustomersAsync(hotelId, ids, ct);
        return ids.Where(rows.ContainsKey).Select(id => rows[id]).Select(x => new ReservationGuestCandidateDTO
        {
            Id = x.Id, FullName = Cell<string>(x, "FullName"), IdentificationCard = IdentityNumberMask.Apply(Cell<string>(x, "IdentificationCard")), IdentificationType = Cell<EIdentificationType?>(x, "IdentificationType"),
            NationalityId = Cell<int?>(x, "NationalityId"), Phone = Cell<string>(x, "Phone"), Email = Cell<string>(x, "Email"), Birthday = Cell<DateTime?>(x, "Birthday"),
        }).ToList();
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-06-09-5 (dev 2026-12-03 GAP-1b): VW-09 như SearchCustomers (khoá ≥ 2 ký tự, ≤ 20 khách chưa ẩn danh / gộp) nhưng thêm số giấy tờ (ĐÃ CHE — R-03-03-20, A-237) + loại + quốc tịch — chỉ quyền ManageGuest.</remarks>
    public async Task<APIResponse<List<ReservationGuestCustomerOptionDTO>>> SearchGuestCustomers(ReservationLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            if (key.Length > ReservationRules.MaxKeywordLength)
                return APIResponseWith<List<ReservationGuestCustomerOptionDTO>>.WithMessage(false, ReservationRules.MsgSearchLong, nameof(command.Key));
            if (key.Length < ReservationRules.MinKeywordLength)
                return APIResponseWith<List<ReservationGuestCustomerOptionDTO>>.StatusOk([]);   // A-109: chưa gõ ⇒ không liệt kê khách
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var query = new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod06, Columns = [.. _guestOptionColumns] };
            var response = await _customers.SearchAsync(query, key, ct);
            if (!response.Status)
                return APIResponseWith<List<ReservationGuestCustomerOptionDTO>>.WithMessage(false, response.Message);
            var rows = (response.Data ?? []).Take(MaxLookupItems).Select(x =>
            {
                var name = Cell<string>(x, "FullName") ?? string.Empty;
                var card = IdentityNumberMask.Apply(Cell<string>(x, "IdentificationCard"));   // ô chọn chỉ để nhận diện; gán khách theo CustomerId (A-237)
                var phone = Cell<string>(x, "Phone");
                return new ReservationGuestCustomerOptionDTO
                {
                    Id = x.Id, FullName = name, IdentificationCard = card, IdentificationType = Cell<EIdentificationType?>(x, "IdentificationType"), NationalityId = Cell<int?>(x, "NationalityId"),
                    Phone = phone, Email = Cell<string>(x, "Email"), Label = GuestOptionLabel(name, card, phone),
                };
            }).ToList();
            return APIResponseWith<List<ReservationGuestCustomerOptionDTO>>.StatusOk(rows);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationGuestCustomerOptionDTO>>(ex); }
    }

    /// <summary>Nhãn mục ô chọn khách: «Họ tên · số giấy tờ · điện thoại» (phần trống bị bỏ).</summary>
    internal static string GuestOptionLabel(string? name, string? card, string? phone)
        => string.Join(" · ", new[] { name, card, phone }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));
}
