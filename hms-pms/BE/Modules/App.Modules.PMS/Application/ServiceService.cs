using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của DỊCH VỤ (MOD-02 · F-02-10, module Service #15) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-10-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c> — A-85), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / ChangePricing / Delete. Chuẩn hoá ô theo Nature của loại cha + luật chéo trường: <c>ServiceService.Rules.cs</c>; phần đọc + ô chọn: <c>ServiceService.Read.cs</c>; thao tác hàng loạt (kể cả đổi thuế / phí «nhập một giá trị»): <c>ServiceService.Batch.cs</c>;
/// hàm dùng chung (gắn tên theo lô, nhật ký, đếm tham chiếu): <c>ServiceService.Helpers.cs</c>. Export dùng <c>SearchPagedAsync</c>; Import đi qua <c>ServiceImportService</c> → <see cref="Create"/>.</para>
/// Cài thêm <see cref="IExportRowsEnricher{TDTO}"/> (R47.K): xuất «dòng đã chọn» điền tên loại / đơn vị / kho như lưới (<c>ServiceService.Read.cs</c>).
/// Phụ thuộc: <see cref="IServiceRepository"/>; CHỈ ĐỌC / kiểm cùng khách sạn: <see cref="IServiceTypeRepository"/>, <see cref="IWarehouseRepository"/>, <see cref="IHotelServiceBindingRepository"/>, <see cref="ITransactionRepository"/>, <see cref="IPartnerReceiptRepository"/>, <see cref="ITimeSystemRepository"/>;
/// <see cref="IUnitRepository"/> (đơn vị tính của khách sạn — A-97), <see cref="ITaxAndServiceChargeRepository"/> (có phạm vi); dùng chung: <see cref="IHotelRepository"/>, <see cref="IProductsServiceRepository"/>; <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class ServiceService : IServiceService, IExportRowsEnricher<ServiceDTO>
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Transaction", "ServiceId"), new("PartnerReceipt", "ServiceId"), new("HotelServiceBinding", "ServiceId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-10-40).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — <c>model.yaml root.listStandard.pageSize.max</c> (R-02-10-40).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Số mục tối đa của các ô chọn (loại dịch vụ / kho).</summary>
    private const int MaxLookupItems = 50;

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên dịch vụ đã tồn tại";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Code tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Price", "TaxRate", "ServiceCharge", "BillType", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IServiceRepository _repository;
    private readonly IServiceTypeRepository _serviceTypeRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IUnitRepository _unitRepository;
    private readonly ITaxAndServiceChargeRepository _taxRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly IHotelServiceBindingRepository _bindingRepository;
    private readonly IProductsServiceRepository _productsServiceRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IPartnerReceiptRepository _receiptRepository;
    private readonly ITimeSystemRepository _timeSystemRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository dịch vụ + các bảng chỉ đọc / kiểm có phạm vi, ngữ cảnh khách sạn, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository dịch vụ (có phạm vi khách sạn).</param>
    /// <param name="serviceTypeRepository">Repository loại dịch vụ — kiểm cùng khách sạn, đọc Nature / Status.</param>
    /// <param name="warehouseRepository">Repository kho — kiểm kho xuất cùng khách sạn, đang Sử dụng.</param>
    /// <param name="unitRepository">Repository đơn vị tính của khách sạn (có phạm vi — A-97).</param>
    /// <param name="taxRepository">Repository mức thuế / phí — nguồn ô «Chọn từ danh mục».</param>
    /// <param name="hotelRepository">Repository khách sạn — mức mặc định điền sẵn.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="bindingRepository">Repository dòng gán cấu hình — chặn ngừng / xoá / đổi BillType / IsNET khi đang gán.</param>
    /// <param name="productsServiceRepository">Repository liên kết sản phẩm — đếm (khoá BillType) và xoá cùng dịch vụ.</param>
    /// <param name="transactionRepository">Repository giao dịch — chỉ đọc để đếm <c>ServiceId</c>.</param>
    /// <param name="receiptRepository">Repository phiếu thu đối tác — chỉ đọc để đếm <c>ServiceId</c>.</param>
    /// <param name="timeSystemRepository">Repository ngày hệ thống — nhãn hiệu lực.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public ServiceService(
        ILogger<ServiceService> logger,
        IServiceRepository repository,
        IServiceTypeRepository serviceTypeRepository,
        IWarehouseRepository warehouseRepository,
        IUnitRepository unitRepository,
        ITaxAndServiceChargeRepository taxRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        IHotelServiceBindingRepository bindingRepository,
        IProductsServiceRepository productsServiceRepository,
        ITransactionRepository transactionRepository,
        IPartnerReceiptRepository receiptRepository,
        ITimeSystemRepository timeSystemRepository,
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
        _serviceTypeRepository = serviceTypeRepository;
        _warehouseRepository = warehouseRepository;
        _unitRepository = unitRepository;
        _taxRepository = taxRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _bindingRepository = bindingRepository;
        _productsServiceRepository = productsServiceRepository;
        _transactionRepository = transactionRepository;
        _receiptRepository = receiptRepository;
        _timeSystemRepository = timeSystemRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm dịch vụ mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi dưới đúng ô.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm [AI-PROPOSED]: loại cha cùng khách sạn (<c>RequireSameHotelAsync</c> ⇒ khách sạn khác 403) và đang Sử dụng (PARENT_INACTIVE — R-02-10-5/6) → chuẩn hoá + kiểm ô theo Nature (<c>ApplyNatureRules</c>: R-02-10-7…11, 22–25, 28, 30, 32) → trùng Mã rồi Tên TRONG khách sạn, kể cả Ngừng sử dụng,
    /// không phân biệt hoa thường (R-02-10-3/4; <c>DuplicateValidator</c> chạy trên repository có phạm vi). <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh (giá trị nào khác bị bỏ — R-02-10-1). Điền CreatedDate / CreatedUser (R-02-10-38, A-59).
    /// Trạng thái loại cha được ĐỌC LẠI trong giao dịch ghi (R-02-10-6; không có khoá hàng nên đây là xấp xỉ gần nhất trong khung — A-85 cấm <c>ExecuteUpdate</c> / SQL thô). Cảnh báo mềm thuế suất ngoài danh mục (R-02-10-13) và Đặt cọc / Hoàn tiền không tiền mặt (R-02-10-27) là bước của giao diện.
    /// [Side-effect] Ghi <c>dbo.Service</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục.
    /// </remarks>
    public async Task<APIResponse<ServiceDTO>> Create(CreateServiceCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Thiếu loại dịch vụ → từ chối dưới ô Loại dịch vụ, không âm thầm loại 0 (R-02-10-5).
            if (model.ServiceTypeId is not > 0)
                return Fail(MSG_TYPE_REQUIRED, nameof(CreateServiceCommand.ServiceTypeId));
            var typeId = model.ServiceTypeId.Value;

            // [Guard] Khoá ngoại ServiceTypeId: khách sạn KHÁC ⇒ HotelAccessDeniedException (403); không tồn tại ⇒ HotelReferenceNotFoundException (bắt ở cuối hàm) — A-84 mục 2.
            await _serviceTypeRepository.RequireSameHotelAsync(typeId, ct);
            var type = await _serviceTypeRepository.GetByIdAsync(typeId, cancellationToken: ct);
            if (type == null)
                return Fail(MSG_TYPE_NOT_FOUND, nameof(CreateServiceCommand.ServiceTypeId));
            // [Guard] Thêm dịch vụ dưới loại đang Ngừng sử dụng → CHẶN dưới ô Loại dịch vụ (R-02-10-6, PARENT_INACTIVE).
            if (!type.Status)
                return Fail(ParentInactiveOnCreateMessage(type.Code), nameof(CreateServiceCommand.ServiceTypeId));

            var data = new Service
            {
                ServiceTypeId = typeId,
                Code = model.Code,
                Name = model.Name,
                Status = model.Status,
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };
            var invalid = await ApplyNatureRulesAsync(data, null, FromCreate(model), type, ct);
            if (invalid != null)
                return invalid;

            var dup = await DuplicateValidator.ValidateFields<Service>(
                _repository,
                (x => x.Code, model.Code, "Mã dịch vụ", null),
                (x => x.Name, model.Name, "Tên dịch vụ", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-10-4). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<ServiceDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var lines = await BuildCreateLogLinesAsync(data, type, ct);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-10-39). HotelId do repository gán trong AddAsync.
            // ĐỌC LẠI Status loại cha TRONG giao dịch ghi (R-02-10-6): loại vừa bị ngừng giữa lúc kiểm và lúc ghi ⇒ chặn, không ghi gì.
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ServiceDTO>?>(async () =>
            {
                var current = await _serviceTypeRepository.GetByIdAsync(typeId, cancellationToken: ct);
                if (current == null)
                    return Fail(MSG_TYPE_NOT_FOUND, nameof(CreateServiceCommand.ServiceTypeId));
                if (!current.Status)
                    return Fail(ParentInactiveOnCreateMessage(current.Code), nameof(CreateServiceCommand.ServiceTypeId));

                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in lines)
                    await _logService.AddLogAsync(data.Id, line);
                return null;
            }, cancellationToken: ct);
            if (blocked != null)
                return blocked;

            return APIResponseWith<ServiceDTO>.StatusOk(await ToDtoAsync(data, ct));
        }
        catch (HotelReferenceNotFoundException)
        {
            // Loại dịch vụ / kho không tồn tại (RequireSameHotelAsync) → lỗi dưới ô, không phải lỗi hệ thống.
            return Fail(MSG_TYPE_NOT_FOUND, nameof(CreateServiceCommand.ServiceTypeId));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceDTO>(ex); }
    }

    /// <summary>Sửa dịch vụ (thuộc tính thường; KHÔNG Price / TaxRate / ServiceCharge / IsNET / ServiceTypeId).</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi dưới đúng ô.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm [AI-PROPOSED]: NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403) → mốc <c>ExpectedUpdatedDate</c> (thiếu / lệch ⇒ ERR-STATE, A-140 C2 / A-142) → Status bắt buộc → ô theo Nature (<c>ApplyNatureRules</c>) → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-02-10-4) → các khoá (đếm lại — PRD 9.x).
    /// TOÀN BỘ (nạp bản ghi, kiểm, khoá, ghi) chạy trong MỘT giao dịch SERIALIZABLE (dev chốt Q3 theo đề xuất reviewer 2026-12-03, A-142): khoá khoảng của phép đếm giữ tới khi commit; bế tắc 1205 ⇒ <c>ConcurrentWrite</c>; concurrency token <c>UpdatedDate</c> chạm 0 dòng ⇒ ERR-STATE. Các khoá:
    /// khoá <c>IsCash</c> khi đã có tham chiếu (KEY_ATTRIBUTE_LOCKED — R-02-10-26) · khoá <c>BillType</c> (BILL_TYPE_LOCKED — R-02-10-20) · bật <c>IsDiscountTrans</c> khi đang gán cấu hình (DISCOUNT_CONFLICT — R-02-10-23) · tắt Status khi đang gán (BOUND_TO_CONFIG — R-02-10-36) · bật lại Status cần loại cha + kho xuất đang Sử dụng (R-02-10-6/31).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 «một dòng mỗi trường đổi»]. <c>HotelId</c> không bao giờ đổi. Cảnh báo ngừng sử dụng khi còn tham chiếu (R-02-10-35) là bước của giao diện — máy chủ không ép cờ xác nhận.
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-10-38) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (R-02-10-21/22, A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<ServiceDTO>> Edit(EditServiceCommand model, CancellationToken ct = default)
    {
        try
        {
            Service? data = null;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ServiceDTO>?>(async () =>
            {
                // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng: khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại".
                var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED, nạp TRONG giao dịch SERIALIZABLE (giữ khoá tới khi commit)
                if (existing == null)
                    return Fail(ResponseMessages.NotFound);

                // [Guard] Khoá lạc quan (A-140 C2 / A-141 — dev chốt theo đề xuất reviewer 2026-12-03, A-142): thiếu mốc / mốc lệch (người khác đã sửa, bật / tắt / đổi thuế phí hàng loạt, đổi giá sau lúc mở hộp) ⇒ ERR-STATE, KHÔNG ghi — giao diện nạp lại bản ghi.
                if (model.ExpectedUpdatedDate is null)
                    return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                    return CatalogEditStamp.StateChanged<ServiceDTO>();

                // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-10-42, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
                var codeLocked = CatalogCodeLock.Check<ServiceDTO>(existing.Code, model.Code);
                if (codeLocked != null)
                    return codeLocked;

                // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → false lặng lẽ (che đường gọi trực tiếp dịch vụ — API đã chặn bằng [Required]).
                if (model.Status is null)
                    return Fail("Trạng thái không được để trống", nameof(EditServiceCommand.Status));
                // [Guard] BillType / IsAllowEditPrice / IsDiscountTrans cũng KHÔNG mặc định ở lệnh sửa: thiếu ⇒ từ chối dưới đúng ô, không lặng lẽ TẮT cờ / đổi BillItems → Default.
                if (model.BillType is null)
                    return Fail("Cách ghi bill không được để trống", nameof(EditServiceCommand.BillType));
                if (model.IsAllowEditPrice is null)
                    return Fail("Cho sửa giá không được để trống", nameof(EditServiceCommand.IsAllowEditPrice));
                if (model.IsDiscountTrans is null)
                    return Fail("Giao dịch Discount không được để trống", nameof(EditServiceCommand.IsDiscountTrans));

                var type = await _serviceTypeRepository.GetByIdAsync(existing.ServiceTypeId, cancellationToken: ct);
                if (type == null)
                    return Fail(MSG_TYPE_NOT_FOUND, nameof(CreateServiceCommand.ServiceTypeId));

                // Chụp giá trị CŨ TRƯỚC khi chuẩn hoá đè lên bản ghi đang theo dõi (cần cho "cũ → mới" và cho các khoá thuộc tính).
                var before = CloneOf(existing);
                existing.Code = model.Code;
                existing.Name = model.Name;
                existing.Status = model.Status.Value;
                var invalid = await ApplyNatureRulesAsync(existing, before, FromEdit(model, before), type, ct);
                if (invalid != null)
                    return invalid;

                var dup = await DuplicateValidator.ValidateFields<Service>(
                    _repository,
                    (x => x.Code, model.Code, "Mã dịch vụ", model.Id),
                    (x => x.Name, model.Name, "Tên dịch vụ", model.Id));
                // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-10-4).
                if (dup != null)
                    return APIResponseWith<ServiceDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

                var changeLines = await BuildChangeLinesAsync(before, existing, type, ct);
                data = existing;
                // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có.
                if (changeLines.Count == 0)
                    return null;

                // KEY_ATTRIBUTE_LOCKED / BILL_TYPE_LOCKED / DISCOUNT_CONFLICT / BOUND_TO_CONFIG / bật lại: đếm + đọc lại TRONG giao dịch SERIALIZABLE (A-142) — vi phạm thì trả lỗi, không ghi gì.
                var guard = await CheckEditGuardsAsync(before, existing, type, ct);
                if (guard != null) return guard;

                existing.UpdatedDate = CatalogEditStamp.Next(before.UpdatedDate, before.CreatedDate);   // mốc luôn TĂNG dù đồng hồ lùi (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;
                _repository.Update(existing);
                // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);
            if (blocked != null)
                return blocked;

            return APIResponseWith<ServiceDTO>.StatusOk(await ToDtoAsync(data!, ct));
        }
        catch (HotelReferenceNotFoundException)
        {
            return Fail(MSG_WAREHOUSE_INVALID, nameof(EditServiceCommand.WarehouseId));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (ServiceConfiguration): UPDATE chạm 0 dòng = người khác đã sửa / đổi giá / ghi hàng loạt / xoá giữa lúc nạp và lúc lưu (A-140 C2):
            // hàng CÒN ⇒ ERR-STATE (giao diện nạp lại); hàng MẤT ⇒ «Dữ liệu không tồn tại».
            return await ConcurrencyFailureAsync(model.Id, "sửa", ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("sửa");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceDTO>(ex); }
    }

    /// <summary>Đổi giá niêm yết, thuế suất, phí dịch vụ và cờ «giá đã gồm thuế phí» của MỘT dịch vụ Revenue (quyền ChangePricing).</summary>
    /// <param name="model">Bốn giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi dưới đúng ô.</returns>
    /// <remarks>
    /// [Rule] Chỉ dịch vụ Revenue đã có Id (R-02-10-16) — Payment bị từ chối. Kiểm Price (số nguyên đồng 0…9,999,999,999,999), TaxRate (0…100, ≤ 2 chữ số thập phân), ServiceCharge (R-02-10-9/10/11); <c>IsNET</c> → false khi dịch vụ đang gán CANCEL_FEE / COMPENSATION ⇒ BOUND_KEEP_ISNET (R-02-10-18) — tắt IsNET chạy giao dịch SERIALIZABLE (đọc lại dòng gán TRONG giao dịch, A-143), đổi khác RepeatableRead.
    /// Không trường nào đổi ⇒ không ghi / không nhật ký. Hộp xác nhận «Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu» là bước giao diện.
    /// [Side-effect] Điền UpdatedDate / UpdatedUser + MỘT dòng <c>adm.Log</c> «trường: cũ → mới» cho MỖI trường đổi (R-02-10-17, A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<ServiceDTO>> ChangePricing(ChangeServicePricingCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (existing == null)
                return Fail(ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan của Đổi giá (giá / thuế / phí là tiền — dev chốt Q1 theo đề xuất reviewer 2026-12-03, A-142): thiếu / lệch mốc ⇒ ERR-STATE, KHÔNG ghi — không đè giá / thuế người khác vừa đổi
            // (kể cả đổi thuế / phí hàng loạt). Người khác ghi chen SAU bước này ⇒ concurrency token ⇒ ERR-STATE.
            if (model.ExpectedUpdatedDate is null)
                return Fail(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<ServiceDTO>();

            var type = await _serviceTypeRepository.GetByIdAsync(existing.ServiceTypeId, cancellationToken: ct);
            // [Guard] Dịch vụ thanh toán không có giá niêm yết / thuế / phí (R-02-10-7/8, R-02-10-16: «chỉ thuộc loại Nature 0»).
            if (type == null || type.Nature != EServiceTypeNature.Revenue)
                return Fail(MSG_PRICING_NOT_REVENUE);

            // Nhập thiếu → từ chối dưới đúng ô (che đường gọi trực tiếp dịch vụ — API đã chặn bằng [Required]).
            var invalid = ValidatePricing<ServiceDTO>(model.Price, model.TaxRate, model.ServiceCharge, model.IsNET);
            if (invalid != null)
                return invalid;
            var price = model.Price!.Value;
            var taxRate = model.TaxRate!.Value;
            var serviceCharge = model.ServiceCharge!.Value;
            var isNet = model.IsNET!.Value;

            var changeLines = new List<string>();
            if (existing.Price != price)
                changeLines.Add($"Giá: {FormatNumber(existing.Price)} → {FormatNumber(price)}");
            if (existing.TaxRate != taxRate)
                changeLines.Add(RateChangeLine(isTax: true, existing.TaxRate, taxRate));
            if (existing.ServiceCharge != serviceCharge)
                changeLines.Add(RateChangeLine(isTax: false, existing.ServiceCharge, serviceCharge));
            if (existing.IsNET != isNet)
                changeLines.Add($"Giá đã gồm thuế phí: {ChangeLogText.FlagText(existing.IsNET, TextYes, TextNo)} → {ChangeLogText.FlagText(isNet, TextYes, TextNo)}");
            // [Guard] Không giá trị nào đổi → không ghi CSDL / nhật ký (R-02-10-17).
            if (changeLines.Count == 0)
                return APIResponseWith<ServiceDTO>.StatusOk(await ToDtoAsync(existing, ct));

            // Tắt IsNET (true → false) ⇒ giao dịch SERIALIZABLE: phép đọc dòng gán BOUND_KEEP_ISNET giữ khoá khoảng tới khi commit, «Gán dịch vụ cấu hình» CANCEL_FEE / COMPENSATION chen vào phải chờ (chống write-skew);
            // các đổi giá khác giữ RepeatableRead + khoá lạc quan (dev chốt theo đề xuất reviewer 2026-12-03, A-143). Bế tắc 1205 ⇒ ConcurrentWrite (catch dưới).
            var turningNetOff = existing.IsNET && !isNet;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ServiceDTO>?>(async () =>
            {
                // [Guard] BOUND_KEEP_ISNET: đang gán CANCEL_FEE / COMPENSATION thì phải giữ IsNET bật (R-02-10-18) — đọc lại dòng gán trong giao dịch ghi.
                if (turningNetOff)
                {
                    var bound = (await _bindingRepository.GetByServiceIdsAsync([existing.Id], ct)).FirstOrDefault();
                    if (bound != null && HotelServiceBindingCodes.RequiresNet(bound.BindingCode))
                        return Fail(BoundKeepNetMessage(bound.BindingCode), nameof(ChangeServicePricingCommand.IsNET));
                }

                existing.Price = price;
                existing.TaxRate = taxRate;
                existing.ServiceCharge = serviceCharge;
                existing.IsNET = isNet;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn TĂNG (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;
                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, turningNetOff ? System.Data.IsolationLevel.Serializable : System.Data.IsolationLevel.RepeatableRead, ct);
            if (blocked != null)
                return blocked;

            return APIResponseWith<ServiceDTO>.StatusOk(await ToDtoAsync(existing, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Concurrency token UpdatedDate: hàng còn ⇒ ERR-STATE (người khác vừa đổi), hàng mất ⇒ «Dữ liệu không tồn tại».
            return await ConcurrencyFailureAsync(model.Id, "đổi giá", ct);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("đổi giá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceDTO>(ex); }
    }

    /// <summary>Xoá THẬT một dịch vụ khi không đang gán cấu hình và không còn giao dịch / phiếu thu tham chiếu.</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; BOUND_TO_CONFIG; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đang gán cấu hình ⇒ CHẶN «Dịch vụ đang được gán cho cấu hình [BindingCode]; hãy bỏ gán trước» (R-02-10-36); đếm lại <c>Transaction.ServiceId</c> + <c>PartnerReceipt.ServiceId</c> (mọi trạng thái, trong khách sạn của vai trò) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá;
    /// tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-02-10-37). Hàm đếm KHÔNG tính <c>ProductsService</c> nên dịch vụ chỉ còn liên kết sản phẩm vẫn xoá được, các dòng <c>ProductsService</c> của dịch vụ bị xoá CÙNG giao dịch (R-02-10-37). Bản ghi khách sạn khác ⇒ 403.
    /// [Side-effect] Xoá dòng <c>dbo.Service</c> + các dòng <c>dbo.ProductsService</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu). Không cascade khác, không xoá mềm; Mã / Tên được dùng lại sau khi xoá thật (R-02-10-3).
    /// </remarks>
    public async Task<APIResponse<ServiceDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            Service? entity = null;
            // Nạp + đếm lại + xoá trong MỘT giao dịch SERIALIZABLE: còn tham chiếu / đang gán thì trả lỗi, không ghi gì.
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ServiceDTO>?>(async () =>
            {
                entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED, nạp lại TRONG giao dịch (giữ khoá tới khi commit); khách sạn khác ⇒ 403
                // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
                if (entity == null)
                    return Fail(ResponseMessages.NotFound);

                var counts = await CountAllReferencesAsync([id], ct);
                // [Guard] BOUND_TO_CONFIG: đang gán cấu hình → bỏ gán trước (R-02-10-36).
                if (counts.BindingCode(id) is { } bindingCode)
                    return Fail(BoundMessage(bindingCode));
                var total = counts.Total(id);
                // [Guard] Còn giao dịch / phiếu thu tham chiếu → chặn xoá, giữ bản ghi (R-02-10-37).
                if (total > 0)
                    return Fail(InUseMessage(total));

                foreach (var link in await _productsServiceRepository.GetTrackedByServiceAsync(id, ct))
                    _productsServiceRepository.Delete(link);
                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa dịch vụ: {ChangeLogText.Quote(entity.Name)} (mã {ChangeLogText.Quote(entity.Code)})");
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3 / A-142, lessons #26): khoá khoảng của phép đếm giao dịch / phiếu thu + dòng gán cấu hình tới khi commit — tham chiếu / dòng gán chen vào phải chờ
            if (blocked != null)
                return blocked;

            return _response.StatusOk<ServiceDTO>(entity!);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (⇒ «không còn» — mục tiêu đã đạt) HOẶC người khác vừa sửa nó (concurrency token ⇒ hàng còn ⇒ ERR-STATE, giao diện nạp lại rồi xoá lại).
            return await ConcurrencyFailureAsync(id, "xoá", ct);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse("xoá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceDTO>(ex); }
    }
}
