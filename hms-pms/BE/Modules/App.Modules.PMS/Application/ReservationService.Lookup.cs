using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Đọc phụ cho form tạo đơn và các hộp (F-06-02, F-06-03, F-06-09): ngữ cảnh, ô chọn đối tác / khách, Tồn, giá tham khảo. Chỉ đọc, luôn trong khách sạn đang mở.</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>[Rule] Chưa có dòng <c>TimeSystem</c> ⇒ <c>NO_SYSTEM_DATE</c> (khoá lệnh ghi, R-06-02 BR-M06-006). Hình thức thanh toán và nguồn đặt phòng chỉ gồm bản ghi ĐANG Sử dụng của khách sạn (R-06-02-3, -22).
    /// Đối tác mặc định (<c>Partner.IsDefault</c>, «Khách lẻ») đang Sử dụng VÀ nhóm của nó đang Sử dụng ⇒ trả kèm để form điền sẵn nhóm + đối tác (dev chốt 2026-12-03); không có / Ngừng ⇒ null.
    /// «Phương thức cọc» + dịch vụ chọn sẵn do Folio cung cấp (<see cref="IFolioDepositPoster.GetDepositChoicesAsync"/> — R-06-02-37, CÙNG luật R-08-03-4 của K15); điểm nối chưa đăng ký ⇒ danh sách rỗng.</remarks>
    public async Task<APIResponse<ReservationFormContextDTO>> GetFormContext(CancellationToken ct = default)
    {
        try
        {
            var system = await _timeSystem.GetAsync(ct);
            if (system is null)
                return APIResponseWith<ReservationFormContextDTO>.WithMessage(false, ReservationRules.MsgNoSystemDate);
            var hotel = await CurrentHotelAsync(ct);
            var payments = await _payments.GetAllAsync(x => x.Status, ct);
            var statuses = await _bookingStatuses.GetAllAsync(x => x.Status, ct);
            var dto = new ReservationFormContextDTO
            {
                TimeMarks = ReservationActualTimeRules.Marks(AppClock.Now, system.Date),   // [giờ-thật] đầu vào của ReservationActualTimeRules (A-233): hộp Đặt phòng / Sửa đơn / lô
                LagDays = NightAuditDateRules.LagDays(NightAuditDateRules.ClockDate(), system.Date),
                SystemDate = system.Date, CheckInTimeStandard = hotel?.SettingCheckInTime, CheckOutTimeStandard = hotel?.SettingCheckOutTime,
                MaxRoomsPerReservation = hotel?.MaxRoomsPerReservation ?? 100, OverbookingLimit = hotel?.OverbookingLimit, MinutesBlock = hotel?.MinutesBlock ?? 10,
                HasRoomDayBinding = await _bindings.AnyAsync(x => x.BindingCode == HotelServiceBindingCodes.RoomDay, ct),
                HasRoomHourBinding = await _bindings.AnyAsync(x => x.BindingCode == HotelServiceBindingCodes.RoomHour, ct),
                Payments = payments.OrderBy(x => x.Name).Select(x => new ReservationOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                BookingStatuses = statuses.OrderBy(x => x.Name).Select(x => new ReservationOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                DefaultPartner = await DefaultPartnerAsync(ct),
            };
            if (_deposit is not null)
            {
                var choices = await _deposit.GetDepositChoicesAsync(ct);
                dto.DepositServices = choices.Services;
                dto.DefaultDepositServiceId = choices.DefaultServiceId;
            }
            return APIResponseWith<ReservationFormContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationFormContextDTO>(ex); }
    }

    /// <summary>Đối tác mặc định đang Sử dụng của khách sạn đang mở, nhóm của nó cũng đang Sử dụng (nhiều dòng IsDefault ⇒ Id nhỏ nhất); không có ⇒ null.</summary>
    private async Task<ReservationDefaultPartnerDTO?> DefaultPartnerAsync(CancellationToken ct)
    {
        var partner = (await _partners.SearchTopAsync(1, x => x.IsDefault && x.Status, q => q.OrderBy(x => x.Id), cancellationToken: ct)).FirstOrDefault();
        if (partner is null)
            return null;
        var group = await _partnerGroups.FirstOrDefaultAsync(x => x.Id == partner.PartnerGroupId && x.Status, cancellationToken: ct);
        return group is null ? null : new ReservationDefaultPartnerDTO { Id = partner.Id, Name = partner.Name, PartnerGroupId = partner.PartnerGroupId, PartnerGroupName = group.Name };
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Đối tác của khách sạn đang mở, tối đa 20 (R-06-02-5); kèm nhóm nguồn khách, điện thoại, email. <c>ActiveOnly</c> = true (ô chọn của FORM ghi — A-146) ⇒ CHỈ đối tác đang Sử dụng, lọc TRƯỚC khi cắt 20
    /// (không để 20 dòng đầu toàn đối tác Ngừng); false (mặc định — ô LỌC lưới) ⇒ cả đối tác Ngừng, dòng mang cờ <c>Status</c>.
    /// <c>PartnerGroupId</c> có giá trị ⇒ chỉ đối tác THUỘC nhóm đó (form tạo đơn chọn nhóm trước — dev chốt 2026-12-03, thay R-06-02-5), cũng lọc trước khi cắt 20.
    /// </remarks>
    public async Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            if (key.Length > ReservationRules.MaxKeywordLength)
                return APIResponseWith<List<ReservationPartnerOptionDTO>>.WithMessage(false, ReservationRules.MsgSearchLong, nameof(command.Key));
            var folded = AccentInsensitiveFilter.Contains<Partner>(key, x => x.Code, x => x.Name);
            var filter = command.ActiveOnly ? (folded is null ? x => x.Status : SearchBuilder.Combine(folded, x => x.Status)) : folded;
            if (command.PartnerGroupId is { } groupId)   // nhóm chọn trước (dev 2026-12-03): chỉ đối tác của nhóm, lọc TRƯỚC khi cắt 20
                filter = filter is null ? x => x.PartnerGroupId == groupId : SearchBuilder.Combine(filter, x => x.PartnerGroupId == groupId);
            var partners = await _partners.SearchTopAsync(MaxLookupItems, filter, q => q.OrderBy(x => x.Name), cancellationToken: ct);
            var groupIds = partners.Select(x => x.PartnerGroupId).Distinct().ToList();
            var groups = groupIds.Count == 0 ? [] : (await _partnerGroups.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
            return APIResponseWith<List<ReservationPartnerOptionDTO>>.StatusOk(partners.Select(x => new ReservationPartnerOptionDTO
            {
                Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status, PartnerGroupId = x.PartnerGroupId, PartnerGroupName = groups.GetValueOrDefault(x.PartnerGroupId), Phone = x.Phone, Email = x.Email,
            }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationPartnerOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] (A-146) Nhóm nguồn khách của khách sạn đang mở, tối đa 20, sắp theo tên; từ khoá so mã / tên không dấu. <c>ActiveOnly</c> = true ⇒ chỉ nhóm đang Sử dụng (chọn MỚI ở form);
    /// false ⇒ cả nhóm Ngừng (mang <c>Status</c> = false — ô lọc / hiện giá trị đang gắn). Thay cách FE suy nhóm từ 20 đối tác đầu.
    /// (Cờ <c>IsOta</c> thêm cho #105 S2 đã BỎ — ĐỔI 2026-12-04 theo dev, decisions #107 mục 8: ô «Mã đặt phòng trực tuyến» luôn hiện.)
    /// </remarks>
    public async Task<APIResponse<List<ReservationPartnerGroupOptionDTO>>> SearchPartnerGroups(ReservationLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            if (key.Length > ReservationRules.MaxKeywordLength)
                return APIResponseWith<List<ReservationPartnerGroupOptionDTO>>.WithMessage(false, ReservationRules.MsgSearchLong, nameof(command.Key));
            var folded = AccentInsensitiveFilter.Contains<PartnerGroup>(key, x => x.Code, x => x.Name);
            var filter = command.ActiveOnly ? (folded is null ? x => x.Status : SearchBuilder.Combine(folded, x => x.Status)) : folded;
            var groups = await _partnerGroups.SearchTopAsync(MaxLookupItems, filter, q => q.OrderBy(x => x.Name).ThenBy(x => x.Id), cancellationToken: ct);
            return APIResponseWith<List<ReservationPartnerGroupOptionDTO>>.StatusOk(groups.Select(x => new ReservationPartnerGroupOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationPartnerGroupOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] VW-09 kèm <c>HotelId</c> của khách sạn đang mở, tối đa 20 khách chưa ẩn danh hoá; số giấy tờ ĐẦY ĐỦ như MOD-03 lưu (R-06-02-21, R-06-09-5, D90).</remarks>
    public async Task<APIResponse<List<ReservationCustomerOptionDTO>>> SearchCustomers(ReservationLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            if (key.Length > ReservationRules.MaxKeywordLength)
                return APIResponseWith<List<ReservationCustomerOptionDTO>>.WithMessage(false, ReservationRules.MsgSearchLong, nameof(command.Key));
            if (key.Length < ReservationRules.MinKeywordLength)
                return APIResponseWith<List<ReservationCustomerOptionDTO>>.StatusOk([]);   // khoá dưới 2 ký tự: KHÔNG liệt kê khách (A-109), ô chọn chưa gõ thì rỗng
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            // Quyền Index chỉ thấy tên, điện thoại, email, mã hồ sơ — KHÔNG giấy tờ / ngày sinh (A-109); giấy tờ chỉ ở luồng khách trong phòng.
            var query = new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod06, Columns = ["Id", "FullName", "Phone", "Email", "IsAnonymized", "MergedIntoId"] };
            var response = await _customers.SearchAsync(query, key, ct);
            if (!response.Status)
                return APIResponseWith<List<ReservationCustomerOptionDTO>>.WithMessage(false, response.Message);
            var rows = (response.Data ?? []).Take(MaxLookupItems).Select(x => new ReservationCustomerOptionDTO
            {
                Id = x.Id, FullName = Cell<string>(x, "FullName") ?? string.Empty, Phone = Cell<string>(x, "Phone"), Email = Cell<string>(x, "Email"),
            }).ToList();
            return APIResponseWith<List<ReservationCustomerOptionDTO>>.StatusOk(rows);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationCustomerOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] VW-02 dạng loại phòng cho [nhận, trả) (R-06-02-7). Chỉ để tham khảo; lúc lưu tồn được tính lại dưới khoá. Tồn có thể âm.
    /// ĐỔI 2026-12-04 theo dev (decisions #104): theo KHOẢNG THỜI GIAN [giờ nhận, giờ trả + đệm CF-17) — mốc chỉ có ngày (00:00) ⇒ giờ chuẩn CF-07; kèm Tồn từng đêm (cửa sổ đêm).</remarks>
    public async Task<APIResponse<List<ReservationAvailabilityDTO>>> GetAvailability(ReservationAvailabilityQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.From is not { } from || query.To is not { } to || to < from)
                return APIResponseWith<List<ReservationAvailabilityDTO>>.WithMessage(false, ReservationRules.MsgCheckOutDay, nameof(query.To));
            if (ReservationRules.StayTooLong(from, to))
                return APIResponseWith<List<ReservationAvailabilityDTO>>.WithMessage(false, ReservationRules.MsgStayTooLong, nameof(query.To));
            var settings = await StockSettingsAsync(ct);
            var checkIn = ReservationRules.StayStamp(ERentalType.Day, from, settings.StdIn);   // chỉ có ngày ⇒ giờ chuẩn (khách cũ / bên gọi theo ngày)
            var checkOut = ReservationRules.StayStamp(ERentalType.Day, to, settings.StdOut);
            return APIResponseWith<List<ReservationAvailabilityDTO>>.StatusOk(await _availability.GetByWindowAsync(query.RoomTypeId, checkIn, checkOut, settings, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ReservationAvailabilityDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Thuê ngày: tra VW-08 MỘT lần mỗi đêm (R-06-02-9), thiếu ⇒ <c>THIEU_GIA</c> (R-06-02-10). Thuê giờ: tra thử bảng giá giờ (<c>MinutesBlock + 1</c> phút), thiếu ⇒ <c>THIEU_MOC_GIO</c> (R-06-02-11). Không ghi.</remarks>
    public async Task<APIResponse<ReservationPriceQuoteDTO>> GetPriceQuote(ReservationPriceQuoteQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.From is not { } from || query.To is not { } to || query.RentalType is not { } rental)
                return APIResponseWith<ReservationPriceQuoteDTO>.WithMessage(false, ReservationRules.MsgRentalRequired, nameof(query.RentalType));
            if (to < from || ReservationRules.StayTooLong(from, to))
                return APIResponseWith<ReservationPriceQuoteDTO>.WithMessage(false, to < from ? ReservationRules.MsgCheckOutDay : ReservationRules.MsgStayTooLong, nameof(query.To));
            var hotel = await CurrentHotelAsync(ct);
            var groupId = query.PartnerGroupId;
            if (groupId <= 0 && query.PartnerId is { } partnerId)
                groupId = (await _partners.FirstOrDefaultAsync(x => x.Id == partnerId, cancellationToken: ct))?.PartnerGroupId ?? 0;
            var quote = await QuoteAsync(hotel?.Id ?? 0, query.RoomTypeId, groupId, rental, from, to, hotel?.MinutesBlock ?? 10, ct);
            return APIResponseWith<ReservationPriceQuoteDTO>.StatusOk(quote);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationPriceQuoteDTO>(ex); }
    }

    /// <summary>Tra giá một (loại phòng, nhóm nguồn khách) cho khoảng ngày; dùng chung cho tham khảo và lúc lưu (dưới khoá).</summary>
    private async Task<ReservationPriceQuoteDTO> QuoteAsync(int hotelId, int roomTypeId, int partnerGroupId, ERentalType rental, DateTime from, DateTime to, int minutesBlock, CancellationToken ct)
    {
        var quote = new ReservationPriceQuoteDTO();
        if (rental == ERentalType.Hour)
        {
            var hour = await _hourPrices.LookupAsync(new HourPriceRequest(hotelId, roomTypeId, partnerGroupId, minutesBlock + 1, from.Date), ct);
            if (!hour.Success && hour.Reason is HourPriceResult.MissingTier or HourPriceResult.MissingDayPrice)
            {
                quote.MissingCode = ReservationRules.CodeMissingTier;
                quote.MissingMessage = hour.Message;
            }

            return quote;
        }

        // VW-08 dạng KHOẢNG: MỘT lần đọc cho mọi đêm [from, to) (cùng đường đọc với dạng một ngày — R-04-01-44); từ chối cả lời gọi ⇒ mọi đêm thiếu giá (review #28 đợt 2, bỏ N+1).
        if (from.Date < to.Date)
        {
            var range = await _dayPrices.GetDayPriceRangeAsync(new DayPriceRangeQuery(hotelId, [roomTypeId], partnerGroupId, from.Date, to.Date.AddDays(-1)), ct);
            var cells = range.IsAccepted ? range.Rows.Where(x => x.RoomTypeId == roomTypeId).ToDictionary(x => x.Date.Date) : [];
            for (var night = from.Date; night < to.Date; night = night.AddDays(1))
            {
                var cell = cells.GetValueOrDefault(night);
                var missing = cell?.Price is null;
                quote.Nights.Add(new ReservationPriceNightDTO { Date = night, Price = cell?.Price, IsNET = cell?.IsNET, Reason = missing ? ReservationRules.CodeMissingPrice : null });
            }
        }

        if (quote.Nights.Any(x => x.Reason is not null))
            quote.MissingCode = ReservationRules.CodeMissingPrice;
        return quote;
    }
}
