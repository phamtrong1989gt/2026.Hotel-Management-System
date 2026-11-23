using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của loại dịch vụ (MOD-02 · F-02-09; module #13 ServiceType) — danh mục THEO KHÁCH SẠN (<c>HotelId</c>, A-10): mọi hàm chỉ thấy / ghi bản ghi của khách sạn đang làm việc, vì <see cref="IServiceTypeRepository"/> kế thừa
/// <c>HotelScopedRepository</c> (H1, A-84) — dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / gọi <c>Database()</c> / <c>UnitOfWork</c>, KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI), KHÔNG cache danh mục.
/// <para>Luồng (chia partial: <c>.Read.cs</c> đọc · <c>.Write.cs</c> Create / Edit / Delete + hooks · <c>.Batch.cs</c> thao tác hàng loạt): SearchPaged / Count (lọc Mã · Tên · Bản chất · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng ở lệnh, kiểm chéo trường Bản chất ↔ Loại thanh toán,
/// kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường, kiểm toán, nhật ký một dòng mỗi trường — A-67; Edit chặn đổi ba thuộc tính khoá khi đã có dịch vụ — KEY_ATTRIBUTE_LOCKED — và chặn Ngừng sử dụng khi còn dịch vụ đang Sử dụng — HAS_ACTIVE_CHILD)
/// → Delete (đếm lại tham chiếu <c>Service.ServiceTypeId</c> trong cùng giao dịch xoá, &gt; 0 thì chặn IN_USE — R-02-09-19) · CountReferences / CountReferencesBatch (đếm trước cho giao diện) · BatchDelete / BatchActivate / BatchDeactivate (R-02-09-16/18/19; nhật ký lô = MỘT dòng tổng kết do <c>BatchActionExecutor</c> ghi).
/// Export có HAI chế độ: theo bộ lọc dùng <c>SearchPagedAsync</c> (lặp trang); «Xuất đã chọn» (<c>SelectedIds</c>) KHÔNG qua dịch vụ này mà đọc bằng <c>GetByIdsAsync</c> của repository có phạm vi — Id của khách sạn khác trong danh sách ⇒ <c>HotelAccessDeniedException</c> (403). Import đi qua <c>ServiceTypeImportService</c> → <see cref="Create"/> (đường ghi đi QUA lớp H1).</para>
/// Phụ thuộc: <see cref="IServiceTypeRepository"/>, <see cref="IServiceRepository"/> (CHỈ ĐỌC để đếm), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class ServiceTypeService : IServiceTypeService
{
    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-09-22; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-09-22; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — dịch vụ (<c>Service.ServiceTypeId</c>, DC-12).</summary>
    private const string ReferenceTableService = "Service";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên loại dịch vụ đã tồn tại";

    /// <summary>Danh sách cột cho phép sắp xếp (<c>model.yaml search.sortableFields</c>) — cột ngoài danh sách rơi về thứ tự mặc định (Mã tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Code", "Name", "Nature", "RequireRoom", "PaymentKind", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IServiceTypeRepository _repository;
    private readonly IServiceRepository _serviceRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository có phạm vi, repository dịch vụ chỉ đọc, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository loại dịch vụ (có phạm vi khách sạn).</param>
    /// <param name="serviceRepository">Repository dịch vụ — chỉ đọc để đếm tham chiếu <c>Service.ServiceTypeId</c> và đếm dịch vụ đang Sử dụng.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public ServiceTypeService(
        ILogger<ServiceTypeService> logger,
        IServiceTypeRepository repository,
        IServiceRepository serviceRepository,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _serviceRepository = serviceRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>
    /// Hàm làm gì: chuẩn hoá cỡ trang theo R-02-09-22 — không gửi / ≤ 0 → 50; vượt 100 → cắt về 100. Lõi mặc định 20 / trần 1000; số lấy từ <c>model.yaml root.listStandard.pageSize</c> (default 50, max 100).
    /// </summary>
    /// <param name="requested">Cỡ trang client gửi (0 = không gửi).</param>
    /// <returns>Cỡ trang dùng thật (1…100).</returns>
    private static int NormalizePageSize(int requested)
        => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaxPageSize);

    /// <summary>
    /// Hàm làm gì: chỉ cho sắp theo cột trong danh sách cho phép (chặn sắp theo cột lạ).
    /// </summary>
    /// <param name="sortBy">Cột client yêu cầu (có thể rỗng).</param>
    /// <returns>Chính <paramref name="sortBy"/> nếu hợp lệ, ngược lại chuỗi rỗng (<c>OrderByDynamic</c> rơi về sắp mặc định theo Mã).</returns>
    private static string ValidateSortBy(string? sortBy)
        => !string.IsNullOrWhiteSpace(sortBy) && _sortableFields.Contains(sortBy.Split(',')[0].Trim()) ? sortBy : string.Empty;

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-02-09-19) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu.</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>
    /// Hàm làm gì: dựng câu báo chặn đổi ba thuộc tính khoá (nhãn truy vết KEY_ATTRIBUTE_LOCKED; R-02-09-12/13) — nguyên văn hợp đồng "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng"
    /// kèm bảng + số lượng (định dạng «(Bảng: số)» do AI chọn — F-02-09 chỉ nói «kèm bảng + số lượng» [AI-PROPOSED]).
    /// </summary>
    /// <param name="count">Số bản ghi đang tham chiếu (tổng).</param>
    /// <param name="table">Tên bảng tham chiếu.</param>
    /// <returns>Câu báo chặn đổi thuộc tính khoá.</returns>
    private static string LockedMessage(int count, string table)
        => $"Không thể đổi vì đã có {count} bản ghi khác sử dụng ({table}: {count}); hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng";

    /// <summary>
    /// Hàm làm gì: dựng câu báo chặn Ngừng sử dụng khi còn dịch vụ đang Sử dụng (nhãn truy vết HAS_ACTIVE_CHILD; R-02-09-16) — câu do AI soạn (SRS chưa nêu) [AI-PROPOSED], dùng chung cho Edit và BatchDeactivate.
    /// </summary>
    /// <param name="activeCount">Số dịch vụ đang Sử dụng.</param>
    /// <returns>Câu báo chặn ngừng sử dụng.</returns>
    private static string ActiveChildMessage(int activeCount)
        => $"Không thể ngừng sử dụng vì còn {activeCount} dịch vụ đang Sử dụng; hãy ngừng sử dụng từng dịch vụ trước";

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="ServiceTypeDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<ServiceTypeDTO> ToDtoAsync(ServiceType entity)
    {
        var dto = _mapper.Map<ServiceTypeDTO>(entity);
        await _userMapping.MapUserObjectAsync<ServiceTypeDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm dịch vụ tham chiếu MỘT loại dịch vụ — tổng (mọi dịch vụ, kể cả đã Ngừng sử dụng) và số đang Sử dụng — bằng MỘT câu GROUP BY (cùng một ảnh chụp nên hai số luôn khớp). Dùng chung cho đếm cho giao diện, khoá ba thuộc tính, chặn ngừng sử dụng và chặn xoá.
    /// Đếm theo Id loại (duy nhất toàn bảng) nên không lẫn khách sạn. Tham số: <paramref name="serviceTypeId"/> — Id loại; <paramref name="ct"/> — token huỷ. Trả về: (tổng, đang Sử dụng); (0, 0) khi chưa có dịch vụ. Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <param name="serviceTypeId">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dịch vụ (tổng, đang Sử dụng).</returns>
    private async Task<(int Total, int Active)> GetUsageAsync(int serviceTypeId, CancellationToken ct)
    {
        var usage = await _serviceRepository.CountByServiceTypeAsync([serviceTypeId], ct);
        return usage.TryGetValue(serviceTypeId, out var counts) ? counts : (0, 0);
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu loại dịch vụ theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <see cref="Delete"/> (đếm lại ở máy chủ trong giao dịch ghi).
    /// MỘT tham chiếu <c>Service.ServiceTypeId</c> (R-02-09-12/19, DC-12); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// </summary>
    /// <param name="serviceTypeId">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có Count &gt; 0 (Service), kèm số đang Sử dụng.</returns>
    private async Task<List<ServiceTypeReferenceCountDTO>> CountReferenceItemsAsync(int serviceTypeId, CancellationToken ct)
    {
        var items = new List<ServiceTypeReferenceCountDTO>();
        var (total, active) = await GetUsageAsync(serviceTypeId, ct);
        if (total > 0)
            items.Add(new ServiceTypeReferenceCountDTO { TableName = ReferenceTableService, Count = total, ActiveCount = active });
        return items;
    }

    /// <summary>
    /// Hàm làm gì: kiểm đầu vào còn thiếu / sai miền của lệnh Thêm / Sửa ở TẦNG DỊCH VỤ (phòng người gọi trực tiếp không đi qua bước kiểm của lệnh — Nhập Excel, test): Bản chất và Gắn phòng phải được chọn (không có mặc định — R-02-09-8/9), rồi luật chéo Bản chất ↔ Loại thanh toán
    /// (<see cref="ServiceTypeRules"/>, R-02-09-10). Tham số: <paramref name="nature"/> — Bản chất; <paramref name="requireRoom"/> — Gắn phòng; <paramref name="paymentKind"/> — Loại thanh toán.
    /// Trả về: phản hồi lỗi mang khoá trường (Nature / RequireRoom / PaymentKind) để FE đặt lỗi dưới đúng ô, hoặc <c>null</c> = hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="nature">Bản chất (null = chưa chọn).</param>
    /// <param name="requireRoom">Gắn phòng (null = chưa chọn).</param>
    /// <param name="paymentKind">Loại thanh toán (null = trống).</param>
    /// <returns>Phản hồi lỗi hoặc <c>null</c>.</returns>
    private static APIResponse<ServiceTypeDTO>? ValidateInput(EServiceTypeNature? nature, bool? requireRoom, EServiceTypePaymentKind? paymentKind)
    {
        if (nature is null)
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, "Bản chất không được để trống", ServiceTypeRules.NatureField);
        if (requireRoom is null)
            return APIResponseWith<ServiceTypeDTO>.WithMessage(false, "Gắn phòng không được để trống", ServiceTypeRules.RequireRoomField);

        var cross = ServiceTypeRules.Validate(nature, paymentKind).FirstOrDefault();
        return cross is null
            ? null
            : APIResponseWith<ServiceTypeDTO>.WithMessage(false, cross.ErrorMessage ?? ServiceTypeRules.PaymentKindInvalid, cross.MemberNames.FirstOrDefault());
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường"); Loại thanh toán chỉ ghi khi có.
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Bản chất, Gắn phòng, Loại thanh toán, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(ServiceType data)
    {
        var lines = new List<string>
        {
            $"Mã: (trống) → {Quote(data.Code)}",
            $"Tên: (trống) → {Quote(data.Name)}",
            $"Bản chất: (trống) → {data.Nature.ToDisplayName()}",
            $"Gắn phòng: (trống) → {FlagText(data.RequireRoom, "Có", "Không")}",
        };
        if (data.PaymentKind is { } kind)
            lines.Add($"Loại thanh toán: (trống) → {kind.ToDisplayName()}");
        lines.Add($"Trạng thái: (trống) → {FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; đã qua <see cref="ValidateInput"/> nên Bản chất / Gắn phòng / Trạng thái có giá trị).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(ServiceType before, EditServiceTypeCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {Quote(before.Code)} → {Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {Quote(before.Name)} → {Quote(after.Name)}");
        if (before.Nature != after.Nature)
            lines.Add($"Bản chất: {before.Nature.ToDisplayName()} → {after.Nature!.Value.ToDisplayName()}");
        if (before.RequireRoom != after.RequireRoom)
            lines.Add($"Gắn phòng: {FlagText(before.RequireRoom, "Có", "Không")} → {FlagText(after.RequireRoom!.Value, "Có", "Không")}");
        if (before.PaymentKind != after.PaymentKind)
            lines.Add($"Loại thanh toán: {KindText(before.PaymentKind)} → {KindText(after.PaymentKind)}");
        if (before.Status != after.Status)
            lines.Add($"Trạng thái: {FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {FlagText(after.Status!.Value, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: tìm ba thuộc tính KHOÁ (Bản chất · Gắn phòng · Loại thanh toán) bị đổi so với bản ghi cũ (R-02-09-12/13) — trả thuộc tính ĐẦU TIÊN bị đổi theo thứ tự trên để đặt lỗi dưới đúng ô.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới).</param>
    /// <returns>Tên thuộc tính khoá bị đổi đầu tiên (<c>Nature</c> / <c>RequireRoom</c> / <c>PaymentKind</c>), hoặc <c>null</c> khi không thuộc tính khoá nào đổi.</returns>
    private static string? FirstChangedLockedAttribute(ServiceType before, EditServiceTypeCommand after)
    {
        if (before.Nature != after.Nature) return ServiceTypeRules.NatureField;
        if (before.RequireRoom != after.RequireRoom) return ServiceTypeRules.RequireRoomField;
        if (before.PaymentKind != after.PaymentKind) return ServiceTypeRules.PaymentKindField;
        return null;
    }

    /// <summary>Hàm làm gì: hiện một giá trị chuỗi trong dòng nhật ký — trong dấu nháy đơn, hoặc "(trống)" khi không có.</summary>
    /// <param name="value">Giá trị.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string Quote(string? value) => string.IsNullOrEmpty(value) ? "(trống)" : $"'{value}'";

    /// <summary>Hàm làm gì: hiện một cờ bit trong dòng nhật ký bằng chữ tiếng Việt.</summary>
    /// <param name="value">Giá trị cờ.</param>
    /// <param name="whenTrue">Chữ khi true.</param>
    /// <param name="whenFalse">Chữ khi false.</param>
    /// <returns>Chữ tương ứng.</returns>
    private static string FlagText(bool value, string whenTrue, string whenFalse) => value ? whenTrue : whenFalse;

    /// <summary>Hàm làm gì: hiện Loại thanh toán trong dòng nhật ký bằng nhãn tiếng Việt, hoặc "(trống)" ở loại Doanh thu.</summary>
    /// <param name="kind">Loại thanh toán (null = trống).</param>
    /// <returns>Nhãn hiển thị.</returns>
    private static string KindText(EServiceTypePaymentKind? kind) => kind is { } value ? value.ToDisplayName() : "(trống)";
}
