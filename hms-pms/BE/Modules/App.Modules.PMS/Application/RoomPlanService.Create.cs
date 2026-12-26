using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Hộp tạo đơn từ sơ đồ phòng M5 (F-05-04, K02 — quyền <c>RoomPlan/CreateReservation</c>): ngữ cảnh, đối tác, kiểm ô, tạo đơn qua CMD-01 theo phòng của MOD-06 (không viết lại luật tạo đơn — DEV CHỐT 3).</summary>
public partial class RoomPlanService
{
    /// <inheritdoc />
    /// <remarks>[Rule] TÁI DÙNG ngữ cảnh form tạo đơn của MOD-06 (giờ chuẩn CF-07, CF-10, hình thức thanh toán, nguồn đặt phòng — R-05-04-5, 11) + đối tác mặc định «Khách lẻ» của khách sạn (R-05-04-9) + tám màu (R-05-04-18).</remarks>
    public async Task<APIResponse<RoomPlanCreateContextDTO>> GetCreateContext(CancellationToken ct = default)
    {
        try
        {
            var form = await _reservationService.GetFormContext(ct);
            if (!form.Status || form.Data is not { } context)
                return Fail<RoomPlanCreateContextDTO>(string.IsNullOrEmpty(form.Message) ? RoomPlanRules.MsgNotFound : form.Message);

            ReservationPartnerOptionDTO? defaultPartner = null;
            if (await _partners.FirstOrDefaultAsync(x => x.IsDefault && x.Status, cancellationToken: ct) is { } partner)
            {
                var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == partner.PartnerGroupId, cancellationToken: ct);
                defaultPartner = new ReservationPartnerOptionDTO
                {
                    Id = partner.Id, Code = partner.Code, Name = partner.Name, Status = partner.Status, PartnerGroupId = partner.PartnerGroupId, PartnerGroupName = group?.Name,
                    Phone = partner.Phone, Email = partner.Email,
                };
            }

            return APIResponseWith<RoomPlanCreateContextDTO>.StatusOk(new RoomPlanCreateContextDTO
            {
                SystemDate = context.SystemDate, CheckInTimeStandard = context.CheckInTimeStandard, CheckOutTimeStandard = context.CheckOutTimeStandard,
                MaxRoomsPerReservation = context.MaxRoomsPerReservation, Payments = context.Payments, BookingStatuses = context.BookingStatuses,
                DefaultPartner = defaultPartner, Palette = [.. RoomPlanRules.Palette], TimeMarks = context.TimeMarks,   // A-233
            });
        }
        catch (Exception ex) { return Handle<RoomPlanCreateContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dưới 2 ký tự ⇒ chưa tìm (R-05-04-9); còn lại TÁI DÙNG ô chọn đối tác của MOD-06 (≤ 20 dòng, chỉ đối tác của khách sạn — VW-09 nhóm (a), R-05-04-31).</remarks>
    public async Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default)
    {
        if ((command.Key ?? string.Empty).Trim().Length < 2)
            return APIResponseWith<List<ReservationPartnerOptionDTO>>.StatusOk([]);
        return await _reservationService.SearchPartners(command, ct);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự kiểm từng phòng (R-05-04-4, 7, 36): thuộc tập hiển thị → ngày nhận ≥ D → không khoá hiệu lực giao khoảng (VW-07 nửa mở) → không bị phòng-đơn khác giữ (VW-02, đệm CF-17) → trong CF-10 phòng đặt được đầu tiên.
    /// [Guard] Phòng khách sạn khác ⇒ <c>GetByIdsAsync</c> ném 403 (R-05-04-2). Chỉ đọc, KHÔNG giữ chỗ — máy chủ kiểm lại ở CMD-01 (R-05-04-23). Số lời gọi VW-02 / VW-07 bằng số phòng người dùng chọn (≤ 100).
    /// </remarks>
    public async Task<APIResponse<List<RoomPlanRoomCheckDTO>>> CheckRooms(RoomPlanRoomCheckQuery query, CancellationToken ct = default)
    {
        try
        {
            var ids = query.RoomIds.Where(x => x > 0).Distinct().ToList();
            if (ids.Count == 0)
                return Fail<List<RoomPlanRoomCheckDTO>>(RoomPlanRules.MsgRoomsRequired, nameof(query.RoomIds));
            if (ids.Count > RoomPlanRules.MaxCheckRooms)
                return Fail<List<RoomPlanRoomCheckDTO>>(RoomPlanRules.MsgTooManyRooms, nameof(query.RoomIds));
            if (query.CheckInTime is not { } checkIn || query.CheckOutTime is not { } checkOut)
                return Fail<List<RoomPlanRoomCheckDTO>>(RoomPlanRules.MsgTimeRequired, nameof(query.CheckInTime));
            if (checkOut <= checkIn)
                return Fail<List<RoomPlanRoomCheckDTO>>(RoomPlanRules.MsgTimeOrder, nameof(query.CheckOutTime));
            if (await SystemDateAsync(ct) is not { } d)
                return Fail<List<RoomPlanRoomCheckDTO>>(RoomPlanRules.MsgNoSystemDate);

            var hotel = await CurrentHotelAsync(ct);
            var limit = Math.Max(1, hotel?.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation);
            var rooms = (await _rooms.GetByIdsAsync(ids, ct)).ToDictionary(x => x.Id);
            var zoneIds = (await HotelZonesAsync(ct)).Select(x => x.Id).ToHashSet();
            var types = (await _roomTypes.GetByIdsAsync(rooms.Values.Select(x => x.RoomTypeId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
            var accepted = 0;
            var result = new List<RoomPlanRoomCheckDTO>();
            foreach (var id in ids)
            {
                if (!rooms.TryGetValue(id, out var room))
                {
                    result.Add(new RoomPlanRoomCheckDTO { RoomId = id, ReasonCode = RoomPlanRules.CodeNotFound, Message = RoomPlanRules.MsgNotFound });
                    continue;
                }

                var type = types.GetValueOrDefault(room.RoomTypeId);
                var row = new RoomPlanRoomCheckDTO { RoomId = room.Id, Code = room.Code, RoomTypeId = room.RoomTypeId, RoomTypeName = type?.Name, GuestNumber = type?.GuestNumber ?? 0 };
                var reason = !room.Status || !zoneIds.Contains(room.ZoneId) ? RoomPlanRules.ReasonOutOfSet
                    : checkIn.Date < d ? RoomPlanRules.ReasonPast
                    : await _availability.FindBlockAsync(room.Id, checkIn, checkOut, d, ct) is not null ? RoomPlanRules.ReasonBlocked
                    : await _availability.FindConflictAsync(room.Id, checkIn, checkOut, 0, hotel?.CleaningBufferMinutes ?? 0, ct) is not null ? RoomPlanRules.ReasonTaken
                    : null;
                if (reason is not null)
                {
                    row.ReasonCode = reason == RoomPlanRules.ReasonOutOfSet ? RoomPlanRules.CodeRoomOutOfSet : RoomPlanRules.CodeCellNotBookable;
                    row.Message = string.Format(RoomPlanRules.MsgCellNotBookable, room.Code, reason);
                }
                else if (++accepted > limit)
                {
                    row.ReasonCode = RoomPlanRules.CodeRoomLimit;
                    row.Message = string.Format(RoomPlanRules.MsgRoomLimit, limit);
                }
                else
                {
                    row.Bookable = true;
                }

                result.Add(row);
            }

            return APIResponseWith<List<RoomPlanRoomCheckDTO>>.StatusOk(result);
        }
        catch (Exception ex) { return Handle<List<RoomPlanRoomCheckDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Phần của MOD-05 TRƯỚC khi gọi CMD-01: mọi phòng thuộc tập hiển thị (R-05-04-36 ⇒ ROOM_OUT_OF_SET) và màu thuộc tám màu (R-05-04-18). Phần còn lại (người đặt, đối tác cùng khách sạn, khoá / trùng lịch,
    /// CF-10, giá, OnlineCode, ERR-BUSY, ERR-DUP) do CMD-01 của MOD-06 kiểm trong TX-01 và trả NGUYÊN VĂN (R-05-04-21…26, 30, 32). [Side-effect] chỉ qua <see cref="IReservationByRoomCreator"/>.
    /// </remarks>
    public async Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationByRoomCommand command, bool canSetManualPrice, bool canPostDeposit = false, CancellationToken ct = default)
    {
        try
        {
            // Gửi lại sau khi đã tạo xong ⇒ kết quả lần đầu (ERR-DUP), TRƯỚC các điều kiện của MOD-05 (phòng có thể đã ngừng / đổi khu từ lúc đó — R-05-04-26).
            if (await _creator.ReplayByRoomAsync(command.RequestId, ct) is { } stored)
                return stored;
            var ids = (command.RoomIds ?? []).Where(x => x > 0).Distinct().ToList();
            if (!RoomPlanRules.IsPaletteColor(command.ColorVisitors))
                return Reject(RoomPlanRules.CodeInputInvalid, RoomPlanRules.MsgColorInvalid, nameof(command.ColorVisitors));
            if (ids.Count > 0)
            {
                var zoneIds = (await HotelZonesAsync(ct)).Select(x => x.Id).ToHashSet();
                var outside = (await _rooms.GetByIdsAsync(ids, ct)).Where(x => !x.Status || !zoneIds.Contains(x.ZoneId)).OrderBy(x => x.Code, StringComparer.Ordinal).FirstOrDefault();
                if (outside is not null)
                    return Reject(RoomPlanRules.CodeRoomOutOfSet, string.Format(RoomPlanRules.MsgOutOfSet, outside.Code), nameof(command.RoomIds));
            }

            command.ColorVisitors = string.IsNullOrWhiteSpace(command.ColorVisitors)
                ? null
                : RoomPlanRules.Palette.First(x => string.Equals(x.Code, command.ColorVisitors.Trim(), StringComparison.OrdinalIgnoreCase)).Code;
            return await _creator.CreateByRoomAsync(command, canSetManualPrice, canPostDeposit, ct);   // giá tay: Reservation/SetManualPrice (decisions #106 mục 4) · cọc: Reservation/Create (R-05-04-38)
        }
        catch (Exception ex) { return Handle<ReservationSaveResultDTO>(ex); }
    }

    /// <summary>Hàm làm gì: phản hồi từ chối của lệnh tạo đơn kèm mã cho giao diện (cùng dạng từ chối của CMD-01). Tác dụng phụ: không.</summary>
    private static APIResponse<ReservationSaveResultDTO> Reject(string code, string message, string field)
    {
        var response = APIResponseWith<ReservationSaveResultDTO>.WithMessage(false, message, field);
        response.Data = new ReservationSaveResultDTO { ResultCode = code };
        return response;
    }
}
