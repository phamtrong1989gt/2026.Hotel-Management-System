using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using System.Data;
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
/// Dịch vụ nghiệp vụ của khu vực (MOD-02 · F-02-02) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-02-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c>), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — kiểm miền Loại (việc cắt khoảng trắng đầu / cuối của Mã, Tên đã làm ở setter của <c>CreateZoneCommand</c> / <c>EditZoneCommand</c>), kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường (kể cả Ngừng sử dụng), chặn đổi Loại khi còn phòng (ZONE_HAS_ROOMS — R-02-02-10),
/// chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng (CHILD_ACTIVE — R-02-02-11), đếm lại tham chiếu <c>Floor.ZoneId</c> + <c>Room.ZoneId</c> TRONG cùng giao dịch xoá (IN_USE — R-02-02-14), nhật ký một dòng mỗi trường (A-67).
/// Phần đọc: <c>ZoneService.Read.cs</c>; thao tác hàng loạt: <c>ZoneService.Batch.cs</c>; hàm dùng chung: <c>ZoneService.Helpers.cs</c>. Export dùng <c>SearchPagedAsync</c>; Import đi qua <c>ZoneImportService</c> → <see cref="Create"/>.</para>
/// Phụ thuộc: <see cref="IZoneRepository"/>, <see cref="IFloorRepository"/> + <see cref="IRoomRepository"/> (CHỈ ĐỌC để đếm, cũng có phạm vi), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class ZoneService : IZoneService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Floor", "ZoneId"), new("Room", "ZoneId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-02-18; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-02-18; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — tầng (<c>Floor.ZoneId</c>, DC-12).</summary>
    private const string ReferenceTableFloor = "Floor";

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — phòng (<c>Room.ZoneId</c>, DC-12).</summary>
    private const string ReferenceTableRoom = "Room";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên khu vực đã tồn tại";

    /// <summary>Câu báo khi Loại ngoài miền 0..3 (R-02-02-7, TYPE_INVALID) — [AI đề xuất câu chữ — F-02-02].</summary>
    private const string MSG_TYPE_INVALID = "Loại khu vực không hợp lệ";

    /// <summary>Câu báo khi đổi Loại sang khác Hotel mà còn phòng (R-02-02-10, ZONE_HAS_ROOMS).</summary>
    private const string MSG_ZONE_HAS_ROOMS = "Khu vực đang có phòng, không thể đổi sang loại khác Hotel";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Code tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Type", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IZoneRepository _repository;
    private readonly IFloorRepository _floorRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository khu vực + tầng + phòng có phạm vi, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository khu vực (có phạm vi khách sạn).</param>
    /// <param name="floorRepository">Repository tầng — chỉ đọc để đếm tham chiếu <c>Floor.ZoneId</c>.</param>
    /// <param name="roomRepository">Repository phòng — chỉ đọc để đếm tham chiếu <c>Room.ZoneId</c>.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public ZoneService(
        ILogger<ZoneService> logger,
        IZoneRepository repository,
        IFloorRepository floorRepository,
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
        _floorRepository = floorRepository;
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

    /// <summary>Thêm khu vực mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi Loại ngoài miền / trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: miền Loại (<c>Enum.IsDefined</c>, R-02-02-7) → trùng Mã rồi Tên TRONG khách sạn của vai trò, kể cả Ngừng sử dụng, không phân biệt hoa thường (R-02-02-4/5/6; <c>DuplicateValidator</c> chạy trên repository có phạm vi).
    /// <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (giá trị nào khác bị bỏ — R-02-02-1); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400). Điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-02-16, A-59).
    /// Cảnh báo mềm «Loại = Khác» là bước của giao diện (R-02-02-8), máy chủ KHÔNG chặn.
    /// [Side-effect] Ghi <c>dbo.Zone</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện (F-02-02).
    /// </remarks>
    public async Task<APIResponse<ZoneDTO>> Create(CreateZoneCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Loại ngoài miền 0..3 → từ chối dưới ô Loại, không ghi (R-02-02-7). Giá trị số ngoài miền vẫn giải mã được từ JSON nên phải kiểm tường minh.
            if (!Enum.IsDefined(model.Type))
                return APIResponseWith<ZoneDTO>.WithMessage(false, MSG_TYPE_INVALID, nameof(CreateZoneCommand.Type));

            var dup = await DuplicateValidator.ValidateFields<Zone>(
                _repository,
                (x => x.Code, model.Code, "Mã khu vực", null),
                (x => x.Name, model.Name, "Tên khu vực", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-02-6). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<ZoneDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var data = _mapper.Map<Zone>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-02-17). HotelId do repository gán trong AddAsync.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<ZoneDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<ZoneDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi khu vực — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ZoneDTO>(ex); }
    }

    /// <summary>Sửa khu vực.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Loại / trùng / ZONE_HAS_ROOMS / CHILD_ACTIVE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (PRD §5.5 / api.yaml Edit): NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-02-02-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu / lệch ⇒ ERR-STATE, A-140 C2) → định dạng (bắt buộc Loại / Trạng thái) → miền Loại (<c>Enum.IsDefined</c>, R-02-02-7) → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-02-02-6)
    /// → (Loại ĐỔI sang khác Hotel khi còn phòng, MỌI trạng thái ⇒ ZONE_HAS_ROOMS dưới ô Loại — R-02-02-10) → (Status true → false khi còn tầng / phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số tầng + số phòng, dưới ô Trạng thái — R-02-02-11).
    /// Hai phép đếm chạy TRONG giao dịch ghi (đếm lại ngay trước khi ghi — PRD 9.20). KHÔNG đòi cờ xác nhận khi chỉ còn tham chiếu đã ngừng — cảnh báo M4 là của giao diện (R-02-02-13) [AI-PROPOSED; NEEDS CONFIRMATION: Q3].
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"]. <c>HotelId</c> không bao giờ đổi (lệnh không mang; <c>Update</c> của repository có phạm vi cũng bỏ cột).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-02-16) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<ZoneDTO>> Edit(EditZoneCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng (PRD §5.5 bước 1, api.yaml Edit): bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại" (PRD 9.10).
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            if (existing == null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2): thiếu mốc / mốc lệch (người khác đã sửa, bật / tắt hàng loạt sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<ZoneDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-02-20, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<ZoneDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            // [Guard] Status / Type là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditZoneCommand.Status));
            if (model.Type is null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, "Loại khu vực không được để trống", nameof(EditZoneCommand.Type));
            // [Guard] Loại ngoài miền 0..3 → từ chối dưới ô Loại (R-02-02-7).
            if (!Enum.IsDefined(model.Type.Value))
                return APIResponseWith<ZoneDTO>.WithMessage(false, MSG_TYPE_INVALID, nameof(EditZoneCommand.Type));

            var newType = model.Type.Value;
            var newStatus = model.Status.Value;

            var dup = await DuplicateValidator.ValidateFields<Zone>(
                _repository,
                (x => x.Code, model.Code, "Mã khu vực", model.Id),
                (x => x.Name, model.Name, "Tên khu vực", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-02-6). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<ZoneDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<ZoneDTO>.StatusOk(await ToDtoAsync(existing));

            // Đếm lại + ghi trong MỘT giao dịch SERIALIZABLE (PRD 9.20, A-140 C3): khoá khoảng đọc của phép đếm tầng / phòng tới khi commit ⇒ tầng / phòng thêm chen vào giữa lúc đếm và lúc ghi phải chờ;
            // vi phạm ZONE_HAS_ROOMS / CHILD_ACTIVE thì trả lỗi, không ghi gì (giao dịch trống). Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<ZoneDTO>?>(async () =>
            {
                var guard = await CheckEditGuardsAsync(existing, newType, newStatus, ct);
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
            }, IsolationLevel.Serializable, ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<ZoneDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (ZoneConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch ExpectedUpdatedDate (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            _logger.LogInformation("Khu vực {ZoneId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<ZoneDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<ZoneDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi khu vực — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ZoneDTO>(ex); }
    }

    /// <summary>Xoá THẬT một khu vực khi không còn tầng / phòng tham chiếu.</summary>
    /// <param name="id">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; ERR-STATE khi bản ghi bị sửa chen giữa lúc nạp và lúc xoá (A-145); hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Floor.ZoneId</c> + <c>Room.ZoneId</c> (MỌI trạng thái, trong khách sạn của vai trò) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-02-02-14, PRD 9.9 / 9.20).
    /// Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-02-02-5). Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.20].
    /// [Side-effect] Xoá dòng <c>dbo.Zone</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<ZoneDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.10).
            if (entity == null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.NotFound);

            // Đếm lại + xoá trong MỘT giao dịch (PRD 9.20): còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa khu vực: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3, lessons #26): khoá khoảng của phép đếm Floor.ZoneId / Room.ZoneId tới khi commit — tầng / phòng chen vào giữa lúc đếm và lúc xoá phải chờ

            // [Guard] Còn tầng / phòng tham chiếu → chặn xoá, giữ bản ghi (R-02-02-14); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<ZoneDTO>.WithMessage(false, InUseMessage(referenced));

            return _response.StatusOk<ZoneDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: hàng bị xoá (PRD 9.10) HOẶC bị người khác sửa / bật-tắt chen (UpdatedDate là concurrency token — A-140 C2) — đọc lại để phân biệt (A-145):
            // còn ⇒ ERR-STATE (giao diện nạp lại rồi người dùng quyết lại), mất ⇒ «Dữ liệu không tồn tại».
            _logger.LogInformation("Khu vực {ZoneId} đã đổi / không còn khi xoá (người khác ghi chen) — đọc lại để phân biệt.", id);
            return await StaleOrGoneAsync(id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi khu vực — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ZoneDTO>(ex); }
    }
}
