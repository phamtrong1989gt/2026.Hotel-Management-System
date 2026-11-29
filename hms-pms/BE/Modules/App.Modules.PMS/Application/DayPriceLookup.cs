using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IDayPriceLookup"/>: đối chiếu khách sạn của lời gọi với khách sạn của request, loại phòng và nhóm phải thuộc khách sạn đó (loại / nhóm đã Ngừng sử dụng vẫn tra được — R-04-01-3, 43), rồi đọc ô giá qua repository có phạm vi.
/// <para>Phụ thuộc: ba repository CHỈ ĐỌC và <see cref="IHotelContext"/>. Ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).</para>
/// </summary>
public sealed class DayPriceLookup : IDayPriceLookup
{
    private readonly ITicketPriceForDayRepository _repository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPartnerGroupRepository _partnerGroupRepository;
    private readonly IHotelContext _hotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ tra giá. Tham số: các phụ thuộc nêu ở mô tả lớp. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="repository">Repository giá theo ngày.</param>
    /// <param name="roomTypeRepository">Repository loại phòng.</param>
    /// <param name="partnerGroupRepository">Repository nhóm nguồn khách.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public DayPriceLookup(
        ITicketPriceForDayRepository repository,
        IRoomTypeRepository roomTypeRepository,
        IPartnerGroupRepository partnerGroupRepository,
        IHotelContext hotelContext)
    {
        _repository = repository;
        _roomTypeRepository = roomTypeRepository;
        _partnerGroupRepository = partnerGroupRepository;
        _hotelContext = hotelContext;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dùng chung đường đọc của dạng khoảng với khoảng đúng một ngày nên hai dạng luôn cho cùng kết quả (R-04-01-44). Thiếu giá kèm câu nêu ngày, mã loại phòng, tên nhóm (R-04-01-41).</remarks>
    public async Task<DayPriceLookupResult> GetDayPriceAsync(DayPriceQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var read = await ReadAsync(
            new DayPriceRangeQuery(query.HotelId, [query.RoomTypeId], query.PartnerGroupId, query.Date, query.Date,
                query.RentalType, query.RatePlanId, query.Minutes, query.EalType), ct);
        if (read.Rejected is { } code)
            return new DayPriceLookupResult { ErrorCode = code, ErrorMessage = MessageOf(code) };

        var row = read.Rows[0];
        if (row.Price is not null)
            return new DayPriceLookupResult { IsAccepted = true, Price = row.Price, IsNET = row.IsNET, PriceBasis = DayPriceLookupCodes.Day };

        return new DayPriceLookupResult
        {
            IsAccepted = true,
            Reason = DayPriceLookupCodes.MissingPrice,
            Message = $"Thiếu giá ngày {DayPriceRules.DisplayDate(row.Date)} của loại phòng '{read.RoomTypes[0].Code}', nhóm nguồn khách '{read.Group!.Name}'",
        };
    }

    /// <inheritdoc />
    public async Task<DayPriceRangeResult> GetDayPriceRangeAsync(DayPriceRangeQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var read = await ReadAsync(query, ct);
        return read.Rejected is { } code
            ? new DayPriceRangeResult { ErrorCode = code, ErrorMessage = MessageOf(code) }
            : new DayPriceRangeResult { IsAccepted = true, Rows = read.Rows };
    }

    /// <summary>
    /// Hàm làm gì: kiểm đầu vào rồi đọc một lần mọi ô giá của lời gọi, dựng đủ mọi cặp (loại phòng, ngày) sắp tăng dần. Trả về: mã từ chối (không dòng nào) hoặc các dòng kèm loại phòng và nhóm. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <remarks>[Rule] Sai một điều kiện ⇒ từ chối CẢ lời gọi, không cắt bớt (R-04-01-42, 43); không nhân hệ số cuối tuần / ngày lễ (R-04-01-44).</remarks>
    private async Task<(string? Rejected, List<DayPriceRangeRow> Rows, List<RoomType> RoomTypes, PartnerGroup? Group)> ReadAsync(DayPriceRangeQuery query, CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        // [Guard] Khách sạn khác, thiếu tham số, mã gói giá / số phút / loại phụ phí khác trống, kiểu thuê khác Day (R-04-01-40, 42).
        if (query.HotelId != hotelId || query.RatePlanId is not null || query.Minutes is not null || query.EalType is not null
            || query.RentalType != DayPriceLookupCodes.Day || query.RoomTypeIds is not { Count: > 0 }
            || query.FromDate is not { } fromDate || query.ToDate is not { } toDate || fromDate.Date > toDate.Date)
            return (DayPriceLookupCodes.InputInvalid, [], [], null);

        var from = fromDate.Date;
        var to = toDate.Date;
        // [Guard] Hơn 720 ngày tính cả hai đầu (R-04-01-43).
        if (DayPriceRules.InclusiveDays(from, to) > DayPriceRules.MaxLookupDays)
            return (DayPriceLookupCodes.RangeTooLarge, [], [], null);

        var roomTypeIds = query.RoomTypeIds.Distinct().OrderBy(x => x).ToList();
        var groupId = query.PartnerGroupId;
        var roomTypes = (await _roomTypeRepository.GetAllAsync(x => roomTypeIds.Contains(x.Id), ct)).OrderBy(x => x.Id).ToList();
        var group = (await _partnerGroupRepository.GetAllAsync(x => x.Id == groupId, ct)).FirstOrDefault();
        // [Guard] Loại phòng / nhóm không tồn tại hoặc khác khách sạn (truy vấn theo điều kiện đã lọc theo khách sạn) — R-04-01-2.
        if (group is null || roomTypes.Count != roomTypeIds.Count)
            return (DayPriceLookupCodes.InputInvalid, [], [], null);

        var cells = (await _repository.GetAllAsync(x => x.PartnerGroupId == groupId && roomTypeIds.Contains(x.RoomTypeId) && x.Date >= from && x.Date <= to, ct))
            .ToDictionary(x => (x.RoomTypeId, x.Date.Date));
        var days = DayPriceRules.InclusiveDays(from, to);
        var rows = new List<DayPriceRangeRow>(roomTypeIds.Count * days);
        foreach (var roomTypeId in roomTypeIds)
        {
            for (var offset = 0; offset < days; offset++)
            {
                var date = from.AddDays(offset);
                rows.Add(cells.TryGetValue((roomTypeId, date), out var cell)
                    ? new DayPriceRangeRow(roomTypeId, date, cell.Price, cell.IsNET, null)
                    : new DayPriceRangeRow(roomTypeId, date, null, null, DayPriceLookupCodes.MissingPrice));
            }
        }

        return (null, rows, roomTypes, group);
    }

    /// <summary>Hàm làm gì: thông điệp của một mã từ chối.</summary>
    private static string MessageOf(string code)
        => code == DayPriceLookupCodes.RangeTooLarge ? DayPriceMessages.LookupRangeTooLarge : DayPriceLookupCodes.InputInvalidMessage;
}
