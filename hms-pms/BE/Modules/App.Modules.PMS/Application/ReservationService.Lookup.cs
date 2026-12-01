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
    /// <remarks>[Rule] Chưa có dòng <c>TimeSystem</c> ⇒ <c>NO_SYSTEM_DATE</c> (khoá lệnh ghi, R-06-02 BR-M06-006). Hình thức thanh toán và nguồn đặt phòng chỉ gồm bản ghi ĐANG Sử dụng của khách sạn (R-06-02-3, -22).</remarks>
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
                SystemDate = system.Date, CheckInTimeStandard = hotel?.SettingCheckInTime, CheckOutTimeStandard = hotel?.SettingCheckOutTime,
                MaxRoomsPerReservation = hotel?.MaxRoomsPerReservation ?? 100, OverbookingLimit = hotel?.OverbookingLimit, MinutesBlock = hotel?.MinutesBlock ?? 10,
                HasRoomDayBinding = await _bindings.AnyAsync(x => x.BindingCode == HotelServiceBindingCodes.RoomDay, ct),
                HasRoomHourBinding = await _bindings.AnyAsync(x => x.BindingCode == HotelServiceBindingCodes.RoomHour, ct),
                Payments = payments.OrderBy(x => x.Name).Select(x => new ReservationOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                BookingStatuses = statuses.OrderBy(x => x.Name).Select(x => new ReservationOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
            };
            return APIResponseWith<ReservationFormContextDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationFormContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đối tác ĐANG Sử dụng của khách sạn đang mở, tối đa 20 (R-06-02-5); kèm nhóm nguồn khách, điện thoại, email. Ô LỌC danh sách (kể cả đối tác Ngừng) dùng cờ <c>Status</c> của dòng.</remarks>
    public async Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim();
            if (key.Length > ReservationRules.MaxKeywordLength)
                return APIResponseWith<List<ReservationPartnerOptionDTO>>.WithMessage(false, ReservationRules.MsgSearchLong, nameof(command.Key));
            var folded = AccentInsensitiveFilter.Contains<Partner>(key, x => x.Code, x => x.Name);
            var partners = await _partners.SearchTopAsync(MaxLookupItems, folded, q => q.OrderBy(x => x.Name), cancellationToken: ct);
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
    /// <remarks>[Rule] VW-02 dạng loại phòng cho [ngày nhận, ngày trả) (R-06-02-7). Chỉ để tham khảo; lúc lưu tồn được tính lại dưới khoá. Tồn có thể âm.</remarks>
    public async Task<APIResponse<List<ReservationAvailabilityDTO>>> GetAvailability(ReservationAvailabilityQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.From is not { } from || query.To is not { } to || to < from)
                return APIResponseWith<List<ReservationAvailabilityDTO>>.WithMessage(false, ReservationRules.MsgCheckOutDay, nameof(query.To));
            if (ReservationRules.StayTooLong(from, to))
                return APIResponseWith<List<ReservationAvailabilityDTO>>.WithMessage(false, ReservationRules.MsgStayTooLong, nameof(query.To));
            return APIResponseWith<List<ReservationAvailabilityDTO>>.StatusOk(await _availability.GetByRoomTypeAsync(query.RoomTypeId, from, to, ct));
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

        for (var night = from.Date; night < to.Date; night = night.AddDays(1))
        {
            var result = await _dayPrices.GetDayPriceAsync(new DayPriceQuery(hotelId, roomTypeId, partnerGroupId, night), ct);
            var missing = !result.IsAccepted || result.Price is null;
            quote.Nights.Add(new ReservationPriceNightDTO { Date = night, Price = result.Price, IsNET = result.IsNET, Reason = missing ? ReservationRules.CodeMissingPrice : null });
        }

        if (quote.Nights.Any(x => x.Reason is not null))
            quote.MissingCode = ReservationRules.CodeMissingPrice;
        return quote;
    }
}
