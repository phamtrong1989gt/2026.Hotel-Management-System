using System.Globalization;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IHourPriceLookup"/>: đầu vào → khách sạn đang mở → loại phòng + nhóm thuộc khách sạn → số phút tính = <c>max(0, Minutes − Hotel.MinutesBlock)</c> (đọc MỖI lần tra) → số giờ tính → tiêu đề đang bật của bộ ba → vượt mốc cao nhất thì giữ mốc hoặc chuyển giá ngày → chọn mốc theo <c>HourTierMode</c> → giá theo thứ (R-04-02-34…39).
/// Giá ngày đọc thẳng qua <see cref="ITicketPriceForDayRepository"/>, không phụ thuộc dịch vụ giá ngày. Không ghi gì.
/// </summary>
public class HourPriceLookup : IHourPriceLookup
{
    private readonly ITicketPriceForHourRepository _repository;
    private readonly ITicketPriceForHourItemRepository _itemRepository;
    private readonly ITicketPriceHourSettingRepository _hourSettingRepository;
    private readonly ITicketPriceForDayRepository _dayRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;

    /// <summary>Hàm làm gì: khởi tạo với các repository chỉ đọc và ngữ cảnh khách sạn. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="repository">Tiêu đề giá giờ (có phạm vi).</param>
    /// <param name="itemRepository">Mốc giá giờ.</param>
    /// <param name="hourSettingRepository">Tham số giá giờ.</param>
    /// <param name="dayRepository">Giá ngày.</param>
    /// <param name="roomTypeRepository">Loại phòng.</param>
    /// <param name="partnerGroupRepository">Nhóm nguồn khách.</param>
    /// <param name="hotelRepository">Khách sạn (phút ân hạn).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    public HourPriceLookup(
        ITicketPriceForHourRepository repository,
        ITicketPriceForHourItemRepository itemRepository,
        ITicketPriceHourSettingRepository hourSettingRepository,
        ITicketPriceForDayRepository dayRepository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext)
    {
        _repository = repository;
        _itemRepository = itemRepository;
        _hourSettingRepository = hourSettingRepository;
        _dayRepository = dayRepository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá đã lưu của loại phòng / nhóm đã Ngừng sử dụng vẫn tra được (R-04-02-2). Không có tiêu đề bật, tiêu đề chưa có mốc, hoặc không có mốc khớp ⇒ <c>THIEU_MOC_GIO</c> kèm số giờ (R-04-02-37/38).
    /// Khi thiếu giá KHÔNG thay bằng giá nhóm khác, loại phòng khác hay bộ giá khác, trừ chuyển giá ngày (R-04-02-4/37). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<HourPriceResult> LookupAsync(HourPriceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // [Guard] Thiếu / sai đầu vào, mã gói giá hoặc loại phụ phí khác trống ⇒ từ chối lời gọi (R-04-02-39).
        if (request.RoomTypeId is not { } roomTypeId || request.PartnerGroupId is not { } partnerGroupId || request.Minutes is not { } minutes || request.Date is not { } date)
            return Invalid("Thiếu loại phòng, nhóm nguồn khách, số phút hoặc ngày tra giá giờ");
        if (minutes < 0)
            return Invalid("Số phút không được âm");
        if (request.RatePlanId is not null)
            return Invalid("RatePlanId phải để trống ở giai đoạn 1");
        if (request.EalType is not null)
            return Invalid("Tra giá giờ không nhận loại phụ phí (EalType phải để trống)");

        // [Guard] Khách sạn của lời gọi phải là khách sạn đang mở (R-04-02-1/39).
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        if (request.HotelId != hotelId)
            return Invalid("Khách sạn của lời gọi không phải khách sạn đang mở");

        // [Guard] Loại phòng và nhóm phải thuộc khách sạn (R-04-02-2/39). Truy vấn theo điều kiện trên repository có phạm vi: khách sạn khác ⇒ không thấy.
        var roomType = await _roomTypeRepository.FirstOrDefaultAsync(x => x.Id == roomTypeId, cancellationToken: ct);
        var group = (await _partnerGroupRepository.SearchTopAsync(1, x => x.Id == partnerGroupId, q => q.OrderBy(x => x.Id),
            x => new PartnerGroup { Id = x.Id, HotelId = x.HotelId, Name = x.Name, Status = x.Status }, ct)).FirstOrDefault();   // chỉ bốn cột được phép đọc (R-04-02-3)
        if (roomType is null || group is null)
            return new HourPriceResult { Reason = HourPriceResult.ReferenceInvalid, Message = "Loại phòng hoặc nhóm nguồn khách không thuộc khách sạn" };

        var hotel = await _hotelRepository.GetSingleAsync(true, x => x.Id == hotelId, ct);
        if (hotel is null)
            return Invalid("Khách sạn không tồn tại");

        var billable = (int)Math.Max(0L, (long)minutes - hotel.MinutesBlock);
        var charged = RatePriceRules.ChargedHours(billable);
        var missing = new HourPriceResult
        {
            Reason = HourPriceResult.MissingTier,
            Message = $"Thiếu mốc giá giờ của loại phòng '{roomType.Name}', nhóm nguồn khách '{group.Name}' cho số giờ tính {charged}",
            ChargedHours = charged,
        };

        var header = await _repository.FirstOrDefaultAsync(x => x.RoomTypeId == roomTypeId && x.PartnerGroupId == partnerGroupId && x.IsActive, cancellationToken: ct);
        if (header is null)
            return missing;

        var items = await _itemRepository.GetAllAsync(x => x.TicketPriceForHourId == header.Id, ct);
        if (items.Count == 0)
            return missing;

        var setting = await _hourSettingRepository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var highest = items.MaxBy(x => x.Hour)!;
        if (charged > highest.Hour)
        {
            if (!TicketPriceForHourRules.SwitchesToDayPrice(charged, highest.Hour, setting?.HourToDayAfterHours))
                return FromTier(highest, date, charged, HourPriceResult.AboveHighestTier);

            return await FromDayPriceAsync(roomType, group, date.Date, charged, highest.Hour + setting!.HourToDayAfterHours!.Value, ct);
        }

        var selected = TicketPriceForHourRules.SelectTier(items, charged, setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow);
        return selected is null ? missing : FromTier(selected, date, charged, notice: null);
    }

    /// <summary>Hàm làm gì: giá của mốc theo thứ của ngày (R-04-02-36). Tham số: mốc, ngày, số giờ tính, lưu ý. Trả về: kết quả thành công. Tác dụng phụ: không.</summary>
    private static HourPriceResult FromTier(TicketPriceForHourItem item, DateTime date, int charged, string? notice) => new()
    {
        Price = TicketPriceForHourRules.PriceFor(item, date.DayOfWeek),
        IsNET = item.IsNET,
        PriceBasis = HourPriceResult.HourPriceBasis,
        AppliedHour = item.Hour,
        ChargedHours = charged,
        Notice = notice,
    };

    /// <summary>
    /// Hàm làm gì: lấy ô giá ngày đúng (khách sạn đang mở, nhóm, loại phòng, ngày); thiếu ⇒ <c>THIEU_GIA</c> nêu số giờ tính và ô thiếu, KHÔNG dùng giá mốc (R-04-02-37 c). Tham số: loại phòng, nhóm, ngày, số giờ tính, ngưỡng giờ (mốc cao nhất cộng N), <paramref name="ct"/>. Trả về: kết quả. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<HourPriceResult> FromDayPriceAsync(RoomType roomType, PartnerGroup group, DateTime date, int charged, int threshold, CancellationToken ct)
    {
        var cell = await _dayRepository.FirstOrDefaultAsync(x => x.RoomTypeId == roomType.Id && x.PartnerGroupId == group.Id && x.Date == date, cancellationToken: ct);
        if (cell is null)
            return new HourPriceResult
            {
                Reason = HourPriceResult.MissingDayPrice,
                Message = $"Thuê giờ từ {threshold} giờ tính giá ngày nhưng chưa có giá ngày {date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} của {roomType.Name}, {group.Name} (số giờ tính {charged})",
                ChargedHours = charged,
            };

        return new HourPriceResult { Price = cell.Price, IsNET = cell.IsNET, PriceBasis = HourPriceResult.DayPriceBasis, ChargedHours = charged };
    }

    /// <summary>Hàm làm gì: kết quả từ chối đầu vào. Tham số: <paramref name="message"/>. Trả về: kết quả. Tác dụng phụ: không.</summary>
    private static HourPriceResult Invalid(string message) => new() { Reason = HourPriceResult.InputInvalid, Message = message };
}
