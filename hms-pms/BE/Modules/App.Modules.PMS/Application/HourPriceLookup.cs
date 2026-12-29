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
    public async Task<HourPriceResult> LookupAsync(HourPriceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return (await LookupManyAsync([request], ct))[0];
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Giá đã lưu của loại phòng / nhóm đã Ngừng sử dụng vẫn tra được (R-04-02-2). Không có tiêu đề bật, tiêu đề chưa có mốc, hoặc không có mốc khớp ⇒ <c>THIEU_MOC_GIO</c> kèm số giờ (R-04-02-37/38).
    /// Khi thiếu giá KHÔNG thay bằng giá nhóm khác, loại phòng khác hay bộ giá khác, trừ chuyển giá ngày (R-04-02-4/37). Đọc theo tập, từng bước; không còn lời gọi nào chờ thì dừng, không đọc bước sau. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<IReadOnlyList<HourPriceResult>> LookupManyAsync(IReadOnlyList<HourPriceRequest> requests, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var results = new HourPriceResult[requests.Count];
        var open = new List<Ask>();
        for (var i = 0; i < requests.Count; i++)
        {
            // [Guard] Thiếu / sai đầu vào, mã gói giá hoặc loại phụ phí khác trống ⇒ từ chối lời gọi (R-04-02-39).
            if (CheckInput(requests[i]) is { } bad)
                results[i] = bad;
            else
                open.Add(new Ask(i, requests[i].HotelId, requests[i].RoomTypeId!.Value, requests[i].PartnerGroupId!.Value, requests[i].Minutes!.Value, requests[i].Date!.Value));
        }

        // Ghi kết quả của các lời gọi trả lời được ở bước này rồi bỏ chúng khỏi danh sách chờ; true ⇒ không còn lời gọi nào chờ.
        bool Settle(Func<Ask, HourPriceResult?> answer)
        {
            open.RemoveAll(x =>
            {
                if (answer(x) is not { } result)
                    return false;
                results[x.Index] = result;
                return true;
            });
            return open.Count == 0;
        }

        if (open.Count == 0)
            return results;

        // [Guard] Khách sạn của lời gọi phải là khách sạn đang mở (R-04-02-1/39).
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        if (Settle(x => x.HotelId == hotelId ? null : Invalid("Khách sạn của lời gọi không phải khách sạn đang mở")))
            return results;

        // [Guard] Loại phòng và nhóm phải thuộc khách sạn (R-04-02-2/39). Truy vấn theo điều kiện trên repository có phạm vi: khách sạn khác ⇒ không thấy.
        var typeIds = open.Select(x => x.RoomTypeId).Distinct().ToList();
        var groupIds = open.Select(x => x.PartnerGroupId).Distinct().ToList();
        var roomTypes = (await _roomTypeRepository.SearchAsync(predicate: x => typeIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);
        var groups = (await _partnerGroupRepository.SearchAsync(predicate: x => groupIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.Name);   // chỉ cột được phép đọc (R-04-02-3)
        if (Settle(x => roomTypes.ContainsKey(x.RoomTypeId) && groups.ContainsKey(x.PartnerGroupId)
            ? null
            : new HourPriceResult { Reason = HourPriceResult.ReferenceInvalid, Message = "Loại phòng hoặc nhóm đối tác không thuộc khách sạn" }))
            return results;

        var hotel = await _hotelRepository.GetSingleAsync(true, x => x.Id == hotelId, ct);
        if (hotel is null)
        {
            Settle(_ => Invalid("Khách sạn không tồn tại"));
            return results;
        }

        int Charged(Ask x) => RatePriceRules.ChargedHours((int)Math.Max(0L, (long)x.Minutes - hotel.MinutesBlock));
        HourPriceResult Missing(Ask x) => new()
        {
            Reason = HourPriceResult.MissingTier,
            Message = $"Thiếu mốc giá giờ của loại phòng '{roomTypes[x.RoomTypeId]}', nhóm đối tác '{groups[x.PartnerGroupId]}' cho số giờ tính {Charged(x)}",
            ChargedHours = Charged(x),
        };

        // Mỗi cặp (loại phòng, nhóm) có tối đa MỘT tiêu đề đang bật (chỉ mục duy nhất có lọc ở CSDL).
        var headers = (await _repository.SearchAsync(predicate: x => typeIds.Contains(x.RoomTypeId) && groupIds.Contains(x.PartnerGroupId) && x.IsActive,
            select: x => new { x.Id, x.RoomTypeId, x.PartnerGroupId }, cancellationToken: ct)).ToDictionary(x => (x.RoomTypeId, x.PartnerGroupId), x => x.Id);
        if (Settle(x => headers.ContainsKey((x.RoomTypeId, x.PartnerGroupId)) ? null : Missing(x)))
            return results;

        var headerIds = open.Select(x => headers[(x.RoomTypeId, x.PartnerGroupId)]).Distinct().ToList();
        var tiers = (await _itemRepository.GetAllAsync(x => headerIds.Contains(x.TicketPriceForHourId), ct)).ToLookup(x => x.TicketPriceForHourId);
        List<TicketPriceForHourItem> TiersOf(Ask x) => tiers[headers[(x.RoomTypeId, x.PartnerGroupId)]].ToList();
        if (Settle(x => TiersOf(x).Count == 0 ? Missing(x) : null))
            return results;

        var setting = await _hourSettingRepository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        if (Settle(x => FromTiers(TiersOf(x), x.Date, Charged(x), setting, () => Missing(x))))
            return results;

        // Lời gọi còn lại: vượt mốc cao nhất tới ngưỡng chuyển giá ngày (R-04-02-37 c).
        var dates = open.Select(x => x.Date.Date).Distinct().ToList();
        var cells = (await _dayRepository.GetAllAsync(x => typeIds.Contains(x.RoomTypeId) && groupIds.Contains(x.PartnerGroupId) && dates.Contains(x.Date), ct))
            .ToDictionary(x => (x.RoomTypeId, x.PartnerGroupId, x.Date.Date));
        Settle(x => FromDayPrice(cells.GetValueOrDefault((x.RoomTypeId, x.PartnerGroupId, x.Date.Date)), roomTypes[x.RoomTypeId], groups[x.PartnerGroupId], x.Date.Date, Charged(x),
            TiersOf(x).Max(t => t.Hour) + setting!.HourToDayAfterHours!.Value));
        return results;
    }

    /// <summary>Một lời gọi hợp lệ còn chờ kết quả: vị trí trong danh sách gửi vào và các đầu vào đã chắc có giá trị.</summary>
    private sealed record Ask(int Index, int HotelId, int RoomTypeId, int PartnerGroupId, int Minutes, DateTime Date);

    /// <summary>Hàm làm gì: kiểm hình dạng MỘT lời gọi (R-04-02-39). Tham số: <paramref name="request"/>. Trả về: kết quả từ chối, hoặc null khi hợp lệ. Tác dụng phụ: không.</summary>
    private static HourPriceResult? CheckInput(HourPriceRequest request)
    {
        if (request.RoomTypeId is null || request.PartnerGroupId is null || request.Minutes is not { } minutes || request.Date is null)
            return Invalid("Thiếu loại phòng, nhóm đối tác, số phút hoặc ngày tra giá giờ");
        if (minutes < 0)
            return Invalid("Số phút không được âm");
        if (request.RatePlanId is not null)
            return Invalid("RatePlanId phải để trống ở giai đoạn 1");
        return request.EalType is null ? null : Invalid("Tra giá giờ không nhận loại phụ phí (EalType phải để trống)");
    }

    /// <summary>
    /// Hàm làm gì: chọn mốc giờ theo tham số của khách sạn (R-04-02-35, R-04-02-37 a, b). Tham số: các mốc của tiêu đề (ít nhất một), ngày, số giờ tính, tham số giá giờ, <paramref name="missing"/> — dựng kết quả khi không có mốc khớp.
    /// Trả về: giá mốc hoặc thiếu mốc; null ⇒ phải lấy giá ngày. Tác dụng phụ: không.
    /// </summary>
    private static HourPriceResult? FromTiers(List<TicketPriceForHourItem> items, DateTime date, int charged, TicketPriceHourSetting? setting, Func<HourPriceResult> missing)
    {
        var highest = items.MaxBy(x => x.Hour)!;
        if (charged > highest.Hour)
            return TicketPriceForHourRules.SwitchesToDayPrice(charged, highest.Hour, setting?.HourToDayAfterHours) ? null : FromTier(highest, date, charged, HourPriceResult.AboveHighestTier);

        var selected = TicketPriceForHourRules.SelectTier(items, charged, setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow);
        return selected is null ? missing() : FromTier(selected, date, charged, notice: null);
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
    /// Hàm làm gì: giá của ô giá ngày đúng (khách sạn đang mở, nhóm, loại phòng, ngày); thiếu ⇒ <c>THIEU_GIA</c> nêu số giờ tính và ô thiếu, KHÔNG dùng giá mốc (R-04-02-37 c). Tham số: ô giá ngày (null = thiếu), tên loại phòng, tên nhóm, ngày, số giờ tính, ngưỡng giờ (mốc cao nhất cộng N). Trả về: kết quả. Tác dụng phụ: không.
    /// </summary>
    private static HourPriceResult FromDayPrice(TicketPriceForDay? cell, string roomType, string group, DateTime date, int charged, int threshold)
    {
        if (cell is null)
            return new HourPriceResult
            {
                Reason = HourPriceResult.MissingDayPrice,
                Message = $"Thuê giờ từ {threshold} giờ tính giá ngày nhưng chưa có giá ngày {date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} của {roomType}, {group} (số giờ tính {charged})",
                ChargedHours = charged,
            };

        return new HourPriceResult { Price = cell.Price, IsNET = cell.IsNET, PriceBasis = HourPriceResult.DayPriceBasis, ChargedHours = charged };
    }

    /// <summary>Hàm làm gì: kết quả từ chối đầu vào. Tham số: <paramref name="message"/>. Trả về: kết quả. Tác dụng phụ: không.</summary>
    private static HourPriceResult Invalid(string message) => new() { Reason = HourPriceResult.InputInvalid, Message = message };
}
