using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IEarlyLatePriceLookup"/>: đầu vào → loại phòng + nhóm thuộc khách sạn → số phút tính = <c>Minutes − Hotel.MinutesBlock</c> (đọc MỖI lần tra) → số giờ tính → tiêu đề đang bật của bộ ba → mốc cùng loại → chọn mốc theo <c>HourTierMode</c> → giá theo thứ (R-04-03-33…37).
/// Mọi truy vấn qua repository có phạm vi (mốc: qua tiêu đề đã lọc); không ghi gì. <c>HourToDayAfterHours</c> không áp cho phụ phí (R-04-03-32).
/// </summary>
public class EarlyLatePriceLookup : IEarlyLatePriceLookup
{
    private readonly ITicketPriceEALCheckInRepository _repository;
    private readonly ITicketPriceEALCheckInItemRepository _itemRepository;
    private readonly ITicketPriceHourSettingRepository _hourSettingRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IHotelRepository _hotelRepository;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ tra với các repository chỉ đọc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="repository">Tiêu đề phụ phí (có phạm vi).</param>
    /// <param name="itemRepository">Mốc giờ.</param>
    /// <param name="hourSettingRepository">Tham số giá theo giờ (có phạm vi).</param>
    /// <param name="roomTypeRepository">Loại phòng (có phạm vi).</param>
    /// <param name="partnerGroupRepository">Nhóm nguồn khách (có phạm vi).</param>
    /// <param name="hotelRepository">Khách sạn — phút ân hạn.</param>
    public EarlyLatePriceLookup(
        ITicketPriceEALCheckInRepository repository,
        ITicketPriceEALCheckInItemRepository itemRepository,
        ITicketPriceHourSettingRepository hourSettingRepository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IHotelRepository hotelRepository)
    {
        _repository = repository;
        _itemRepository = itemRepository;
        _hourSettingRepository = hourSettingRepository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _hotelRepository = hotelRepository;
    }

    /// <inheritdoc />
    public async Task<EarlyLatePriceResult> LookupAsync(EarlyLatePriceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // [Guard] Thiếu / sai đầu vào ⇒ từ chối lời gọi (R-04-03-38).
        if (request.RoomTypeId is not { } roomTypeId || request.PartnerGroupId is not { } partnerGroupId || request.Minutes is not { } minutes || request.Date is not { } date)
            return Invalid("Thiếu loại phòng, nhóm nguồn khách, số phút hoặc ngày tra phụ phí");
        if (request.EalType is not (0 or 1))
            return Invalid("Loại phụ phí chỉ nhận 0 (đến sớm) hoặc 1 (về muộn)");
        if (request.RatePlanId is not null)
            return Invalid("RatePlanId phải để trống ở giai đoạn 1");

        var hotelId = request.HotelId;
        // [Guard] Loại phòng và nhóm phải thuộc đúng khách sạn của lời gọi (R-04-03-2/38). Truy vấn theo điều kiện trên repository có phạm vi: khách sạn khác ⇒ không thấy.
        if (!await _roomTypeRepository.AnyAsync(x => x.Id == roomTypeId && x.HotelId == hotelId, ct)
            || !await _partnerGroupRepository.AnyAsync(x => x.Id == partnerGroupId && x.HotelId == hotelId, ct))
            return new EarlyLatePriceResult { Reason = EarlyLatePriceResult.ReferenceInvalid, Message = "Loại phòng hoặc nhóm nguồn khách không thuộc khách sạn" };

        var hotel = await _hotelRepository.GetSingleAsync(true, x => x.Id == hotelId, ct);
        if (hotel is null)
            return Invalid("Khách sạn không tồn tại");

        // [Guard] Số phút tính ≤ 0 là đầu vào sai: KHÔNG trả giá mốc nhỏ nhất, KHÔNG trả thiếu mốc (R-04-03-33).
        var billable = (long)minutes - hotel.MinutesBlock;
        if (billable <= 0)
            return Invalid("Số phút lệch không vượt phút ân hạn của khách sạn");

        var charged = RatePriceRules.ChargedHours((int)Math.Min(billable, int.MaxValue));
        var type = (ETicketPriceEALCheckInItemType)request.EalType.Value;
        var missing = new EarlyLatePriceResult
        {
            Reason = EarlyLatePriceResult.MissingTier,
            Message = $"Thiếu mốc giờ phụ phí {type.ToDisplayName()} cho số giờ tính {charged}",
            ChargedHours = charged,
            Type = type,
        };

        var header = await _repository.FirstOrDefaultAsync(x => x.HotelId == hotelId && x.RoomTypeId == roomTypeId && x.PartnerGroupId == partnerGroupId && x.IsActive, cancellationToken: ct);
        if (header is null)
            return missing;

        var items = await _itemRepository.GetAllAsync(x => x.TicketPriceEALCheckInId == header.Id && x.Type == type, ct);
        var setting = await _hourSettingRepository.FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken: ct);
        var (item, exceeded) = TicketPriceEALRules.SelectTier(items, charged, setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow);
        if (item is null)
            return missing with { TicketPriceEALCheckInId = header.Id };

        return new EarlyLatePriceResult
        {
            Price = TicketPriceEALRules.PriceFor(item, date.DayOfWeek),
            IsNET = item.IsNET,
            Notice = exceeded ? EarlyLatePriceResult.AboveHighestTier : null,
            PriceBasis = EarlyLatePriceResult.EalPriceBasis,
            ChargedHours = charged,
            Type = type,
            TicketPriceEALCheckInId = header.Id,
            ItemId = item.Id,
            ItemHour = item.Hour,
        };
    }

    /// <summary>Hàm làm gì: dựng kết quả «đầu vào sai». Tham số: <paramref name="message"/>. Trả về: kết quả không giá. Tác dụng phụ: không.</summary>
    /// <param name="message">Giải thích.</param>
    /// <returns>Kết quả <c>INPUT_INVALID</c>.</returns>
    private static EarlyLatePriceResult Invalid(string message) => new() { Reason = EarlyLatePriceResult.InputInvalid, Message = message };
}
