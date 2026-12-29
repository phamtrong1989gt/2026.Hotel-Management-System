using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của KHÁCH SẠN (MOD-02 · F-02-01, module <c>Hotel</c>) — dữ liệu CHUNG toàn công ty, KHÔNG có <c>HotelId</c>, controller KHÔNG lọc theo khách sạn của vai trò (R-02-01-48).
/// <para>Luồng: SearchPaged / Count / GetById / CountReferences / SearchDepartments / GetDefaultRateOptions (<c>HotelService.Read.cs</c>) · <b>CreateHotel = K77</b> (tệp NÀY — gọi <c>AddForNewHotelAsync</c> CHỈ cho <c>TaxAndServiceCharge</c> / <c>Warehouse</c>; dòng <c>TimeSystem</c> do bên nhận EV-18 ghi; gate <c>HotelScopeArchitectureTests</c> ràng theo cặp)
/// · Edit / ChannelSync (<c>HotelService.Edit.cs</c>) · luật kiểm dùng chung (<c>HotelService.Validation.cs</c>). KHÔNG Delete / Import / hàng loạt (R-02-01-36). Export dùng <c>SearchPagedAsync</c> (dịch vụ là <c>ISearchPagedService</c>).</para>
/// <para><b>K77 theo CHECKLIST 7 điều của H1b (PRD §10):</b> (1) <c>Hotel.Id</c> IDENTITY, lệnh không có Id · (2) <c>[AuthorizePermission("Create")]</c> ở controller · (3) K77 kiểm đơn vị CHƯA gắn khách sạn nào + UNIQUE <c>DepartmentMappingId</c> ở CSDL ·
/// (4) delegate của <c>ITransactionExecutor</c> KHÔNG nuốt lỗi (bắt ở NGOÀI) · (5) nhật ký <c>CreateHotel</c> CÙNG giao dịch · (6) KHÔNG savepoint / giao dịch lồng · (7) bản ghi con chỉ điền khoá do MÁY CHỦ tạo (mã <c>KHO_CHINH</c>, mức mặc định) — không nhận Id từ client.</para>
/// Phụ thuộc: <see cref="IHotelRepository"/>, <see cref="ITaxAndServiceChargeRepository"/> (ghi K77 + đọc chéo khách sạn), <see cref="IWarehouseRepository"/> (ghi K77), <see cref="IDepartmentDirectory"/> (CHỈ ĐỌC <c>adm.Department</c>),
/// <see cref="IHotelReferenceCounter"/> (DC-12, kết nối riêng), <see cref="IHotelResolverCacheInvalidator"/>, <see cref="IEventPublisher"/> (EV-18), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class HotelService : IHotelService
{
    /// <summary>Cỡ trang mặc định khi client không gửi — <c>model.yaml root.listStandard.pageSize.default</c> (R-02-01-51).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — <c>model.yaml root.listStandard.pageSize.max</c> (R-02-01-51).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã, Tên hoặc đơn vị và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã, Tên hoặc đơn vị của khách sạn đã tồn tại";

    /// <summary>Câu báo khi không đếm được tham chiếu DC-12 (lỗi hạ tầng / thiếu bảng) — KHÔNG ghi, KHÔNG bỏ qua (fail-closed, PRD 9.9).</summary>
    private const string MSG_COUNT_FAILED = "Không đếm được số bản ghi tham chiếu của khách sạn nên chưa thể tiếp tục — thử lại sau hoặc báo quản trị (có thể một bảng trong danh sách DC-12 chưa có trong CSDL)";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Code tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Code", "Name", "TaxCode", "Address", "Phone", "Email", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IHotelRepository _repository;
    private readonly ITaxAndServiceChargeRepository _taxes;
    private readonly IWarehouseRepository _warehouses;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly IDepartmentDirectory _departments;
    private readonly IHotelReferenceCounter _references;
    private readonly IHotelResolverCacheInvalidator _resolverCache;
    private readonly IEventPublisher _events;
    private readonly bool _channelAvailable;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, ba repository, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, gắn người tạo / sửa, danh bạ đơn vị, bộ đếm DC-12, cửa xoá cache resolver, bộ phát sự kiện).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository khách sạn.</param>
    /// <param name="taxes">Repository mức thuế phí — K77 ghi ba mức mặc định; hai ô mức mặc định đọc chéo khách sạn.</param>
    /// <param name="warehouses">Repository kho — K77 tạo Kho chính.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster (chỉ Hotel → HotelDTO).</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    /// <param name="departments">Danh bạ đơn vị của lõi (CHỈ ĐỌC).</param>
    /// <param name="references">Bộ đếm tham chiếu DC-12 (kết nối riêng).</param>
    /// <param name="resolverCache">Cửa xoá bộ nhớ đệm <c>IHotelResolver</c> theo đơn vị.</param>
    /// <param name="events">Bộ phát sự kiện H3 (EV-18).</param>
    /// <param name="channelConnection">Phần mềm đã nối được với kênh bán chưa (A-251); không truyền = CHƯA.</param>
    public HotelService(
        ILogger<HotelService> logger,
        IHotelRepository repository,
        ITaxAndServiceChargeRepository taxes,
        IWarehouseRepository warehouses,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        IDepartmentDirectory departments,
        IHotelReferenceCounter references,
        IHotelResolverCacheInvalidator resolverCache,
        IEventPublisher events,
        Microsoft.Extensions.Options.IOptions<ChannelConnectionOptions>? channelConnection = null)
    {
        _logger = logger;
        _repository = repository;
        _taxes = taxes;
        _warehouses = warehouses;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _userMapping = userMapping;
        _departments = departments;
        _references = references;
        _resolverCache = resolverCache;
        _events = events;
        _channelAvailable = channelConnection?.Value.Available == true;
    }

    // ──────────────────────────────────────────
    // ── K77 — THÊM KHÁCH SẠN
    // ──────────────────────────────────────────

    /// <summary>THÊM khách sạn (K77): kiểm → MỘT giao dịch ghi Hotel + 3 mức thuế phí + Kho chính + EV-18 + nhật ký <c>CreateHotel</c>.</summary>
    /// <param name="model">Lệnh thêm (Mã, Tên đã bỏ khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn vừa tạo (<c>Status</c> true); hoặc lỗi dưới đúng ô (<c>Field</c>); hoặc <c>Field = "ConfirmWarnings"</c> kèm danh sách cảnh báo mềm (mỗi dòng một cảnh báo) khi chưa xác nhận.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (PRD 5.4): liên trường cứng (GateRun ≥ GateCheck — R-02-01-19) → trùng Mã / Tên kể cả khách sạn Ngừng sử dụng (R-02-01-3) → đơn vị (đúng MỘT <c>adm.Department</c> mang mã, mã khác rỗng, Status true, CHƯA gắn khách sạn nào — R-02-01-4)
    /// → ngày hệ thống bắt đầu (thiếu / &gt; hôm nay + 1 / &lt; 2000-01-01 ⇒ CHẶN; lùi &gt; 31 ngày ⇒ cảnh báo mềm — R-02-01-27…29) → cảnh báo mềm (MST / email / điện thoại / ngày lùi) cần <c>ConfirmWarnings</c> (R-02-01-53).
    /// Máy chủ đặt <c>Status</c> true, <c>DepartmentMappingId</c> = Id đơn vị, <c>DefaultServiceCharge</c> 5 / <c>DefaultTaxRate</c> 10 (R-02-01-31); bản ghi con mang người đang đăng nhập (R-02-01-49 [AI đề xuất]).
    /// [Side-effect] MỘT giao dịch (<c>ITransactionExecutor</c>, KHÔNG savepoint): <c>AddAsync(hotel)</c> → <c>SaveChanges</c> (CSDL cấp Id) → <c>AddForNewHotelAsync</c> ×3 mức thuế phí (Tax 8 · Tax 10 · ServiceCharge 5) + ×1 Kho chính <c>KHO_CHINH</c> → đặt mức mặc định → <c>SaveChanges</c> → EV-18 → nhật ký <c>CreateHotel</c> → commit;
    /// lỗi ở bất kỳ bước nào ⇒ rollback TOÀN BỘ (delegate KHÔNG nuốt lỗi — R-02-01-30). SAU commit: xoá cache <c>IHotelResolver</c> của đơn vị mới (PRD 9.14).
    /// </remarks>
    public async Task<APIResponse<HotelDTO>> CreateHotel(CreateHotelCommand model, CancellationToken ct = default)
    {
        try
        {
            var input = HotelInput.From(model);

            // [Guard] Liên trường cứng: thời hạn cả lần chạy không nhỏ hơn thời hạn mỗi kiểm tra (giá trị hiệu lực) — R-02-01-19.
            if (HotelRules.CrossCheck(input) is { } cross)
                return APIResponseWith<HotelDTO>.WithMessage(false, cross.Message, cross.Field);
            // [Guard] Ảnh logo nhúng (R-02-01-9): trống được; có thì đúng PNG / JPEG, base64 hợp lệ, ≤ 100.000 ký tự, chữ ký tệp khớp — từ chối CỨNG dưới ô LogoImage, không ghi gì.
            if (HotelRules.LogoImageCheck(input) is { } logoError)
                return APIResponseWith<HotelDTO>.WithMessage(false, logoError.Message, logoError.Field);

            var dup = await DuplicateValidator.ValidateFields<Hotel>(
                _repository,
                (x => x.Code, input.Code, "Mã khách sạn", null),
                (x => x.Name, input.Name, "Tên khách sạn", null));
            // [Guard] Trùng Mã / Tên với khách sạn bất kỳ (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-01-3). Mang khoá trường để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<HotelDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var (department, departmentError) = await ResolveDepartmentAsync(input.Code, excludeHotelId: 0, ct);
            // [Guard] Đơn vị phải tồn tại, mã khác rỗng, Status true và CHƯA gắn khách sạn nào — hai khách sạn cùng một đơn vị là MẤT CÔ LẬP (CHECKLIST điều 3; R-02-01-4).
            if (department is null)
                return APIResponseWith<HotelDTO>.WithMessage(false, departmentError!, nameof(Hotel.Code));

            var start = CheckStartDate(model.InitialBusinessDate);
            // [Guard] Ngày hệ thống bắt đầu: thiếu / lớn hơn hôm nay + 1 / trước 2000-01-01 ⇒ CHẶN, không ghi gì (R-02-01-27, 28).
            if (start.Error is not null)
                return APIResponseWith<HotelDTO>.WithMessage(false, start.Error, nameof(CreateHotelCommand.InitialBusinessDate));

            var warnings = HotelRules.SoftWarnings(input);
            if (start.Warning is not null) warnings.Add(start.Warning);
            // [Guard] Cảnh báo mềm chưa xác nhận ⇒ TỪ CHỐI kèm danh sách (mỗi dòng một cảnh báo) — kể cả gọi thẳng API (R-02-01-53).
            if (warnings.Count > 0 && !model.ConfirmWarnings)
                return APIResponseWith<HotelDTO>.WithMessage(false, HotelRules.JoinWarnings(warnings), nameof(CreateHotelCommand.ConfirmWarnings));

            var hotel = new Hotel();
            HotelFieldMapper.Apply(input, hotel);
            _repository.SetLogoImage(hotel, input.LogoImage);   // ảnh logo nhúng: thực thể phụ chia sẻ bảng — cùng câu INSERT với Hotel (không nhật ký nội dung ảnh)
            hotel.Code = department.Code.Trim();   // R-02-01-4: «ghi Code = MÃ đơn vị» — khớp đơn vị không phân biệt hoa thường nhưng LƯU đúng chữ của đơn vị (không lưu chữ client gõ, vd «ks01» → «KS01»)
            hotel.DepartmentMappingId = department.Id;
            hotel.Status = true;
            hotel.CreatedDate = AppClock.Now;
            hotel.CreatedUser = _currentUser.UserId;
            var createdDate = hotel.CreatedDate;
            var createdUser = hotel.CreatedUser;

            // MỘT giao dịch ngoài cùng (KHÔNG savepoint / lồng): Hotel + 3 mức thuế phí + Kho chính + EV-18 + nhật ký. Delegate KHÔNG try/catch — lỗi nổi ra NGOÀI để rollback toàn bộ (CHECKLIST điều 4, 6; R-02-01-30).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(hotel, ct);
                await _repository.SaveChangesAsync(ct);   // CSDL cấp hotel.Id (IDENTITY) — sổ H1b ghi nhận khách sạn vừa INSERT trong giao dịch này

                // Ba mức thuế phí mặc định của khách sạn MỚI: Tax 8 · Tax 10 · ServiceCharge 5, Status true (R-02-01-31). Chỉ khoá do MÁY CHỦ tạo (CHECKLIST điều 7).
                foreach (var percentage in HotelDefaults.TaxPercentages)
                    await _taxes.AddForNewHotelAsync(hotel, NewRate(ETaxServiceChargeType.Tax, percentage, createdDate, createdUser), ct);
                await _taxes.AddForNewHotelAsync(hotel, NewRate(ETaxServiceChargeType.ServiceCharge, HotelDefaults.ServiceChargePercentage, createdDate, createdUser), ct);

                // Kho chính KHO_CHINH / «Kho chính», IsActive true (R-02-01-32).
                await _warehouses.AddForNewHotelAsync(hotel, new Warehouse
                {
                    Code = Warehouse.MainWarehouseCode,
                    Name = Warehouse.MainWarehouseName,
                    IsActive = true,
                    CreatedDate = createdDate,
                    CreatedUser = createdUser,
                }, ct);

                hotel.DefaultServiceCharge = HotelDefaults.ServiceChargePercentage;
                hotel.DefaultTaxRate = HotelDefaults.DefaultTaxPercentage;
                await _repository.SaveChangesAsync(ct);

                await _events.PublishAsync(new HotelCreatedEvent(hotel.Id, start.Date), ct);   // EV-18 — bên nhận MOD-11 chạy ĐỒNG BỘ, từ chối ⇒ rollback toàn bộ; SAU bản ghi con, TRƯỚC commit (R-02-01-33)
                await _logService.AddLogAsync(hotel.Id, $"CreateHotel: mã '{hotel.Code}', tên '{hotel.Name}', đơn vị #{hotel.DepartmentMappingId}, ngày hệ thống bắt đầu {start.Date:yyyy-MM-dd}");   // CÙNG giao dịch (CHECKLIST điều 5; R-02-01-50)
            }, cancellationToken: ct);

            _resolverCache.Invalidate(department.Id);   // SAU commit: đơn vị mới vừa được gán khách sạn (PRD 9.14). KHÔNG truyền ct — xoá cache là việc của bộ nhớ trong tiến trình, không được bỏ dở vì client huỷ

            return APIResponseWith<HotelDTO>.StatusOk(await ToDtoAsync(hotel, input.LogoImage));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<HotelDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        // [Guard] Bên nhận EV-18 (MOD-11) TỪ CHỐI ⇒ giao dịch đã rollback toàn bộ; trả đúng câu của bên nhận cho hộp thêm khách sạn (F-11-01 R-11-01-4, 5, 6, 7, 10).
        catch (EventRejectedException ex)
        {
            return APIResponseWith<HotelDTO>.WithMessage(false, ex.Message);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng MỘT dòng mức thuế / phí cho khách sạn mới — chỉ các trường do MÁY CHỦ quyết (loại, phần trăm, Status true, kiểm toán); <c>HotelId</c> do <c>AddForNewHotelAsync</c> đặt lại = Id khách sạn mới (giá trị đặt ở đây bị bỏ).
    /// Tham số: <paramref name="type"/> — loại mức; <paramref name="percentage"/> — phần trăm; <paramref name="createdDate"/> / <paramref name="createdUser"/> — kiểm toán. Trả về: entity chưa lưu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại mức (Tax / ServiceCharge).</param>
    /// <param name="percentage">Phần trăm.</param>
    /// <param name="createdDate">Ngày tạo.</param>
    /// <param name="createdUser">Người tạo (người đang đăng nhập).</param>
    /// <returns>Dòng mức thuế / phí mới.</returns>
    private static TaxAndServiceCharge NewRate(ETaxServiceChargeType type, decimal percentage, DateTime createdDate, int createdUser)
        => new() { Type = type, Percentage = percentage, Status = true, CreatedDate = createdDate, CreatedUser = createdUser };
}
