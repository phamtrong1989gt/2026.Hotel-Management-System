using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IPartnerDirectory"/> (VW-09 phần đối tác — R-03-02-25/26) trên repository có phạm vi khách sạn: chỉ đọc, chỉ cột nhóm (a), tên nhóm gắn theo lô.
/// Phụ thuộc: <see cref="IPartnerRepository"/>, <see cref="IPartnerGroupRepository"/>, <see cref="IHotelContext"/>.
/// </summary>
public class PartnerDirectory : IPartnerDirectory
{
    /// <summary>Số đối tác tối đa của tìm nhanh (R-03-02-25).</summary>
    private const int QuickSearchLimit = 20;

    /// <summary>Cỡ trang mặc định của dạng liệt kê (R-03-02-26).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa của dạng liệt kê (DC-14).</summary>
    private const int MaxPageSize = 100;

    private readonly ILogger _logger;
    private readonly IPartnerRepository _repository;
    private readonly IPartnerGroupRepository _groupRepository;
    private readonly IHotelContext _hotelContext;
    private readonly IMapper _mapper;

    /// <summary>Hàm làm gì: khởi tạo. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository đối tác (có phạm vi).</param>
    /// <param name="groupRepository">Repository nhóm (tên nhóm).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    public PartnerDirectory(ILogger<PartnerDirectory> logger, IPartnerRepository repository, IPartnerGroupRepository groupRepository, IHotelContext hotelContext, IMapper mapper)
    {
        _logger = logger;
        _repository = repository;
        _groupRepository = groupRepository;
        _hotelContext = hotelContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<PartnerDirectoryItemDTO>>> SearchAsync(int hotelId, string? term, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Truy vấn bắt buộc kèm HotelId (R-03-02-25).
            if (!await IsOwnHotelAsync(hotelId, ct))
                return APIResponseWith<List<PartnerDirectoryItemDTO>>.WithMessage(false, "Cần chỉ định khách sạn", "HotelId");

            var key = (term ?? string.Empty).Trim().ToLower();
            var rows = await _repository.SearchTopAsync(
                QuickSearchLimit,
                x => x.Status && (key == ""
                    || x.Code.ToLower().Contains(key)
                    || x.Name.ToLower().Contains(key)
                    || (x.Email != null && x.Email.ToLower().Contains(key))
                    || (x.Phone != null && x.Phone.ToLower().Contains(key))
                    || (x.Address != null && x.Address.ToLower().Contains(key))),
                q => q.OrderByDescending(x => x.Id),
                cancellationToken: ct);
            return APIResponseWith<List<PartnerDirectoryItemDTO>>.StatusOk(await ToItemsAsync(rows, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerDirectoryItemDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<PartnerDirectoryItemDTO>>> ListAsync(int hotelId, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Truy vấn bắt buộc kèm HotelId.
            if (!await IsOwnHotelAsync(hotelId, ct))
                return APIResponseWith<List<PartnerDirectoryItemDTO>>.WithMessage(false, "Cần chỉ định khách sạn", "HotelId");

            var size = ListStandard.ClampPageSize(pageSize, DefaultPageSize, MaxPageSize);
            var page = Math.Max(pageIndex, 1);
            var data = await _repository.SearchPagedAsync(page, size, x => true, q => q.OrderByDescending(x => x.Id), cancellationToken: ct);
            if (!data.Status)
                return APIResponseWith<List<PartnerDirectoryItemDTO>>.WithMessage(false, data.Message);
            return APIResponseWith<List<PartnerDirectoryItemDTO>>.WithData(await ToItemsAsync(data.Data, ct), data.Total ?? 0, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<PartnerDirectoryItemDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<PartnerDirectoryItemDTO>> GetAsync(int hotelId, int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Truy vấn bắt buộc kèm HotelId.
            if (!await IsOwnHotelAsync(hotelId, ct))
                return APIResponseWith<PartnerDirectoryItemDTO>.WithMessage(false, "Cần chỉ định khách sạn", "HotelId");

            // Truy vấn THEO ĐIỀU KIỆN: bản ghi khách sạn khác chỉ bị LỌC ⇒ «Dữ liệu không tồn tại» (R-03-02-26).
            var row = await _repository.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (row == null)
                return APIResponseWith<PartnerDirectoryItemDTO>.WithMessage(false, ResponseMessages.NotFound);
            return APIResponseWith<PartnerDirectoryItemDTO>.StatusOk((await ToItemsAsync([row], ct))[0]);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDirectoryItemDTO>(ex); }
    }

    /// <summary>Hàm làm gì: kiểm <paramref name="hotelId"/> của lời gọi. Trả về: false khi ≤ 0 (thiếu). Tác dụng phụ: khác khách sạn của vai trò ⇒ ghi vi phạm + ném <see cref="HotelAccessDeniedException"/>.</summary>
    private async Task<bool> IsOwnHotelAsync(int hotelId, CancellationToken ct)
    {
        if (hotelId <= 0)
            return false;
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"VW-09 hỏi khách sạn #{hotelId} khác khách sạn của vai trò.");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
        return true;
    }

    /// <summary>Hàm làm gì: ánh xạ sang cột công bố và gắn tên nhóm bằng một truy vấn.</summary>
    private async Task<List<PartnerDirectoryItemDTO>> ToItemsAsync(List<Partner> rows, CancellationToken ct)
    {
        var items = _mapper.Map<List<PartnerDirectoryItemDTO>>(rows);
        if (items.Count == 0)
            return items;
        var groupIds = items.Select(x => x.PartnerGroupId).Distinct().ToList();
        var names = (await _groupRepository.GetAllAsync(x => groupIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        foreach (var item in items)
            item.PartnerGroupName = names.GetValueOrDefault(item.PartnerGroupId, string.Empty);
        return items;
    }
}
