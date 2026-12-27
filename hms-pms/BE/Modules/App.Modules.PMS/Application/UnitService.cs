using System.Data;
using System.Text;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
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
/// Dịch vụ nghiệp vụ của đơn vị tính (MOD-01 · F-01-03) — danh mục THEO KHÁCH SẠN (A-97): <c>HotelId</c> do repository gán / lọc theo vai trò (A-83, A-84); bản ghi khách sạn khác gọi theo Id ⇒ 403 (R-01-03-17).
/// <para>Luồng: SearchPaged / Count (lọc Mã · Tên · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng, kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường, kiểm toán, nhật ký một dòng mỗi trường — A-67;
/// Edit còn ép xác nhận khi ĐỔI TÊN đơn vị đang được tham chiếu — R-01-03-11/12) → Delete (đếm lại tham chiếu <c>Service.UnitId</c> + <c>Product.UnitId</c> của khách sạn trong cùng giao dịch xoá, &gt; 0 thì chặn — R-01-03-9/10)
/// · CountReferences (đếm trước cho giao diện — R-01-03-8/9/11). KHÔNG cache danh mục (A-84 mục 4).</para>
/// Phụ thuộc: <see cref="IUnitRepository"/>, <see cref="IServiceRepository"/> + <see cref="IProductRepository"/> (CHỈ ĐỌC để đếm — có phạm vi khách sạn), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class UnitService : IUnitService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Service", "UnitId"), new("Product", "UnitId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-01-03-18, BR-M01-040; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-01-03-18, BR-M01-040; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — dịch vụ (<c>Service.UnitId</c>, DC-12).</summary>
    private const string ReferenceTableService = "Service";

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — sản phẩm (<c>Product.UnitId</c>, DC-12).</summary>
    private const string ReferenceTableProduct = "Product";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước) mà KHÔNG nhận ra trường từ tên chỉ mục — nhận ra thì trả câu + khoá trường qua <see cref="CatalogUniqueViolation"/> (A-145).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên đơn vị tính đã tồn tại";

    /// <summary>Câu báo khi đổi Tên đơn vị đã được dịch vụ / sản phẩm dùng (nhãn truy vết UNIT_NAME_LOCKED; R-01-03-11/12/13, dev 2026-12-09) — gắn khoá trường <c>Name</c>.</summary>
    private const string MSG_NAME_LOCKED = "Đơn vị tính đã được dùng nên không đổi được Tên";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IUnitRepository _repository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IProductRepository _productRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository đơn vị tính.</param>
    /// <param name="serviceRepository">Repository dịch vụ — chỉ đọc để đếm tham chiếu <c>Service.UnitId</c>.</param>
    /// <param name="productRepository">Repository sản phẩm — chỉ đọc để đếm tham chiếu <c>Product.UnitId</c>.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public UnitService(
        ILogger<UnitService> logger,
        IUnitRepository repository,
        IServiceRepository serviceRepository,
        IProductRepository productRepository,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _serviceRepository = serviceRepository;
        _productRepository = productRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang đơn vị tính CỦA KHÁCH SẠN của vai trò theo Mã / Tên / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="UnitDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-01-03-18); thứ tự mặc định Id giảm dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<UnitDTO>>> SearchPagedAsync(UnitSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Unit, UnitSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Unit, UnitDTO>(data);
            await _userMapping.MapUserObjectsAsync<UnitDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<UnitDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2). [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(UnitCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<Unit, UnitCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy đơn vị tính mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-01-03 luồng Sửa bước 1).</summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.7); bản ghi khách sạn khác ⇒ 403 (R-01-03-17).</returns>
    public async Task<APIResponse<UnitDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<UnitDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<UnitDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một đơn vị tính theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4 / cảnh báo đổi tên M5).</summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0 (Service, Product); rỗng = không còn tham chiếu.</returns>
    /// <remarks>[Rule] Đếm trong khách sạn của vai trò (R-01-03-8/9/10/11, A-97): đơn vị khách sạn khác ⇒ 403 TRƯỚC khi đếm, không còn ⇒ rỗng; repository dịch vụ / sản phẩm có phạm vi nên chỉ thấy bản ghi của khách sạn đó; <c>Service.UnitId</c> NULL không tính. [Side-effect] Chỉ đọc, không nhật ký.</remarks>
    public async Task<APIResponse<List<UnitReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Đơn vị của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<UnitReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<UnitReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<UnitReferenceCountDTO>>(ex); }
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm đơn vị tính mới.</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Trùng Mã hoặc Tên với MỌI bản ghi CỦA KHÁCH SẠN (kể cả Ngừng sử dụng), không phân biệt hoa thường → từ chối, không ghi (R-01-03-3/4/5); khách sạn khác được dùng cùng Mã / Tên. Điền CreatedDate / CreatedUser = người đang đăng nhập (R-01-03-15, A-59); <c>HotelId</c> do repository gán (R-01-03-17).
    /// [Side-effect] Ghi <c>dbo.Unit</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu).
    /// </remarks>
    public async Task<APIResponse<UnitDTO>> Create(CreateUnitCommand model, CancellationToken ct = default)
    {
        try
        {
            var dup = await DuplicateValidator.ValidateFields<Unit>(
                _repository,
                (x => x.Code, model.Code, "Mã đơn vị tính", null),
                (x => x.Name, model.Name, "Tên đơn vị tính", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-01-03-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<UnitDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeCreateValidateAsync(model, ct);
            if (customError != null) return customError;

            var data = _mapper.Map<Unit>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            await BeforeCreateMutateAsync(model, data, ct);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-01-03-16).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            await AfterCreateAsync(data, ct);

            return APIResponseWith<UnitDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<UnitDTO>(ex, MSG_DUPLICATE, "Mã đơn vị tính", model.Code, "Tên đơn vị tính", model.Name);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<UnitDTO>(ex); }
    }

    /// <summary>Sửa đơn vị tính.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; lỗi trùng Mã / Tên; "Mã không đổi được sau khi tạo"; hoặc "Đơn vị tính đã được dùng nên không đổi được Tên".</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: dữ liệu (ở lệnh) → NOT_FOUND / khách sạn khác (403) → Mã khác Mã đang lưu ⇒ CODE_IMMUTABLE (R-01-03-6) → trùng Mã / Tên TRONG khách sạn, LOẠI TRỪ chính bản ghi (R-01-03-5) → đổi Tên khi còn dịch vụ / sản phẩm của khách sạn dùng đơn vị (mọi trạng thái) ⇒ TỪ CHỐI UNIT_NAME_LOCKED, không ghi (R-01-03-11/12/13). Đơn vị chưa ai dùng vẫn đổi Tên được. <c>HotelId</c> không đổi (R-01-03-17).
    /// "Đổi tên" = Tên (đã cắt khoảng trắng) khác Tên đang lưu theo từng ký tự, hoa-thường / dấu đều tính, sau khi chuẩn hoá Unicode NFC [AI-PROPOSED: decisions #16].
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"]. Không còn cờ xác nhận đổi tên (dev 2026-12-09): client cũ còn gửi <c>ConfirmUnitRename</c> thì trường thừa bị bỏ qua, KHÔNG mở khoá đổi Tên.
    /// [Side-effect] Đếm lại tham chiếu TRONG giao dịch ghi SERIALIZABLE (PRD 9.12, A-145) — CHỈ khi đổi Tên; bế tắc 1205 ⇒ «ghi cùng lúc» (ResponseMessages.ConcurrentWrite); điền UpdatedDate / UpdatedUser (R-01-03-15) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<UnitDTO>> Edit(EditUnitCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh sửa KHÔNG có mặc định cho Status (khác lệnh thêm): thiếu trường ⇒ từ chối, KHÔNG lặng lẽ bật lại bản ghi đang Ngừng sử dụng.
            // Lớp chặn thứ nhất là [Required] của lệnh (MVC); đây là chốt thứ hai cho nơi gọi thẳng dịch vụ mà không qua MVC.
            if (model.Status is null)
                return APIResponseWith<UnitDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditUnitCommand.Status));
            // [Guard] Thiếu mốc của bản ghi lúc mở hộp ⇒ từ chối, không đọc / ghi (A-140 C2). Chốt thứ hai sau [Required] của lệnh.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<UnitDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            var status = model.Status.Value;   // từ đây CHỈ dùng giá trị đã kiểm

            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403 (R-01-03-17)
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (PRD 9.7).
            if (existing == null)
                return APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Mốc lệch theo tick ⇒ ERR-STATE (A-140 C2): người khác đã sửa đơn vị sau lúc mở hộp — KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất.
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<UnitDTO>();

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-01-03-6, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<UnitDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            var dup = await DuplicateValidator.ValidateFields<Unit>(
                _repository,
                (x => x.Code, model.Code, "Mã đơn vị tính", model.Id),
                (x => x.Name, model.Name, "Tên đơn vị tính", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC (loại trừ chính nó) → từ chối, không ghi (R-01-03-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<UnitDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeEditValidateAsync(model, existing, ct);
            if (customError != null) return customError;

            // Chụp thay đổi + cờ "đổi tên chưa xác nhận" TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới" và để so tên).
            var changeLines = BuildChangeLines(existing, model, status);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<UnitDTO>.StatusOk(await ToDtoAsync(existing));

            var renamed = IsRenamed(existing.Name, model.Name);

            // Đếm lại tham chiếu + ghi trong MỘT giao dịch (PRD 9.12). Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch; dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            // Có đếm (đổi Tên) ⇒ SERIALIZABLE: khoá khoảng đọc của Service / Product tới khi commit, dịch vụ / sản phẩm gắn đơn vị chen vào sau lần đếm phải chờ (A-145, lessons #26; PRD 9.12).
            // Không đếm ⇒ giữ mức mặc định của bộ chạy giao dịch.
            var isolation = renamed ? IsolationLevel.Serializable : IsolationLevel.RepeatableRead;
            var refused = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // [Guard] Đổi Tên đơn vị đã được Service / Product dùng (mọi trạng thái) → từ chối, KHÔNG ghi gì kể cả khi gọi thẳng API (R-01-03-11/12/13, dev 2026-12-09: không còn luồng xác nhận đổi tên).
                if (renamed && (await CountReferenceItemsAsync(existing.Id, ct)).Count > 0)
                    return true;

                _mapper.Map(model, existing);
                existing.Status = status;   // giá trị ĐÃ kiểm — không phó mặc bộ ánh xạ cho bool? → bool
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // luôn > mốc cũ (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;

                await BeforeEditMutateAsync(model, existing, ct);

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return false;
            }, isolation, ct);

            // [Guard] Giao dịch trên đã từ chối và không ghi gì → trả câu báo của hợp đồng, đặt dưới ô Tên (UNIT_NAME_LOCKED).
            if (refused)
                return APIResponseWith<UnitDTO>.WithMessage(false, MSG_NAME_LOCKED, nameof(EditUnitCommand.Name));

            await AfterEditAsync(existing, ct);

            return APIResponseWith<UnitDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa ghi (ERR-STATE) hoặc vừa xoá ("không còn", PRD 9.7) — giao dịch đã huỷ, kể cả dòng nhật ký.
            return await ConcurrencyReplyAsync(model.Id, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<UnitDTO>(ex, MSG_DUPLICATE, "Mã đơn vị tính", model.Code, "Tên đơn vị tính", model.Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của lần đổi tên có đếm tranh khoá khoảng với lượt ghi Service / Product — A-145): SQL Server ĐÃ rollback cả giao dịch, kể cả dòng nhật ký ⇒ báo «thử lại».
            _logger.LogInformation("Deadlock khi sửa đơn vị tính {UnitId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<UnitDTO>(ex); }
    }

    /// <summary>Xoá THẬT một đơn vị tính khi không còn dịch vụ / sản phẩm tham chiếu.</summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng"; đơn vị của khách sạn khác ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Service.UnitId</c> + <c>Product.UnitId</c> của khách sạn NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; &gt; 0 ⇒ CHẶN, giữ bản ghi (R-01-03-9, R-01-03-10, PRD 9.10). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-01-03-4).
    /// Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.10].
    /// [Side-effect] Xoá dòng <c>dbo.Unit</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<UnitDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity, ct);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (PRD 9.10, A-140 C3, lessons #26): khoá khoảng đọc tới khi commit nên dịch vụ / sản phẩm gắn đơn vị chen vào giữa lúc đếm và lúc xoá bị chặn;
            // còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa đơn vị tính: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn dịch vụ / sản phẩm tham chiếu → chặn xoá, giữ bản ghi (R-01-03-9); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<UnitDTO>.WithMessage(false, $"Không thể xoá vì đã có {referenced} bản ghi khác sử dụng");

            await AfterDeleteAsync(entity, ct);

            return _response.StatusOk<UnitDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa sửa (ERR-STATE, không xoá) hoặc vừa xoá ("không còn", PRD 9.7).
            return await ConcurrencyReplyAsync(id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không coi là lỗi hệ thống.
            _logger.LogInformation("Deadlock khi xoá đơn vị tính {UnitId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<UnitDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HOOKS (Tier 2 — mặc định no-op; ghi đè ở lớp con)
    // ──────────────────────────────────────────

    /// <summary>Hook kiểm tra tuỳ biến trước khi thêm — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<UnitDTO>?> BeforeCreateValidateAsync(CreateUnitCommand model, CancellationToken ct)
        => Task.FromResult<APIResponse<UnitDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi thêm.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="data">Entity sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeCreateMutateAsync(CreateUnitCommand model, Unit data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi thêm thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterCreateAsync(Unit data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi sửa — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="existing">Entity hiện có (chưa đổi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<UnitDTO>?> BeforeEditValidateAsync(EditUnitCommand model, Unit existing, CancellationToken ct)
        => Task.FromResult<APIResponse<UnitDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="data">Entity đã ánh xạ, sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeEditMutateAsync(EditUnitCommand model, Unit data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi sửa thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterEditAsync(Unit data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi xoá — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="id">Id cần xoá.</param>
    /// <param name="existing">Entity hiện có.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<UnitDTO>?> BeforeDeleteValidateAsync(int id, Unit existing, CancellationToken ct)
        => Task.FromResult<APIResponse<UnitDTO>?>(null);

    /// <summary>Hook sau khi xoá thành công.</summary>
    /// <param name="data">Entity đã xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterDeleteAsync(Unit data, CancellationToken ct) => Task.CompletedTask;

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>
    /// Hàm làm gì: cho biết Tên mới có phải là "đổi tên" so với Tên đang lưu hay không — so từng ký tự theo thứ tự (hoa-thường và dấu đều tính là đổi, R-01-03-11, BR-M01-056)
    /// SAU khi chuẩn hoá Unicode NFC cả hai vế để cùng một chữ gõ dạng tổ hợp / dựng sẵn không bị tính nhầm là đổi [AI-PROPOSED: decisions #16]. Tên mới đã được cắt khoảng trắng đầu / cuối ở lệnh.
    /// </summary>
    /// <param name="currentName">Tên đang lưu.</param>
    /// <param name="newName">Tên mới từ lệnh sửa (đã cắt khoảng trắng).</param>
    /// <returns><c>true</c> khi hai tên khác nhau.</returns>
    private static bool IsRenamed(string currentName, string newName)
        => !string.Equals(currentName.Normalize(NormalizationForm.FormC), newName.Normalize(NormalizationForm.FormC), StringComparison.Ordinal);

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="UnitDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<UnitDTO> ToDtoAsync(Unit entity)
    {
        var dto = _mapper.Map<UnitDTO>(entity);
        await _userMapping.MapUserObjectAsync<UnitDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu đơn vị tính theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện), <see cref="Delete"/> và <see cref="Edit"/> (đếm lại ở máy chủ trong giao dịch ghi).
    /// Hai tham chiếu <c>Service.UnitId</c> (hàng NULL không tính) + <c>Product.UnitId</c> (R-01-03-10, DC-12); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// Đếm qua repository CÓ PHẠM VI nên chỉ trong khách sạn của vai trò — đúng vì dịch vụ / sản phẩm chỉ được gắn đơn vị CÙNG khách sạn (R-01-03-18, R-02-10-8, R-02-11-5).
    /// </summary>
    /// <param name="unitId">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có Count &gt; 0, theo thứ tự Service, Product.</returns>
    private async Task<List<UnitReferenceCountDTO>> CountReferenceItemsAsync(int unitId, CancellationToken ct)
    {
        var items = new List<UnitReferenceCountDTO>();
        var services = await _serviceRepository.CountAsync(x => x.UnitId == unitId, ct);
        if (services > 0)
            items.Add(new UnitReferenceCountDTO { TableName = ReferenceTableService, Count = services });
        var products = await _productRepository.CountAsync(x => x.UnitId == unitId, ct);
        if (products > 0)
            items.Add(new UnitReferenceCountDTO { TableName = ReferenceTableProduct, Count = products });
        return items;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(Unit data)
        =>
        [
            $"Mã: (trống) → {ChangeLogText.Quote(data.Code)}",
            $"Tên: (trống) → {ChangeLogText.Quote(data.Name)}",
            $"Trạng thái: (trống) → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (Mã, Tên mới).</param>
    /// <param name="status">Trạng thái mới — giá trị ĐÃ kiểm khác null.</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(Unit before, EditUnitCommand after, bool status)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (before.Status != status)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: dịch <see cref="DbUpdateConcurrencyException"/> (UPDATE / DELETE chạm 0 dòng vì <c>UpdatedDate</c> là concurrency token — A-140 C2) thành câu cho người dùng: hàng CÒN ⇒ người khác vừa ghi ⇒ ERR-STATE;
    /// hàng MẤT ⇒ đã bị xoá ⇒ "Dữ liệu không tồn tại" (PRD 9.7). Tham số: <paramref name="id"/> — Id đơn vị; <paramref name="ct"/> — token huỷ. Trả về: phong bì lỗi. Tác dụng phụ: một lần đọc CSDL, một dòng log kỹ thuật.
    /// </summary>
    /// <param name="id">Id đơn vị tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phong bì lỗi.</returns>
    private async Task<APIResponse<UnitDTO>> ConcurrencyReplyAsync(int id, CancellationToken ct)
    {
        var stillThere = await _repository.ExistsAsync(id, ct);
        _logger.LogInformation("Đơn vị tính {UnitId} đổi / mất khi lưu (người khác vừa ghi) — còn: {StillThere}.", id, stillThere);
        return stillThere ? CatalogEditStamp.StateChanged<UnitDTO>() : APIResponseWith<UnitDTO>.WithMessage(false, ResponseMessages.NotFound);
    }
}
