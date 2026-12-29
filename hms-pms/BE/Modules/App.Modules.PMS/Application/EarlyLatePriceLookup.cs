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
        return (await LookupManyAsync([request], ct))[0];
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Đọc theo tập, từng bước; không còn lời gọi nào chờ thì dừng, không đọc bước sau. [Side-effect] Không ghi.</remarks>
    public async Task<IReadOnlyList<EarlyLatePriceResult>> LookupManyAsync(IReadOnlyList<EarlyLatePriceRequest> requests, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var results = new EarlyLatePriceResult[requests.Count];
        var open = new List<Ask>();
        for (var i = 0; i < requests.Count; i++)
        {
            // [Guard] Thiếu / sai đầu vào ⇒ từ chối lời gọi (R-04-03-38).
            if (CheckInput(requests[i]) is { } bad)
                results[i] = bad;
            else
                open.Add(new Ask(i, requests[i].HotelId, requests[i].RoomTypeId!.Value, requests[i].PartnerGroupId!.Value, (ETicketPriceEALCheckInItemType)requests[i].EalType!.Value, requests[i].Minutes!.Value, requests[i].Date!.Value));
        }

        // Ghi kết quả của các lời gọi trả lời được ở bước này rồi bỏ chúng khỏi danh sách chờ; true ⇒ không còn lời gọi nào chờ.
        bool Settle(Func<Ask, EarlyLatePriceResult?> answer)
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

        // [Guard] Loại phòng và nhóm phải thuộc đúng khách sạn của lời gọi (R-04-03-2/38). Truy vấn theo điều kiện trên repository có phạm vi: khách sạn khác ⇒ không thấy.
        var typeIds = open.Select(x => x.RoomTypeId).Distinct().ToList();
        var groupIds = open.Select(x => x.PartnerGroupId).Distinct().ToList();
        var roomTypes = (await _roomTypeRepository.SearchAsync(predicate: x => typeIds.Contains(x.Id), select: x => new { x.Id, x.HotelId }, cancellationToken: ct)).Select(x => (x.HotelId, x.Id)).ToHashSet();
        var groups = (await _partnerGroupRepository.SearchAsync(predicate: x => groupIds.Contains(x.Id), select: x => new { x.Id, x.HotelId }, cancellationToken: ct)).Select(x => (x.HotelId, x.Id)).ToHashSet();
        if (Settle(x => roomTypes.Contains((x.HotelId, x.RoomTypeId)) && groups.Contains((x.HotelId, x.PartnerGroupId))
            ? null
            : new EarlyLatePriceResult { Reason = EarlyLatePriceResult.ReferenceInvalid, Message = "Loại phòng hoặc nhóm đối tác không thuộc khách sạn" }))
            return results;

        var hotelIds = open.Select(x => x.HotelId).Distinct().ToList();
        var blocks = (await _hotelRepository.SearchAsync(predicate: x => hotelIds.Contains(x.Id), select: x => new { x.Id, x.MinutesBlock }, cancellationToken: ct)).ToDictionary(x => x.Id, x => x.MinutesBlock);
        long Billable(Ask x) => (long)x.Minutes - blocks[x.HotelId];
        if (Settle(x =>
        {
            if (!blocks.ContainsKey(x.HotelId))
                return Invalid("Khách sạn không tồn tại");
            // [Guard] Số phút tính ≤ 0 là đầu vào sai: KHÔNG trả giá mốc nhỏ nhất, KHÔNG trả thiếu mốc (R-04-03-33).
            return Billable(x) <= 0 ? Invalid("Số phút lệch không vượt phút ân hạn của khách sạn") : null;
        }))
            return results;

        int Charged(Ask x) => RatePriceRules.ChargedHours((int)Math.Min(Billable(x), int.MaxValue));
        EarlyLatePriceResult Missing(Ask x, int? headerId = null) => new()
        {
            Reason = EarlyLatePriceResult.MissingTier,
            Message = $"Thiếu mốc giờ phụ phí {x.Type.ToDisplayName()} cho số giờ tính {Charged(x)}",
            ChargedHours = Charged(x),
            Type = x.Type,
            TicketPriceEALCheckInId = headerId,
        };

        // Mỗi bộ (khách sạn, loại phòng, nhóm) có tối đa MỘT tiêu đề đang bật (chỉ mục duy nhất có lọc ở CSDL).
        var headers = (await _repository.SearchAsync(predicate: x => hotelIds.Contains(x.HotelId) && typeIds.Contains(x.RoomTypeId) && groupIds.Contains(x.PartnerGroupId) && x.IsActive,
            select: x => new { x.Id, x.HotelId, x.RoomTypeId, x.PartnerGroupId }, cancellationToken: ct)).ToDictionary(x => (x.HotelId, x.RoomTypeId, x.PartnerGroupId), x => x.Id);
        if (Settle(x => headers.ContainsKey((x.HotelId, x.RoomTypeId, x.PartnerGroupId)) ? null : Missing(x)))
            return results;

        var headerIds = open.Select(x => headers[(x.HotelId, x.RoomTypeId, x.PartnerGroupId)]).Distinct().ToList();
        var tiers = (await _itemRepository.GetAllAsync(x => headerIds.Contains(x.TicketPriceEALCheckInId), ct)).ToLookup(x => (x.TicketPriceEALCheckInId, x.Type));
        var modes = (await _hourSettingRepository.SearchAsync(predicate: x => hotelIds.Contains(x.HotelId), select: x => new { x.HotelId, x.HourTierMode }, cancellationToken: ct)).ToDictionary(x => x.HotelId, x => x.HourTierMode);
        Settle(x =>
        {
            var headerId = headers[(x.HotelId, x.RoomTypeId, x.PartnerGroupId)];
            var charged = Charged(x);
            var (item, exceeded) = TicketPriceEALRules.SelectTier(tiers[(headerId, x.Type)].ToList(), charged, modes.GetValueOrDefault(x.HotelId, EHourTierMode.SmallestNotBelow));
            if (item is null)
                return Missing(x, headerId);

            return new EarlyLatePriceResult
            {
                Price = TicketPriceEALRules.PriceFor(item, x.Date.DayOfWeek),
                IsNET = item.IsNET,
                Notice = exceeded ? EarlyLatePriceResult.AboveHighestTier : null,
                PriceBasis = EarlyLatePriceResult.EalPriceBasis,
                ChargedHours = charged,
                Type = x.Type,
                TicketPriceEALCheckInId = headerId,
                ItemId = item.Id,
                ItemHour = item.Hour,
            };
        });
        return results;
    }

    /// <summary>Một lời gọi hợp lệ còn chờ kết quả: vị trí trong danh sách gửi vào và các đầu vào đã chắc có giá trị.</summary>
    private sealed record Ask(int Index, int HotelId, int RoomTypeId, int PartnerGroupId, ETicketPriceEALCheckInItemType Type, int Minutes, DateTime Date);

    /// <summary>Hàm làm gì: kiểm hình dạng MỘT lời gọi (R-04-03-38). Tham số: <paramref name="request"/>. Trả về: kết quả từ chối, hoặc null khi hợp lệ. Tác dụng phụ: không.</summary>
    private static EarlyLatePriceResult? CheckInput(EarlyLatePriceRequest request)
    {
        if (request.RoomTypeId is null || request.PartnerGroupId is null || request.Minutes is null || request.Date is null)
            return Invalid("Thiếu loại phòng, nhóm đối tác, số phút hoặc ngày tra phụ phí");
        if (request.EalType is not (0 or 1))
            return Invalid("Loại phụ phí chỉ nhận 0 (đến sớm) hoặc 1 (về muộn)");
        return request.RatePlanId is null ? null : Invalid("RatePlanId phải để trống ở giai đoạn 1");
    }

    /// <summary>Hàm làm gì: dựng kết quả «đầu vào sai». Tham số: <paramref name="message"/>. Trả về: kết quả không giá. Tác dụng phụ: không.</summary>
    /// <param name="message">Giải thích.</param>
    /// <returns>Kết quả <c>INPUT_INVALID</c>.</returns>
    private static EarlyLatePriceResult Invalid(string message) => new() { Reason = EarlyLatePriceResult.InputInvalid, Message = message };
}
