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
/// Dịch vụ nghiệp vụ của tầng (MOD-02 · F-02-03) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-03-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c> — A-85), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — kiểm miền Thứ tự 0..9999 (R-02-03-8; việc cắt khoảng trắng đầu / cuối của Mã, Tên đã làm ở setter của <c>CreateFloorCommand</c> / <c>EditFloorCommand</c>), khoá ngoại <c>ZoneId</c> qua <c>RequireSameHotelAsync</c> (A-84 mục 2) + khu vực phải đang Sử dụng (PARENT_INACTIVE — R-02-03-11),
/// kiểm trùng Mã THEO KHÁCH SẠN và Tên THEO (khách sạn, khu vực) không phân biệt hoa thường, kể cả Ngừng sử dụng (R-02-03-4/6/7), chặn bật lại khi khu vực cha đang Ngừng sử dụng (PARENT_INACTIVE), chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE — R-02-03-12),
/// đếm lại <c>Room.FloorId</c> TRONG cùng giao dịch xoá (IN_USE — R-02-03-14), nhật ký một dòng mỗi trường (A-67). <c>ZoneId</c> BẤT BIẾN sau khi tạo (R-02-03-2) — lệnh Sửa không mang trường này.</para>
/// Phần đọc: <c>FloorService.Read.cs</c>; thao tác hàng loạt: <c>FloorService.Batch.cs</c>; hàm dùng chung: <c>FloorService.Helpers.cs</c>. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22).
/// Phụ thuộc: <see cref="IFloorRepository"/>, <see cref="IZoneRepository"/> + <see cref="IRoomRepository"/> (CHỈ ĐỌC — kiểm khu vực cha / đếm phòng, cũng có phạm vi), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class FloorService : IFloorService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Room", "FloorId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-03-18; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-03-18; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Cận dưới của Thứ tự (CHECK <c>CK_Floor_Order</c>; R-02-03-8).</summary>
    private const int OrderMin = 0;

    /// <summary>Cận trên của Thứ tự (CHECK <c>CK_Floor_Order</c>; R-02-03-8) — cũng là trần của <c>GetNextOrder</c>.</summary>
    private const int OrderMax = 9999;

    /// <summary>Độ dài tối đa của Mã (cột <c>nvarchar(50)</c>; R-02-03-3).</summary>
    private const int CodeMaxLength = 50;

    /// <summary>Độ dài tối đa của Tên (cột <c>nvarchar(200)</c>; R-02-03-5).</summary>
    private const int NameMaxLength = 200;

    /// <summary>Số khu vực tối đa trả cho ô lọc / ô chọn Khu vực [AI-PROPOSED: trần theo <c>SearchDepartments</c> của Hotel — PRD 5.5].</summary>
    private const int MaxZoneOptions = 20;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — phòng (<c>Room.FloorId</c>, DC-12).</summary>
    private const string ReferenceTableRoom = "Room";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên tầng đã tồn tại";

    /// <summary>Câu báo Thứ tự thiếu / ngoài miền 0..9999 (R-02-03-8, ORDER_INVALID).</summary>
    private const string MSG_ORDER = "Thứ tự phải là số nguyên từ 0 đến 9999";

    /// <summary>Câu báo thiếu khu vực khi thêm (PRD 9.3 — không âm thầm khu vực 0).</summary>
    private const string MSG_ZONE_REQUIRED = "Khu vực không được để trống";

    /// <summary>Câu báo khu vực không còn (PRD 5.7 bước 2 «báo không tìm thấy khu vực») [AI-PROPOSED câu chữ].</summary>
    private const string MSG_ZONE_NOT_FOUND = "Khu vực không tồn tại";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Thứ tự rồi Mã tăng dần), không báo lỗi.</summary>
    private static readonly string[] _sortableFields = ["Id", "Order", "Code", "Name", "ZoneId", "Status", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly IFloorRepository _repository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository tầng + khu vực + phòng có phạm vi, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository tầng (có phạm vi khách sạn).</param>
    /// <param name="zoneRepository">Repository khu vực — chỉ đọc: kiểm <c>ZoneId</c> cùng khách sạn + đang Sử dụng, tên khu vực của dòng lưới, ô lọc / ô chọn Khu vực.</param>
    /// <param name="roomRepository">Repository phòng — chỉ đọc để đếm <c>Room.FloorId</c> (tổng + đang Sử dụng).</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public FloorService(
        ILogger<FloorService> logger,
        IFloorRepository repository,
        IZoneRepository zoneRepository,
        IRoomRepository roomRepository,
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
        _zoneRepository = zoneRepository;
        _roomRepository = roomRepository;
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

    /// <summary>Thêm tầng mới vào MỘT khu vực đang Sử dụng của khách sạn đang làm việc.</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi bắt buộc / độ dài / Thứ tự / khu vực / trùng Mã, Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (api.yaml Create): bắt buộc + độ dài Mã, Tên rồi Thứ tự 0..9999 (R-02-03-3/5/8; che đường gọi trực tiếp dịch vụ — đường API đã bị chặn bởi <c>[Required]</c> / <c>[Range]</c> / <c>[MaxLength]</c> ở lệnh) → <c>ZoneId</c> qua <c>RequireSameHotelAsync</c>
    /// (khu vực khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403; không tồn tại ⇒ lỗi dưới ô Khu vực — R-02-03-1, A-84 mục 2) → khu vực Ngừng sử dụng ⇒ PARENT_INACTIVE «Khu vực [Mã] đã ngừng sử dụng» dưới ô Khu vực (R-02-03-11) → trùng Mã THEO KHÁCH SẠN rồi trùng Tên THEO KHU VỰC,
    /// kể cả tầng Ngừng sử dụng, không phân biệt hoa thường (R-02-03-4/6/7; Mã qua <c>DuplicateValidator</c>, Tên pre-check riêng — GAP G6). <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (giá trị nào khác bị bỏ — R-02-03-1); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400).
    /// Điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-03-16, A-59). KHÔNG tự tăng Thứ tự khi lưu (R-02-03-9).
    /// [Side-effect] ĐỌC LẠI <c>Status</c> khu vực TRONG chính giao dịch ghi mức SERIALIZABLE (A-85 không cho <c>UpdateWhereAsync</c>; khoá đọc giữ tới khi commit — decisions #15 bản 2026-12-01, A-140 C3; chiều ngược: Zone #8 Sửa ngừng sử dụng cũng SERIALIZABLE) rồi ghi <c>dbo.Floor</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện (F-02-03).
    /// </remarks>
    public async Task<APIResponse<FloorDTO>> Create(CreateFloorCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Mã / Tên rỗng / vượt độ dài, Thứ tự thiếu / ngoài miền → từ chối dưới đúng ô, không ghi (R-02-03-3/5/8).
            var invalid = ValidateInput<FloorDTO>(model.Code, model.Name, model.Order);
            if (invalid != null)
                return invalid;
            // [Guard] Thiếu khu vực → từ chối dưới ô Khu vực (không âm thầm khu vực 0 — PRD 9.3).
            if (model.ZoneId is not > 0)
                return APIResponseWith<FloorDTO>.WithMessage(false, MSG_ZONE_REQUIRED, nameof(CreateFloorCommand.ZoneId));
            var zoneId = model.ZoneId.Value;

            // [Guard] Khoá ngoại ZoneId: khu vực khách sạn KHÁC ⇒ HotelAccessDeniedException (403); không tồn tại ⇒ HotelReferenceNotFoundException (bắt ở cuối hàm) — A-84 mục 2.
            await _zoneRepository.RequireSameHotelAsync(zoneId, ct);
            if (!(await ZoneInfosAsync([zoneId], ct)).TryGetValue(zoneId, out var zone))
                return APIResponseWith<FloorDTO>.WithMessage(false, MSG_ZONE_NOT_FOUND, nameof(CreateFloorCommand.ZoneId));
            // [Guard] Thêm tầng dưới khu vực Ngừng sử dụng → CHẶN dưới ô Khu vực (R-02-03-11, PARENT_INACTIVE).
            if (!zone.Status)
                return APIResponseWith<FloorDTO>.WithMessage(false, ParentInactiveOnCreateMessage(zone.Code), nameof(CreateFloorCommand.ZoneId));

            var duplicate = await FindDuplicateAsync(model.Code, model.Name, zoneId, excludeId: null, ct);
            // [Guard] Trùng Mã (theo khách sạn) / Tên (theo khu vực) với bản ghi bất kỳ, kể cả Ngừng sử dụng, không phân biệt hoa thường → từ chối, không ghi (R-02-03-7). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (duplicate != null)
                return APIResponseWith<FloorDTO>.WithMessage(false, duplicate.Value.Message, duplicate.Value.Field);

            var data = _mapper.Map<Floor>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-03-17). HotelId do repository gán trong AddAsync.
            // ĐỌC LẠI Status khu vực TRONG giao dịch ghi (R-02-03-11 / A-85): khu vực vừa bị ngừng giữa lúc kiểm và lúc ghi ⇒ chặn, không ghi gì.
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<FloorDTO>?>(async () =>
            {
                if (!(await ZoneInfosAsync([zoneId], ct)).TryGetValue(zoneId, out var current))
                    return APIResponseWith<FloorDTO>.WithMessage(false, MSG_ZONE_NOT_FOUND, nameof(CreateFloorCommand.ZoneId));
                if (!current.Status)
                    return APIResponseWith<FloorDTO>.WithMessage(false, ParentInactiveOnCreateMessage(current.Code), nameof(CreateFloorCommand.ZoneId));

                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data, zone.Name))
                    await _logService.AddLogAsync(data.Id, line);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (decisions #15, A-140 C3): bản đọc lại Status khu vực giữ khoá tới khi commit — Zone ngừng sử dụng chen vào giữa phải chờ, rồi bị CHILD_ACTIVE chặn vì tầng mới

            if (blocked != null)
                return blocked;

            return APIResponseWith<FloorDTO>.StatusOk(await ToDtoAsync(data, zone.Name, ct));
        }
        catch (HotelReferenceNotFoundException)
        {
            // Khu vực không tồn tại (RequireSameHotelAsync) → lỗi dưới ô Khu vực, không phải lỗi hệ thống (PRD 5.7 bước 2).
            return APIResponseWith<FloorDTO>.WithMessage(false, MSG_ZONE_NOT_FOUND, nameof(CreateFloorCommand.ZoneId));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<FloorDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi tầng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FloorDTO>(ex); }
    }

    /// <summary>Sửa tầng (Mã · Tên · Thứ tự · Trạng thái) — KHÔNG đổi khu vực.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c> / <c>ZoneId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Trạng thái / Thứ tự / trùng / PARENT_INACTIVE / CHILD_ACTIVE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (PRD §5.8 / api.yaml Edit): NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-02-03-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu / lệch ⇒ ERR-STATE, A-140 C2) → định dạng (Trạng thái bắt buộc) → bắt buộc / độ dài / miền Thứ tự (R-02-03-3/5/8) → trùng Mã (theo khách sạn) / Tên (theo khu vực HIỆN CỦA tầng) LOẠI TRỪ chính bản ghi (R-02-03-7)
    /// → (Status false → true khi khu vực cha đang Ngừng sử dụng ⇒ PARENT_INACTIVE «Hãy dùng lại khu vực [Mã] trước», dưới ô Trạng thái — R-02-03-11) → (Status true → false khi còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số phòng, dưới ô Trạng thái — R-02-03-12).
    /// Hai phép kiểm chạy TRONG giao dịch ghi (đọc lại / đếm lại ngay trước khi ghi). KHÔNG đòi cờ xác nhận khi chỉ còn phòng đã ngừng — cảnh báo M4 là của giao diện (R-02-03-13) [AI-PROPOSED; NEEDS CONFIRMATION: Q3].
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"]. <c>HotelId</c> và <c>ZoneId</c> không bao giờ đổi (lệnh không mang — R-02-03-1/2).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-03-16) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<FloorDTO>> Edit(EditFloorCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng (PRD §5.8 bước 1, api.yaml Edit): bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại".
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            if (existing == null)
                return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2): thiếu mốc / mốc lệch (người khác đã sửa, bật / tắt hàng loạt sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<FloorDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<FloorDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-03-20, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<FloorDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<FloorDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditFloorCommand.Status));
            // [Guard] Mã / Tên rỗng / vượt độ dài, Thứ tự thiếu / ngoài miền → từ chối dưới đúng ô, không ghi (R-02-03-3/5/8).
            var invalid = ValidateInput<FloorDTO>(model.Code, model.Name, model.Order);
            if (invalid != null)
                return invalid;

            var newStatus = model.Status.Value;

            var duplicate = await FindDuplicateAsync(model.Code, model.Name, existing.ZoneId, excludeId: model.Id, ct);
            // [Guard] Trùng Mã (theo khách sạn) / Tên (theo khu vực hiện của tầng) với bản ghi KHÁC (loại trừ chính nó) → từ chối, không ghi (R-02-03-7). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (duplicate != null)
                return APIResponseWith<FloorDTO>.WithMessage(false, duplicate.Value.Message, duplicate.Value.Field);

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<FloorDTO>.StatusOk(await ToDtoAsync(existing, zoneName: null, ct));

            // Kiểm lại + ghi trong MỘT giao dịch SERIALIZABLE (A-140 C3): đọc lại Status khu vực / đếm phòng đang Sử dụng giữ khoá khoảng tới khi commit ⇒ khu vực ngừng / phòng thêm chen vào giữa phải chờ;
            // vi phạm PARENT_INACTIVE / CHILD_ACTIVE thì trả lỗi, không ghi gì (giao dịch trống). Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<FloorDTO>?>(async () =>
            {
                var guard = await CheckEditGuardsAsync(existing, newStatus, ct);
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
            }, System.Data.IsolationLevel.Serializable, ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<FloorDTO>.StatusOk(await ToDtoAsync(existing, zoneName: null, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (FloorConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch ExpectedUpdatedDate (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            _logger.LogInformation("Tầng {FloorId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<FloorDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<FloorDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi tầng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FloorDTO>(ex); }
    }

    /// <summary>Xoá THẬT một tầng khi không còn phòng tham chiếu.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; ERR-STATE (Field = ExpectedUpdatedDate) khi người khác vừa sửa / bật-tắt bản ghi giữa lúc nạp và lúc xoá (A-145); hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Room.FloorId</c> (MỌI trạng thái, trong khách sạn của vai trò) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-02-03-14, DC-12). Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403).
    /// Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-02-03-7). Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.19].
    /// [Side-effect] Xoá dòng <c>dbo.Floor</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<FloorDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.NotFound);

            // Đếm lại + xoá trong MỘT giao dịch: còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = TotalOf(await _roomRepository.CountByFloorAsync([id], ct), id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa tầng: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3, lessons #26): khoá khoảng của phép đếm Room.FloorId tới khi commit — phòng chen vào giữa lúc đếm và lúc xoá phải chờ

            // [Guard] Còn phòng tham chiếu → chặn xoá, giữ bản ghi (R-02-03-14); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<FloorDTO>.WithMessage(false, InUseMessage(referenced));

            return APIResponseWith<FloorDTO>.StatusOk(await ToDtoAsync(entity, zoneName: null, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE … WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng (UpdatedDate là concurrency token): người khác vừa SỬA / bật-tắt (hàng CÒN ⇒ ERR-STATE, không xoá — giao diện nạp lại)
            // HOẶC vừa XOÁ (hàng MẤT ⇒ «Dữ liệu không tồn tại») — đọc lại để phân biệt (A-145, khuôn GuestClass / Service).
            var stillThere = await _repository.ExistsAsync(id, ct);
            _logger.LogInformation("Tầng {FloorId} đổi / mất khi xoá (người khác vừa ghi) — còn: {StillThere}.", id, stillThere);
            return stillThere ? CatalogEditStamp.StateChanged<FloorDTO>() : APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi tầng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FloorDTO>(ex); }
    }
}
