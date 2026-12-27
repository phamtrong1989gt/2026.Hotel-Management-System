using System.Data;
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
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của kho (MOD-02 · F-02-16) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-16-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c>), KHÔNG cache danh mục (A-84 mục 4). Module CHỈ lưu danh mục kho: KHÔNG ghi sổ kho / kiểm kê / chuyển kho / dòng giao dịch, KHÔNG tính tồn, KHÔNG phát sự kiện (R-02-16-15);
/// Kho chính (<c>KHO_CHINH</c>) do K77 của module Hotel tạo — module này KHÔNG tạo lại (R-02-16-6).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — cắt khoảng trắng Mã, Tên đã làm ở setter của lệnh; kiểm định dạng; MÃ DÀNH RIÊNG <c>KHO_CHINH</c> với kho thường (R-02-16-5); kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường, kể cả Ngừng sử dụng (R-02-16-3/4);
/// Kho chính khoá Mã / không ngừng / không xoá (R-02-16-8); chặn Ngừng sử dụng khi là kho xuất của dịch vụ đang Sử dụng (USED_BY_ACTIVE_SERVICE — R-02-16-11); đếm lại tham chiếu năm bảng TRONG cùng giao dịch xoá (IN_USE — R-02-16-14); nhật ký một dòng mỗi trường (A-67).
/// Phần đọc: <c>WarehouseService.Read.cs</c>; thao tác hàng loạt: <c>WarehouseService.Batch.cs</c>; hàm dùng chung: <c>WarehouseService.Helpers.cs</c>. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22).</para>
/// Phụ thuộc: <see cref="IWarehouseRepository"/>, <see cref="IServiceRepository"/> + <see cref="ITransactionItemRepository"/> + <see cref="IStockMovementRepository"/> + <see cref="IStockCountRepository"/> + <see cref="IStockTransferRepository"/> + <see cref="IStockReceiptRepository"/> (CHỈ ĐỌC để đếm; năm bảng sau cũng có phạm vi),
/// <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class WarehouseService : IWarehouseService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Service", "WarehouseId"), new("TransactionItem", "WarehouseId"), new("StockMovement", "WarehouseId"), new("StockCount", "WarehouseId"), new("StockReceipt", "WarehouseId"), new("StockTransfer", "FromWarehouseId"), new("StockTransfer", "ToWarehouseId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-16-19; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-16-19; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Số mã dịch vụ tối đa nêu trong câu chặn «kho xuất của dịch vụ đang dùng» (R-02-16-11b, UI-02-16-3) — vượt thì thêm «và N dịch vụ khác».</summary>
    private const int MaxServiceCodesShown = 10;

    /// <summary>Nhãn của Mã trong câu báo trùng — cùng chữ với <c>module.yaml validation.uniqueFields</c>: «Mã kho 'X' đã tồn tại» (câu của <c>DuplicateValidator</c> lõi — decisions.md #16).</summary>
    private const string LabelCode = "Mã kho";

    /// <summary>Nhãn của Tên trong câu báo trùng: «Tên kho 'X' đã tồn tại».</summary>
    private const string LabelName = "Tên kho";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên kho đã tồn tại";

    /// <summary>Câu báo khi Ngừng sử dụng Kho chính (R-02-16-8, MAIN_WAREHOUSE_NO_DEACTIVATE).</summary>
    private const string MSG_MAIN_NO_DEACTIVATE = "Kho chính là kho mặc định, không ngừng sử dụng được";

    /// <summary>Câu báo khi xoá Kho chính, kể cả khi chưa có tham chiếu (R-02-16-8, MAIN_WAREHOUSE_NO_DELETE).</summary>
    private const string MSG_MAIN_NO_DELETE = "Kho chính là kho mặc định, không xoá được";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Code tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "IsActive", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IWarehouseRepository _repository;
    private readonly IServiceRepository _serviceRepository;
    private readonly ITransactionItemRepository _transactionItemRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IStockCountRepository _stockCountRepository;
    private readonly IStockTransferRepository _stockTransferRepository;
    private readonly IStockReceiptRepository _stockReceiptRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository kho + năm bảng chỉ đọc để đếm, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository kho (có phạm vi khách sạn).</param>
    /// <param name="serviceRepository">Repository dịch vụ — chỉ đọc để đếm <c>Service.WarehouseId</c> + lấy mã dịch vụ đang dùng kho làm kho xuất.</param>
    /// <param name="transactionItemRepository">Repository dòng chi tiết giao dịch — chỉ đọc để đếm <c>TransactionItem.WarehouseId</c>.</param>
    /// <param name="stockMovementRepository">Repository sổ biến động kho — chỉ đọc để đếm <c>StockMovement.WarehouseId</c>.</param>
    /// <param name="stockCountRepository">Repository phiếu kiểm kê — chỉ đọc để đếm <c>StockCount.WarehouseId</c>.</param>
    /// <param name="stockTransferRepository">Repository phiếu chuyển kho — chỉ đọc để đếm <c>StockTransfer.FromWarehouseId</c> / <c>ToWarehouseId</c>.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public WarehouseService(
        ILogger<WarehouseService> logger,
        IWarehouseRepository repository,
        IServiceRepository serviceRepository,
        ITransactionItemRepository transactionItemRepository,
        IStockMovementRepository stockMovementRepository,
        IStockCountRepository stockCountRepository,
        IStockTransferRepository stockTransferRepository,
        IStockReceiptRepository stockReceiptRepository,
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
        _transactionItemRepository = transactionItemRepository;
        _stockMovementRepository = stockMovementRepository;
        _stockCountRepository = stockCountRepository;
        _stockTransferRepository = stockTransferRepository;
        _stockReceiptRepository = stockReceiptRepository;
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

    /// <summary>Thêm kho thường mới (Kho chính do K77 tạo — KHÔNG tạo ở đây).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi định dạng / mã dành riêng / trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: định dạng Mã, Tên (bắt buộc, độ dài — R-02-16-2) → Mã dành riêng <c>KHO_CHINH</c> (không phân biệt hoa thường, kể cả khi khách sạn CHƯA có dòng Kho chính — R-02-16-5) → trùng Mã rồi Tên TRONG khách sạn của vai trò, kể cả Ngừng sử dụng, không phân biệt hoa thường (R-02-16-3/4; <c>DuplicateValidator</c> chạy trên repository có phạm vi).
    /// <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (giá trị nào khác bị bỏ — R-02-16-1); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400). Điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-16-17, A-59).
    /// [Side-effect] Ghi <c>dbo.Warehouse</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện (R-02-16-15).
    /// </remarks>
    public async Task<APIResponse<WarehouseDTO>> Create(CreateWarehouseCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Mã / Tên rỗng hoặc quá dài → từ chối dưới đúng ô, không ghi (R-02-16-2). Đường API đã bị [Required] / [MaxLength] của lệnh chặn; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            var format = ValidateFormat<WarehouseDTO>(model.Code, model.Name);
            if (format != null)
                return format;

            // [Guard] Mã dành riêng KHO_CHINH — kho thường KHÔNG được dùng, kể cả khi khách sạn chưa có dòng Kho chính (R-02-16-5; decisions.md #6).
            if (IsMainCode(model.Code))
                return ReservedCodeResponse<WarehouseDTO>(model.Code);

            var dup = await DuplicateValidator.ValidateFields<Warehouse>(
                _repository,
                (x => x.Code, model.Code, LabelCode, null),
                (x => x.Name, model.Name, LabelName, null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-16-4). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<WarehouseDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var data = _mapper.Map<Warehouse>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-16-18). HotelId do repository gán trong AddAsync.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<WarehouseDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<WarehouseDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<WarehouseDTO>(ex); }
    }

    /// <summary>Sửa kho.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi định dạng / khoá Mã Kho chính / trùng / MAIN_WAREHOUSE_NO_DEACTIVATE / USED_BY_ACTIVE_SERVICE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (PRD §5.5 / api.yaml Edit): NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-02-16-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu ⇒ từ chối; lệch ⇒ ERR-STATE, <c>Field = ExpectedUpdatedDate</c> — A-140 C2) → định dạng (Trạng thái bắt buộc; Mã, Tên bắt buộc + độ dài) → KHO CHÍNH ĐỔI Mã (kể cả chỉ đổi hoa thường) ⇒ MAIN_WAREHOUSE_CODE_LOCKED dưới ô Mã (R-02-16-8)
    /// → kho thường đổi sang Mã dành riêng <c>KHO_CHINH</c> ⇒ như trùng Mã (R-02-16-5) → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-02-16-4) → (IsActive true → false: (a) Kho chính ⇒ MAIN_WAREHOUSE_NO_DEACTIVATE dưới ô Trạng thái; (b) kho xuất của ≥ 1 dịch vụ ĐANG Sử dụng ⇒ USED_BY_ACTIVE_SERVICE nêu ≤ 10 mã — R-02-16-8/11).
    /// Phép đếm (b) chạy TRONG giao dịch ghi mức SERIALIZABLE (đếm lại ngay trước khi ghi — PRD 9.19; A-145): khoá khoảng của phép đếm <c>Service.WarehouseId</c> giữ tới khi commit ⇒ dịch vụ được bật / trỏ vào kho chen vào giữa lúc đếm và lúc ghi phải chờ (R-02-16-11);
    /// bế tắc 1205 với lượt ghi dịch vụ ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>, không ghi gì. KHÔNG đòi cờ xác nhận khi chỉ còn tham chiếu khác — cảnh báo M4 là của giao diện (R-02-16-12) [AI-PROPOSED; NEEDS CONFIRMATION: Q2]. Bật lại (false → true) không điều kiện (R-02-16-13).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"]. <c>HotelId</c> không bao giờ đổi (lệnh không mang; <c>Update</c> của repository có phạm vi cũng bỏ cột).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-16-17) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<WarehouseDTO>> Edit(EditWarehouseCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng (PRD §5.5 bước 1): bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại" (PRD 9.11).
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            if (existing == null)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2, CatalogEditStamp): thiếu mốc ⇒ từ chối; mốc lệch (người khác đã sửa / bật-tắt hàng loạt từ lúc mở hộp) ⇒ ERR-STATE, không ghi — giao diện nạp lại.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<WarehouseDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-16-9, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<WarehouseDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            // [Guard] IsActive là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → false lặng lẽ. Che đường gọi trực tiếp dịch vụ (đường API đã bị [Required] chặn).
            if (model.IsActive is null)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditWarehouseCommand.IsActive));
            var format = ValidateFormat<WarehouseDTO>(model.Code, model.Name);
            if (format != null)
                return format;

            var newActive = model.IsActive.Value;
            var isMain = IsMainCode(existing.Code);

            // (Kho chính KHOÁ Mã — R-02-16-8 — nay là MỘT PHẦN của luật chung «Mã không đổi được sau khi tạo» ở trên (CODE_IMMUTABLE, dev 2026-12-09); Name sửa được.)

            // [Guard] Kho thường không được đổi sang Mã dành riêng KHO_CHINH — như trùng Mã, kể cả khi chưa có dòng Kho chính (R-02-16-5).
            // Hiện KHÔNG THỂ tới được nhánh này: Mã không đổi được sau khi tạo (CODE_IMMUTABLE ở trên) đã chặn mọi lệnh Sửa mang Mã khác; giữ lại làm lớp phòng thủ thứ hai (đường gọi mới / nới luật Mã).
            if (!isMain && IsMainCode(model.Code))
                return ReservedCodeResponse<WarehouseDTO>(model.Code);

            var dup = await DuplicateValidator.ValidateFields<Warehouse>(
                _repository,
                (x => x.Code, model.Code, LabelCode, model.Id),
                (x => x.Name, model.Name, LabelName, model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-16-4). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<WarehouseDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<WarehouseDTO>.StatusOk(await ToDtoAsync(existing));

            // Đếm lại + ghi trong MỘT giao dịch SERIALIZABLE (PRD 9.19, A-145 — khuôn Floor / Service): vi phạm MAIN_WAREHOUSE_NO_DEACTIVATE / USED_BY_ACTIVE_SERVICE thì trả lỗi, không ghi gì (giao dịch trống).
            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<WarehouseDTO>?>(async () =>
            {
                var guard = await CheckDeactivateGuardsAsync(existing, newActive, ct);
                if (guard != null) return guard;

                var nextStamp = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);
                _mapper.Map(model, existing);
                existing.UpdatedDate = nextStamp;
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-145, lessons #26): phép đếm dịch vụ đang dùng kho giữ khoá khoảng tới khi commit — dịch vụ Sử dụng trỏ vào kho không chen được trước khi kho Ngừng

            if (blocked != null)
                return blocked;

            return APIResponseWith<WarehouseDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (WarehouseConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch mốc (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại» — PRD 9.11).
            _logger.LogInformation("Kho {WarehouseId} đã bị đổi / xoá bởi người khác khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<WarehouseDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<WarehouseDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse(model.Id, "sửa");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<WarehouseDTO>(ex); }
    }

    /// <summary>Xoá THẬT một kho thường khi không còn bản ghi nào tham chiếu.</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; MAIN_WAREHOUSE_NO_DELETE; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Kho chính ⇒ CHẶN KỂ CẢ khi chưa có tham chiếu (R-02-16-8, R-02-16-14). Đếm lại <c>Service</c> + <c>TransactionItem</c> + <c>StockMovement</c> + <c>StockCount</c> + <c>StockTransfer</c> (hai cột kho) — MỌI trạng thái, trong khách sạn của vai trò — NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá ở mức SERIALIZABLE (A-140 C3, lessons #26);
    /// tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-02-16-14, PRD 9.10 / 9.19). Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-02-16-4). Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.19].
    /// Bế tắc 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác) ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>, không xoá (A-145). DELETE chạm 0 dòng ⇒ đọc lại: còn ⇒ ERR-STATE, mất ⇒ «Dữ liệu không tồn tại».
    /// [Side-effect] Xoá dòng <c>dbo.Warehouse</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<WarehouseDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.11).
            if (entity == null)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Kho chính KHÔNG xoá được, kể cả khi chưa có tham chiếu (R-02-16-8).
            if (IsMainCode(entity.Code))
                return APIResponseWith<WarehouseDTO>.WithMessage(false, MSG_MAIN_NO_DELETE);

            // Đếm lại + xoá trong MỘT giao dịch (PRD 9.19): còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountAllReferencesAsync([id], 0, ct)).Total(id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa kho: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (lessons #26, A-140 C3): khoá khoảng đọc của phép đếm tới khi commit — tham chiếu mới không chen được giữa lúc đếm và lúc xoá

            // [Guard] Còn bản ghi tham chiếu → chặn xoá, giữ bản ghi (R-02-16-14); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, InUseMessage(referenced));

            return _response.StatusOk<WarehouseDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (mục tiêu đã đạt — «không còn», PRD 9.11) HOẶC người khác vừa sửa (UpdatedDate là concurrency token) ⇒ hàng còn ⇒ ERR-STATE, không xoá.
            _logger.LogInformation("Kho {WarehouseId} đã bị đổi / xoá bởi người khác khi xoá.", id);
            return await _repository.AnyAsync(x => x.Id == id, CancellationToken.None)
                ? APIResponseWith<WarehouseDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage)
                : APIResponseWith<WarehouseDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse(id, "xoá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<WarehouseDTO>(ex); }
    }
}
