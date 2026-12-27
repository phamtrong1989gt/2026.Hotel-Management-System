using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="ICustomerExportSource"/> — dữ liệu cá nhân RỜI hệ thống nên: chỉ khách sạn của vai trò (không đọc chéo), bỏ khách đã ẩn danh hoá, dòng <see cref="CustomerExportRowDTO"/> không có số giấy tờ / ngày sinh,
/// mỗi lần xuất ghi nhật ký không chứa giá trị cá nhân (R-03-03-61/62). Đối tượng theo request (đếm số dòng đã trả).
/// </summary>
public class CustomerExportSource : ICustomerExportSource
{
    /// <summary>Cỡ trang tối đa khung xuất đọc.</summary>
    private const int MaxExportPage = 1000;

    private static readonly string[] _sortableFields = ["Id", "FullName", "Sex", "Phone", "Email", "NationalityId", "GuestClassId", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly IGuestClassRepository _guestClasses;
    private readonly INationalityRepository _nationalities;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly IMapper _mapper;
    private readonly ICustomerCardAccess _cardAccess;
    private int _exported;

    /// <summary>Hàm làm gì: khởi tạo nguồn xuất. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="consents">Repository đồng ý (bộ lọc đồng ý).</param>
    /// <param name="guestClasses">Danh mục hạng khách.</param>
    /// <param name="nationalities">Danh mục quốc tịch.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    /// <param name="cardAccess">Quyền lọc theo một phần số giấy tờ.</param>
    public CustomerExportSource(
        ILogger<CustomerExportSource> logger,
        ICustomerRepository repository,
        ICustomerChannelConsentRepository consents,
        IGuestClassRepository guestClasses,
        INationalityRepository nationalities,
        IHotelContext hotelContext,
        ILogService logService,
        IMapper mapper,
        ICustomerCardAccess cardAccess)
    {
        _cardAccess = cardAccess;
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _guestClasses = guestClasses;
        _nationalities = nationalities;
        _hotelContext = hotelContext;
        _logService = logService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task PrepareAsync(ExportRequest<CustomerSearchPagedCommand> request, CancellationToken ct = default)
    {
        _exported = 0;
        await EnsureOwnHotelAsync(request.Search?.HotelId, ct);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng bộ lọc với lưới (<see cref="CustomerListFilter"/>) cộng «chưa ẩn danh hoá»; luôn trong khách sạn của vai trò (repository có phạm vi). [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<CustomerExportRowDTO>>> SearchPagedAsync(CustomerSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Gọi thẳng với khách sạn khác (không qua PrepareAsync) vẫn bị chặn.
            await EnsureOwnHotelAsync(command.HotelId, ct);
            var predicate = CustomerQueries.And(await CustomerListFilter.BuildAsync(command, _consents, crossHotelId: null, _cardAccess.CanSearchPartialNumber(), ct), x => !x.IsAnonymized);
            var size = ListStandard.ClampPageSize(command.PageSize, MaxExportPage, MaxExportPage);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var page = await _repository.SearchPagedAsync(command.PageIndex, size, predicate, q => q.OrderByDynamic(sortBy, ListStandard.IsAscending(command.SortType)), cancellationToken: ct);
            if (!page.Status)
                return APIResponseWith<List<CustomerExportRowDTO>>.WithMessage(false, page.Message);

            var rows = _mapper.Map<List<CustomerExportRowDTO>>(page.Data ?? []);
            await FillNamesAsync(rows, ct);
            // Khung xuất đọc lại TỪ TRANG ĐẦU khi dữ liệu đổi giữa các trang ⇒ đếm lại từ đầu, không cộng dồn hai lượt đọc vào số dòng của nhật ký.
            if (command.PageIndex <= 1)
                _exported = 0;
            _exported += rows.Count;
            return APIResponseWith<List<CustomerExportRowDTO>>.WithData(rows, page.Total ?? rows.Count, size, command.PageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<CustomerExportRowDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] «Xuất đã chọn»: lõi đã tải theo Id qua repository có phạm vi (Id khách sạn khác ⇒ 403); ở đây BỎ khách đã ẩn danh hoá khỏi danh sách (sửa tại chỗ) rồi điền tên tra cứu (R47.K).</remarks>
    public async Task EnrichExportRowsAsync(List<CustomerExportRowDTO> rows, CancellationToken ct = default)
    {
        rows.RemoveAll(x => x.IsAnonymized);
        await FillNamesAsync(rows, ct);
        _exported = rows.Count;
    }

    /// <inheritdoc />
    public async Task LogAsync(ExportRequest<CustomerSearchPagedCommand> request, CancellationToken ct = default)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var scope = request.SelectedIds is { Count: > 0 } ? $"đã chọn {request.SelectedIds.Count} dòng" : $"theo bộ lọc [{Describe(request.Search)}]";
        await _logService.AddLogAsync(0, $"ExportCustomer: kết xuất danh sách khách của khách sạn #{hotelId}; phạm vi: {scope}; số dòng: {_exported}");
    }

    /// <summary>Khách sạn client chọn phải là khách sạn của vai trò (trống được) — khác ⇒ ghi nhận vi phạm rồi ném (403); đơn vị chưa gán khách sạn ⇒ ném (400).</summary>
    private async Task EnsureOwnHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId > 0 && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Xuất khách sạn #{hotelId} khác khách sạn của vai trò — chỉ xuất khách sạn đang mở (R-03-03-62).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
    }

    /// <summary>Mô tả bộ lọc cho nhật ký: các ô tìm bằng chữ CHỈ ghi «có» (giá trị là tên, điện thoại, email, số giấy tờ — dữ liệu cá nhân).</summary>
    private static string Describe(CustomerSearchPagedCommand? search)
    {
        var parts = new List<string>();
        if (search != null)
        {
            if (!string.IsNullOrWhiteSpace(search.NameKeyword)) parts.Add("tìm theo họ tên: có");
            if (!string.IsNullOrWhiteSpace(search.PhoneKeyword)) parts.Add("tìm theo điện thoại: có");
            if (!string.IsNullOrWhiteSpace(search.EmailKeyword)) parts.Add("tìm theo email: có");
            if (!string.IsNullOrWhiteSpace(search.CardKeyword)) parts.Add("tìm theo số giấy tờ: có");
            // Bộ lọc nâng cao mang giá trị người dùng gõ (tên, điện thoại, địa chỉ…) ⇒ cũng chỉ ghi «có».
            if (!string.IsNullOrWhiteSpace(search.Filter)) parts.Add("lọc nâng cao: có");
            if (!string.IsNullOrWhiteSpace(search.Keyword)) parts.Add("tìm nhanh: có");
            if (search.NationalityId.Count > 0) parts.Add($"quốc tịch: {string.Join(",", search.NationalityId.Select(x => $"#{x}"))}");
            if (search.GuestClassId is { } guestClass) parts.Add($"hạng khách: #{guestClass}");
            if (search.CareStaffId is { } staff) parts.Add($"nhân viên chăm sóc: #{staff}");
            if (search.Sex is { } sex && Enum.IsDefined(sex)) parts.Add($"giới tính: {sex.ToDisplayName()}");
            if (search.ConsentEmail is { } email) parts.Add($"đồng ý email: {ChangeLogText.FlagText(email, "Có", "Không")}");
            if (search.ConsentSms is { } sms) parts.Add($"đồng ý SMS: {ChangeLogText.FlagText(sms, "Có", "Không")}");
        }
        return parts.Count == 0 ? "không lọc" : string.Join("; ", parts);
    }

    private async Task FillNamesAsync(List<CustomerExportRowDTO> rows, CancellationToken ct)
    {
        var nationalities = await CustomerLookups.NationalityNamesAsync(_nationalities, rows.Select(x => x.NationalityId), ct);
        var guestClasses = await CustomerLookups.GuestClassNamesAsync(_guestClasses, rows.Select(x => x.GuestClassId), crossHotelId: null, ct);   // xuất CHỈ khách sạn của vai trò (R-03-03-62)
        foreach (var row in rows)
        {
            row.NationalityName = nationalities.GetValueOrDefault(row.NationalityId) ?? string.Empty;
            row.GuestClassName = row.GuestClassId is { } id ? guestClasses.GetValueOrDefault(id) ?? string.Empty : string.Empty;
        }
    }
}
