using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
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

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của phòng (MOD-02 · F-02-05) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-05-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c> — A-85), KHÔNG cache danh mục (A-84 mục 4); ba khoá ngoại <c>ZoneId</c> / <c>FloorId</c> / <c>RoomTypeId</c> kiểm bằng <c>RequireSameHotelAsync</c> (A-84 mục 2).
/// <para>Phần ghi (tệp này): Create / Edit / Delete. Khu vực · Tầng · Loại phòng ĐỔI ĐƯỢC khi sửa (R-02-05-5/9); đổi loại hoặc tắt Trạng thái chạy GATE-08 (<see cref="IRoomChangeGate"/>) trong giao dịch ghi — Chặn ⇒ không ghi, Cảnh báo ⇒ chỉ ghi khi <c>ConfirmWarnings</c> (R-02-05-10/11);
/// bật lại cần khu vực / tầng / loại phòng đang Sử dụng, đọc lại trong giao dịch (R-02-05-12); ô Mã khoá khi DC-12 &gt; 0 (R-02-05-13); xoá thật chỉ khi DC-12 = 0, xoá cùng các dòng RoomConnection / RoomAdvancedNote (R-02-05-14); EV-31 qua <see cref="IEventPublisher"/> (R-02-05-16/17/18); nhật ký một dòng mỗi trường (A-67).</para>
/// Phần đọc: <c>RoomService.Read.cs</c>; hàng loạt: <c>RoomService.Batch.cs</c>; tạo theo dải: <c>RoomService.Range.cs</c>; cổng + hàm dùng chung: <c>RoomService.Gate.cs</c> / <c>RoomService.Helpers.cs</c>. Xuất Excel: <see cref="IExportRowsEnricher{TDTO}"/> (lessons #11).
/// </summary>
public partial class RoomService : IRoomService, IExportRowsEnricher<RoomDTO>
{
    /// <summary>Cỡ trang mặc định khi client không gửi — R-02-05-19 (model.yaml <c>listStandard.pageSize.default</c>).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — R-02-05-19.</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số phòng một lô hàng loạt = cỡ trang tối đa (chỉ chọn trong trang hiện tại; model.yaml <c>batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Cận dưới của Thứ tự (CHECK <c>CK_Room_Order</c>; R-02-05-8).</summary>
    private const int OrderMin = 0;

    /// <summary>Cận trên của Thứ tự (CHECK <c>CK_Room_Order</c>; R-02-05-8).</summary>
    private const int OrderMax = 9999;

    /// <summary>Độ dài tối đa của Mã (cột <c>nvarchar(50)</c>; R-02-05-2).</summary>
    private const int CodeMaxLength = 50;

    /// <summary>Số mục tối đa của ô chọn Khu vực / Tầng / Loại phòng / Ghi chú [AI-PROPOSED: theo <c>SearchZones</c> của Floor].</summary>
    private const int MaxOptions = 20;

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã và chỉ mục duy nhất <c>UX_Room_HotelId_Code</c> chặn.</summary>
    private const string MSG_DUPLICATE = "Mã đã tồn tại";

    /// <summary>Câu báo Thứ tự thiếu / ngoài miền 0..9999 (R-02-05-8).</summary>
    private const string MSG_ORDER = "Thứ tự phải là số nguyên từ 0 đến 9999";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Thứ tự rồi Mã).</summary>
    private static readonly string[] _sortableFields = ["Id", "Order", "Code", "ZoneId", "FloorId", "RoomTypeId", "Status", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly IRoomRepository _repository;
    private readonly IZoneRepository _zoneRepository;
    private readonly IFloorRepository _floorRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IAdvancedNoteRepository _advancedNoteRepository;
    private readonly IRoomAdvancedNoteRepository _roomNoteRepository;
    private readonly IRoomConnectionRepository _connectionRepository;
    private readonly IRoomReferenceCounter _referenceCounter;
    private readonly IRoomChangeGate _gate;
    private readonly IRoomStockLock _stockLock;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc (repository phòng + khu vực / tầng / loại phòng có phạm vi, ghi chú, hai bảng nối, bộ đếm DC-12, cổng GATE-08, phát sự kiện, nhật ký, ánh xạ, người dùng, giao dịch, hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository phòng (có phạm vi khách sạn).</param>
    /// <param name="zoneRepository">Repository khu vực — chỉ đọc (kiểm khoá ngoại, ô chọn, tên).</param>
    /// <param name="floorRepository">Repository tầng — chỉ đọc (kiểm khoá ngoại, ô chọn, tên).</param>
    /// <param name="roomTypeRepository">Repository loại phòng — chỉ đọc (kiểm khoá ngoại, ô chọn, tên).</param>
    /// <param name="advancedNoteRepository">Repository ghi chú nâng cao (danh mục theo khách sạn, có phạm vi — A-97) — chỉ đọc (gán hàng loạt).</param>
    /// <param name="roomNoteRepository">Repository bảng nối phòng — ghi chú (gán hàng loạt; xoá cùng phòng).</param>
    /// <param name="connectionRepository">Repository bảng nối phòng thông nhau (xoá cùng phòng).</param>
    /// <param name="referenceCounter">Bộ đếm tham chiếu DC-12.</param>
    /// <param name="gate">Cổng GATE-08.</param>
    /// <param name="stockLock">Khoá chung của lệnh làm giảm phòng bán (khoá tồn của khách sạn + khoá độc quyền hàng phòng) — lấy trong giao dịch TRƯỚC khi chạy cổng (R-02-05-10, R-02-05-37).</param>
    /// <param name="events">Bộ phát sự kiện EV-31.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public RoomService(
        ILogger<RoomService> logger,
        IRoomRepository repository,
        IZoneRepository zoneRepository,
        IFloorRepository floorRepository,
        IRoomTypeRepository roomTypeRepository,
        IAdvancedNoteRepository advancedNoteRepository,
        IRoomAdvancedNoteRepository roomNoteRepository,
        IRoomConnectionRepository connectionRepository,
        IRoomReferenceCounter referenceCounter,
        IRoomChangeGate gate,
        IRoomStockLock stockLock,
        IEventPublisher events,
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
        _floorRepository = floorRepository;
        _roomTypeRepository = roomTypeRepository;
        _advancedNoteRepository = advancedNoteRepository;
        _roomNoteRepository = roomNoteRepository;
        _connectionRepository = connectionRepository;
        _referenceCounter = referenceCounter;
        _gate = gate;
        _stockLock = stockLock;
        _events = events;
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

    /// <summary>Thêm phòng mới vào MỘT tầng đang Sử dụng của khách sạn đang làm việc.</summary>
    /// <param name="model">Dữ liệu thêm (Mã đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi bắt buộc / độ dài / Thứ tự / khoá ngoại / trùng Mã.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: bắt buộc + độ dài Mã, miền Thứ tự (R-02-05-2/8; che đường gọi trực tiếp dịch vụ) → ba khoá ngoại qua <c>RequireSameHotelAsync</c> (khác khách sạn ⇒ 403; không tồn tại ⇒ lỗi dưới đúng ô — R-02-05-1/5) → khu vực loại <c>Hotel</c> + tầng thuộc khu vực
    /// + ba cha đang Sử dụng (R-02-05-5) → trùng Mã THEO KHÁCH SẠN, không phân biệt hoa thường, kể cả phòng Ngừng sử dụng (R-02-05-3/4; <c>DuplicateValidator</c>). <c>HousekeepingStatus</c> = <c>Dirty</c>, ba cột buồng phòng còn lại để trống (R-02-05-7). <c>HotelId</c> do repository gán từ ngữ cảnh.
    /// [Side-effect] Ghi <c>dbo.Room</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) + EV-31 <c>THEM_PHONG</c> TRONG CÙNG giao dịch (R-02-05-16); đọc lại trạng thái cha trong giao dịch ghi (R-02-05-12).
    /// </remarks>
    public async Task<APIResponse<RoomDTO>> Create(CreateRoomCommand model, CancellationToken ct = default)
    {
        try
        {
            var invalid = ValidateInput<RoomDTO>(model.Code, model.Order);
            if (invalid != null)
                return invalid;
            var missing = RequireForeignKeys<RoomDTO>(model.ZoneId, model.FloorId, model.RoomTypeId);
            if (missing != null)
                return missing;

            var (error, parents) = await LoadParentsAsync<RoomDTO>(model.ZoneId!.Value, model.FloorId!.Value, model.RoomTypeId!.Value, ct);
            if (error != null)
                return error;
            var inactive = CheckParentsActive<RoomDTO>(parents!, zone: true, floor: true, roomType: true, reenable: false);
            if (inactive != null)
                return inactive;

            var duplicate = await FindDuplicateCodeAsync(model.Code, excludeId: null, ct);
            if (duplicate != null)
                return APIResponseWith<RoomDTO>.WithMessage(false, duplicate.Value.Message, duplicate.Value.Field);

            var data = new Room
            {
                ZoneId = model.ZoneId.Value,
                FloorId = model.FloorId.Value,
                RoomTypeId = model.RoomTypeId.Value,
                Code = model.Code,
                Order = model.Order!.Value,
                Status = true,   // phòng mới LUÔN Sử dụng (R-02-05-7, decisions #29): lệnh Thêm không nhận Status
                HousekeepingStatus = EHousekeepingStatus.Dirty,
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };

            // Bản ghi + dòng nhật ký + sự kiện = nhiều commit → bọc MỘT giao dịch (luật L1). ĐỌC LẠI trạng thái cha TRONG giao dịch ghi (R-02-05-12, A-85) và giao dịch SERIALIZABLE (decisions #28, lessons #26):
            // lượt đọc giữ khoá tới khi commit — Zone / Floor / RoomType ngừng sử dụng chen vào giữa phải chờ rồi thấy phòng mới, hoặc bị chọn làm nạn nhân deadlock ⇒ ConcurrentWrite.
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<RoomDTO>?>(async () =>
            {
                var (reError, current) = await LoadParentsAsync<RoomDTO>(data.ZoneId, data.FloorId, data.RoomTypeId, ct);
                if (reError != null)
                    return reError;
                var stillInactive = CheckParentsActive<RoomDTO>(current!, zone: true, floor: true, roomType: true, reenable: false);
                if (stillInactive != null)
                    return stillInactive;

                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data, parents!))
                    await _logService.AddLogAsync(data.Id, line);
                await PublishAsync(data, RoomChangedEvent.Added, oldRoomTypeId: null, oldCode: null, ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(data, parents, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomCommand.Code));
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse<RoomDTO>("thêm");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>Sửa phòng (Khu vực · Tầng · Loại phòng · Mã · Thứ tự · Trạng thái).</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c> / cột buồng phòng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Trạng thái / Thứ tự / khoá ngoại / trùng / CODE_IMMUTABLE / GATE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: NOT_FOUND (phòng khách sạn khác ⇒ 403) → định dạng (Trạng thái bắt buộc) → bắt buộc / miền (R-02-05-2/8) → ba khoá ngoại (cùng khách sạn; tầng thuộc khu vực; cha ĐỔI phải loại Hotel + đang Sử dụng — R-02-05-5/9) → trùng Mã loại trừ chính nó (R-02-05-4)
    /// → TRONG giao dịch ghi: khi đổi loại / tắt Trạng thái, ĐẦU giao dịch lấy khoá tồn của khách sạn + khoá độc quyền hàng <c>Room</c> (<see cref="IRoomStockLock"/>, cùng thứ tự với Đặt phòng; chờ quá hạn ⇒ <c>ERR-BUSY</c>, giao dịch bị CSDL huỷ ⇒ «ghi cùng lúc»; không đổi loại / không tắt ⇒ KHÔNG khoá),
    /// bật lại cần cha đang Sử dụng (R-02-05-12), rồi GATE-08 khi đổi loại / tắt Trạng thái — kiểm cả TỒN THEO LOẠI PHÒNG (Chặn ⇒ không ghi; Cảnh báo mà thiếu <c>ConfirmWarnings</c> ⇒ không ghi — R-02-05-10/11).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký / sự kiện. Đổi Khu vực / Tầng / Thứ tự KHÔNG qua cổng (Mã không đổi được — CODE_IMMUTABLE, R-02-05-13) và KHÔNG phát EV-31 (R-02-05-9/18). Ba cột buồng phòng KHÔNG bao giờ ghi (R-02-05-7).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-05-44) + MỘT dòng <c>adm.Log</c> «trường: cũ → mới» mỗi trường đổi + EV-31 theo thứ tự <c>DOI_LOAI_PHONG</c> rồi <c>NGUNG_SU_DUNG</c> / <c>SU_DUNG_LAI</c> (R-02-05-17) cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<RoomDTO>> Edit(EditRoomCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (existing == null)
                return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2, review Room 2026-12-02): thiếu mốc / mốc lệch (người khác đã sửa, ngừng sử dụng hàng loạt sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<RoomDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<RoomDTO>();

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-05-13, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<RoomDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            if (model.Status is null)
                return APIResponseWith<RoomDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditRoomCommand.Status));
            var invalid = ValidateInput<RoomDTO>(model.Code, model.Order);
            if (invalid != null)
                return invalid;
            var missing = RequireForeignKeys<RoomDTO>(model.ZoneId, model.FloorId, model.RoomTypeId);
            if (missing != null)
                return missing;

            var zoneId = model.ZoneId!.Value;
            var floorId = model.FloorId!.Value;
            var roomTypeId = model.RoomTypeId!.Value;
            var newStatus = model.Status.Value;
            var typeChanged = roomTypeId != existing.RoomTypeId;

            var (error, parents) = await LoadParentsAsync<RoomDTO>(zoneId, floorId, roomTypeId, ct);
            if (error != null)
                return error;
            // Cha chỉ bị buộc «đang Sử dụng» khi người dùng ĐỔI sang nó (R-02-05-5); cha không đổi mà đã ngừng thì chỉ chặn lúc BẬT LẠI phòng (R-02-05-12, trong giao dịch).
            var inactive = CheckParentsActive<RoomDTO>(parents!, zone: zoneId != existing.ZoneId, floor: floorId != existing.FloorId, roomType: typeChanged, reenable: false);
            if (inactive != null)
                return inactive;

            var duplicate = await FindDuplicateCodeAsync(model.Code, excludeId: model.Id, ct);
            if (duplicate != null)
                return APIResponseWith<RoomDTO>.WithMessage(false, duplicate.Value.Message, duplicate.Value.Field);

            var oldParents = zoneId == existing.ZoneId && floorId == existing.FloorId && !typeChanged
                ? parents!
                : await LoadParentNamesAsync(existing.ZoneId, existing.FloorId, existing.RoomTypeId, ct);
            var changeLines = BuildChangeLines(existing, model, oldParents, parents!);
            if (changeLines.Count == 0)
                return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(existing, parents, ct));

            var wasActive = existing.Status;
            var oldRoomTypeId = existing.RoomTypeId;
            var deactivating = wasActive && !newStatus;
            var reactivating = !wasActive && newStatus;
            var zoneChanged = zoneId != existing.ZoneId;
            var floorChanged = floorId != existing.FloorId;

            // SERIALIZABLE (decisions #28, lessons #26): bản đọc lại Status cha + ghi cùng MỘT giao dịch giữ khoá — Zone / Floor / RoomType ngừng sử dụng hoặc tham chiếu mới chen vào phải chờ (hoặc deadlock ⇒ ConcurrentWrite).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<RoomDTO>?>(async () =>
            {
                // R-02-05-10 / R-02-06-12 (đề bài «tồn phòng» 2026-12-26): đổi loại / ngừng sử dụng làm GIẢM phòng bán ⇒ lấy khoá tồn của khách sạn + khoá độc quyền hàng phòng TRƯỚC khi đọc để kiểm (cùng khoá, cùng thứ tự với lệnh tạo đơn / xếp phòng).
                // Không đổi loại / không tắt (chỉ đổi Thứ tự, Khu vực, Tầng, bật lại) ⇒ KHÔNG khoá — không làm giảm phòng bán.
                if (typeChanged || deactivating)
                    await _stockLock.LockAsync([existing.Id], ct);

                if (reactivating || zoneChanged || floorChanged || typeChanged)
                {
                    // R-02-05-5/12: đọc lại cha TRONG giao dịch ghi — cha ĐỔI sang phải loại Hotel + đang Sử dụng; bật lại chỉ khi khu vực, tầng, loại phòng đều đang Sử dụng.
                    var (reError, current) = await LoadParentsAsync<RoomDTO>(zoneId, floorId, roomTypeId, ct);
                    if (reError != null)
                        return reError;
                    var changedInactive = CheckParentsActive<RoomDTO>(current!, zone: zoneChanged, floor: floorChanged, roomType: typeChanged, reenable: false);
                    if (changedInactive != null)
                        return changedInactive;
                    if (reactivating)
                    {
                        var parentInactive = CheckParentsActive<RoomDTO>(current!, zone: true, floor: true, roomType: true, reenable: true);
                        if (parentInactive != null)
                            return parentInactive;
                    }
                }

                var gateError = await CheckEditGateAsync(existing.Id, typeChanged, deactivating, model.ConfirmWarnings == true, ct);
                if (gateError != null)
                    return gateError;

                existing.ZoneId = zoneId;
                existing.FloorId = floorId;
                existing.RoomTypeId = roomTypeId;
                existing.Code = model.Code;
                existing.Order = model.Order!.Value;
                existing.Status = newStatus;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn TĂNG dù đồng hồ lùi (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);

                if (typeChanged)
                    await PublishAsync(existing, RoomChangedEvent.RoomTypeChanged, oldRoomTypeId, oldCode: null, ct);
                if (deactivating)
                    await PublishAsync(existing, RoomChangedEvent.Deactivated, oldRoomTypeId: null, oldCode: null, ct);
                else if (reactivating)
                    await PublishAsync(existing, RoomChangedEvent.Reactivated, oldRoomTypeId: null, oldCode: null, ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(existing, parents, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (RoomConfiguration): UPDATE chạm 0 dòng = người khác đã sửa / ngừng sử dụng hàng loạt / xoá giữa lúc nạp và lúc lưu (A-140 C2, review Room 2026-12-02):
            // hàng CÒN ⇒ ERR-STATE (giao diện nạp lại); hàng MẤT ⇒ «Dữ liệu không tồn tại».
            if (await RoomStillExistsAsync(model.Id, ct))
            {
                _logger.LogInformation("Phòng {RoomId} đã đổi khi lưu — trả ERR-STATE.", model.Id);
                return CatalogEditStamp.StateChanged<RoomDTO>();
            }

            _logger.LogInformation("Phòng {RoomId} không còn khi lưu (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomDTO>.WithMessage(false, MSG_DUPLICATE, nameof(EditRoomCommand.Code));
        }
        catch (ReservationLockTimeoutException)
        {
            return BusyResponse<RoomDTO>("sửa");
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse<RoomDTO>("sửa");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>Xoá THẬT một phòng khi DC-12 đếm bằng 0.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Phòng ĐANG Sử dụng: ĐẦU giao dịch lấy khoá tồn của khách sạn + khoá độc quyền hàng <c>Room</c> (<see cref="IRoomStockLock"/>; chờ quá hạn ⇒ <c>ERR-BUSY</c>, giao dịch bị CSDL huỷ ⇒ «ghi cùng lúc»); phòng đã Ngừng sử dụng ⇒ không khoá, không cổng.
    /// Đếm lại tám bảng tham chiếu (phòng-đơn, dòng giá, lịch sử đổi phòng ở CẢ HAI cột, khai báo lưu trú, khoá phòng, giao dịch, khiếu nại, dòng lô cập nhật buồng phòng — R-02-05-14) NGAY TRƯỚC khi xoá, trong cùng giao dịch; tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE);
    /// = 0 và phòng đang Sử dụng ⇒ chạy GATE-08 (<c>Deactivate</c>) kiểm TỒN THEO LOẠI PHÒNG: Chặn / cổng hỏng ⇒ không xoá, giữ bản ghi, trả câu của cổng (R-02-05-10, R-02-05-14).
    /// Hai bảng nối RoomConnection (cả hai chiều) / RoomAdvancedNote KHÔNG tính vào đếm và bị xoá CÙNG phòng. Phòng khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Không xoá mềm; Mã được dùng lại sau khi xoá thật (R-02-05-4).
    /// [Side-effect] Xoá dòng <c>dbo.Room</c> + các dòng nối + MỘT dòng <c>adm.Log</c> cùng giao dịch; EV-31 <c>XOA_PHONG</c> CHỈ khi phòng đang Sử dụng (phòng đã Ngừng sử dụng đã phát <c>NGUNG_SU_DUNG</c> — R-02-05-18).
    /// </remarks>
    public async Task<APIResponse<RoomDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            if (entity == null)
                return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);

            var wasActive = entity.Status;
            var roomTypeId = entity.RoomTypeId;
            var code = entity.Code;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<RoomDTO>?>(async () =>
            {
                // R-02-05-14 (đề bài «tồn phòng» 2026-12-26): xoá phòng ĐANG Sử dụng làm GIẢM phòng bán ⇒ khoá tồn + khoá độc quyền hàng phòng ĐẦU giao dịch. Phòng đã Ngừng không còn trong số phòng bán ⇒ không khoá, không cổng.
                if (wasActive)
                    await _stockLock.LockAsync([id], ct);

                var total = (await _referenceCounter.CountAsync([id], ct)).Total(id);
                if (total > 0)
                    return APIResponseWith<RoomDTO>.WithMessage(false, InUseMessage(total));

                if (wasActive)
                {
                    // Đếm tham chiếu = 0 ⇒ phòng chưa từng có phòng-đơn; cổng chỉ còn kiểm TỒN THEO LOẠI (cùng câu báo với ngừng sử dụng — R-02-05-10): Chặn / cổng hỏng ⇒ KHÔNG xoá, giữ bản ghi.
                    var verdict = (await RunGateAsync([id], ERoomChangeKind.Deactivate, ct)).For(id);
                    if (verdict.Verdict == ERoomGateVerdict.Blocked)
                        return APIResponseWith<RoomDTO>.WithMessage(false, string.IsNullOrWhiteSpace(verdict.Message) ? MSG_GATE_BLOCKED : verdict.Message);
                }

                foreach (var connection in await _connectionRepository.SearchAsync(false, x => x.RoomId == id || x.ConnectedRoomId == id, cancellationToken: ct))
                    _connectionRepository.Delete(connection);
                foreach (var note in await _roomNoteRepository.SearchAsync(false, x => x.RoomId == id, cancellationToken: ct))
                    _roomNoteRepository.Delete(note);

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa phòng: mã {ChangeLogText.Quote(code)}");
                await _repository.SaveChangesAsync(ct);
                if (wasActive)
                    await PublishAsync(entity, RoomChangedEvent.Deleted, oldRoomTypeId: null, oldCode: code, ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (lessons #26, review Room 2026-12-02): khoá khoảng của 8 phép đếm tới khi commit — tham chiếu chen vào giữa lúc đếm và lúc xoá phải chờ; phép đếm BatchOperationItem chỉ khoá khoảng HẸP khi đã có chỉ mục IX_BatchOperationItem_TargetId (chưa có ⇒ quét + khoá cả bảng lô, chặn ghi lô mọi loại) — chạy script 2026-12-09 TRƯỚC khi triển khai

            if (blocked != null)
                return blocked;

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(entity, parents: null, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (⇒ «không còn» — mục tiêu đã đạt) HOẶC người khác vừa sửa nó (UpdatedDate là concurrency token ⇒ hàng còn ⇒ ERR-STATE, giao diện nạp lại rồi xoá lại).
            if (await RoomStillExistsAsync(id, ct))
                return CatalogEditStamp.StateChanged<RoomDTO>();
            _logger.LogInformation("Phòng {RoomId} không còn khi xoá (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id);
            return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (ReservationLockTimeoutException)
        {
            return BusyResponse<RoomDTO>("xoá");
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            return DeadlockResponse<RoomDTO>("xoá");
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>Hàm làm gì: có phải nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng — A-140 C3) không; huỷ yêu cầu KHÔNG tính. Trả về: true khi là deadlock.</summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    /// <returns>true khi là bế tắc.</returns>
    private static bool IsDeadlockVictim(Exception ex) => ex is not OperationCanceledException && (ex is ReservationTransactionAbortedException || SqlConcurrencyErrors.IsDeadlock(ex));   // giao dịch đã bị CSDL huỷ khi lấy khoá hàng ⇒ xử như bế tắc (đề bài «tồn phòng» 2026-12-26)

    /// <summary>Hàm làm gì: phản hồi «hệ thống bận» khi chờ khoá tồn / khoá hàng phòng quá hạn (Đóng ngày hoặc lệnh khác đang giữ) — không ghi gì (giao dịch đã huỷ), báo <c>ERR-BUSY</c> «thử lại sau ít phút». Tham số: <paramref name="action"/> — chữ thao tác cho log. Tác dụng phụ: ghi log mức Information.</summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="action">Chữ thao tác (sửa / xoá).</param>
    /// <returns>Phản hồi lỗi ERR-BUSY.</returns>
    private APIResponse<T> BusyResponse<T>(string action)
    {
        _logger.LogInformation("Chờ khoá tồn phòng quá hạn khi {Action} phòng — giao dịch đã huỷ, báo ERR-BUSY.", action);
        return APIResponseWith<T>.WithMessage(false, ReservationRules.MsgBusy);
    }

    /// <summary>Hàm làm gì: phản hồi «thử lại» cho nạn nhân deadlock — SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo <c>ConcurrentWrite</c>, không phải lỗi hệ thống. Tham số: <paramref name="action"/> — chữ thao tác cho log. Tác dụng phụ: ghi log mức Information.</summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="action">Chữ thao tác (thêm / sửa / xoá).</param>
    /// <returns>Phản hồi lỗi ConcurrentWrite.</returns>
    private APIResponse<T> DeadlockResponse<T>(string action)
    {
        _logger.LogInformation("Deadlock khi {Action} phòng — giao dịch đã huỷ, báo người dùng thử lại.", action);
        return APIResponseWith<T>.WithMessage(false, ResponseMessages.ConcurrentWrite);
    }

    /// <summary>Hàm làm gì: phòng còn tồn tại (trong khách sạn của vai trò) không — phân biệt «người khác đã sửa» (ERR-STATE) với «đã bị xoá» (NotFound) khi lượt ghi chạm 0 dòng. Lỗi khi kiểm ⇒ coi là còn (ERR-STATE, nạp lại sẽ nói rõ). Trả về: true khi còn.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>true khi còn.</returns>
    private async Task<bool> RoomStillExistsAsync(int id, CancellationToken ct)
    {
        try { return (await _repository.SearchAsync(x => x.Id == id, select: x => x.Id, cancellationToken: ct)).Count > 0; }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không kiểm được phòng {RoomId} còn hay không sau lỗi đồng thời — coi là còn.", id);
            return true;
        }
    }
}
