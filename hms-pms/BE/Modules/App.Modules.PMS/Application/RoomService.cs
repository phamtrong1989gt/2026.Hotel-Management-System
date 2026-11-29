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
                Status = model.Status,
                HousekeepingStatus = EHousekeepingStatus.Dirty,
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };

            // Bản ghi + dòng nhật ký + sự kiện = nhiều commit → bọc MỘT giao dịch (luật L1). ĐỌC LẠI trạng thái cha TRONG giao dịch ghi (R-02-05-12, A-85).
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
            }, cancellationToken: ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(data, parents, withReferences: false, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomCommand.Code));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>Sửa phòng (Khu vực · Tầng · Loại phòng · Mã · Thứ tự · Trạng thái).</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c> / cột buồng phòng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Trạng thái / Thứ tự / khoá ngoại / trùng / CODE_LOCKED / GATE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: NOT_FOUND (phòng khách sạn khác ⇒ 403) → định dạng (Trạng thái bắt buộc) → bắt buộc / miền (R-02-05-2/8) → ba khoá ngoại (cùng khách sạn; tầng thuộc khu vực; cha ĐỔI phải loại Hotel + đang Sử dụng — R-02-05-5/9) → trùng Mã loại trừ chính nó (R-02-05-4)
    /// → Mã đổi mà DC-12 &gt; 0 ⇒ CODE_LOCKED «Không thể đổi vì đã có N bản ghi khác sử dụng» (R-02-05-13) → TRONG giao dịch ghi: bật lại cần cha đang Sử dụng (R-02-05-12), rồi GATE-08 khi đổi loại / tắt Trạng thái (Chặn ⇒ không ghi; Cảnh báo mà thiếu <c>ConfirmWarnings</c> ⇒ không ghi — R-02-05-10/11).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký / sự kiện. Đổi Khu vực / Tầng / Mã / Thứ tự KHÔNG qua cổng và KHÔNG phát EV-31 (R-02-05-9/18). Ba cột buồng phòng KHÔNG bao giờ ghi (R-02-05-7).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-05-44) + MỘT dòng <c>adm.Log</c> «trường: cũ → mới» mỗi trường đổi + EV-31 theo thứ tự <c>DOI_LOAI_PHONG</c> rồi <c>NGUNG_SU_DUNG</c> / <c>SU_DUNG_LAI</c> (R-02-05-17) cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<RoomDTO>> Edit(EditRoomCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (existing == null)
                return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);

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

            if (!string.Equals(existing.Code, model.Code, StringComparison.Ordinal))
            {
                var references = (await _referenceCounter.CountAsync([existing.Id], ct)).Total(existing.Id);
                if (references > 0)
                    return APIResponseWith<RoomDTO>.WithMessage(false, CodeLockedMessage(references), nameof(EditRoomCommand.Code));
            }

            var oldParents = zoneId == existing.ZoneId && floorId == existing.FloorId && !typeChanged
                ? parents!
                : await LoadParentNamesAsync(existing.ZoneId, existing.FloorId, existing.RoomTypeId, ct);
            var changeLines = BuildChangeLines(existing, model, oldParents, parents!);
            if (changeLines.Count == 0)
                return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(existing, parents, withReferences: false, ct));

            var wasActive = existing.Status;
            var oldRoomTypeId = existing.RoomTypeId;
            var deactivating = wasActive && !newStatus;
            var reactivating = !wasActive && newStatus;

            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<RoomDTO>?>(async () =>
            {
                if (reactivating)
                {
                    // R-02-05-12: đọc lại Status của cha TRONG giao dịch ghi; bật lại chỉ khi khu vực, tầng, loại phòng đang Sử dụng.
                    var (reError, current) = await LoadParentsAsync<RoomDTO>(zoneId, floorId, roomTypeId, ct);
                    if (reError != null)
                        return reError;
                    var parentInactive = CheckParentsActive<RoomDTO>(current!, zone: true, floor: true, roomType: true, reenable: true);
                    if (parentInactive != null)
                        return parentInactive;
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
                existing.UpdatedDate = AppClock.Now;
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
            }, cancellationToken: ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(existing, parents, withReferences: false, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ EF ném lỗi đồng thời — với bảng này nghĩa là «không còn».
            _logger.LogInformation("Phòng {RoomId} không còn khi lưu (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomDTO>.WithMessage(false, MSG_DUPLICATE, nameof(EditRoomCommand.Code));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>Xoá THẬT một phòng khi DC-12 đếm bằng 0.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại bảy bảng tham chiếu (phòng-đơn, dòng giá, lịch sử đổi phòng ở CẢ HAI cột, khai báo lưu trú, khoá phòng, giao dịch, khiếu nại — R-02-05-14) NGAY TRƯỚC khi xoá, trong cùng giao dịch; tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE).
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
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await _referenceCounter.CountAsync([id], ct)).Total(id);
                if (total > 0)
                    return total;

                foreach (var connection in await _connectionRepository.SearchAsync(false, x => x.RoomId == id || x.ConnectedRoomId == id, cancellationToken: ct))
                    _connectionRepository.Delete(connection);
                foreach (var note in await _roomNoteRepository.SearchAsync(false, x => x.RoomId == id, cancellationToken: ct))
                    _roomNoteRepository.Delete(note);

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa phòng: mã {ChangeLogText.Quote(code)}");
                await _repository.SaveChangesAsync(ct);
                if (wasActive)
                    await PublishAsync(entity, RoomChangedEvent.Deleted, oldRoomTypeId: null, oldCode: code, ct);
                return 0;
            }, cancellationToken: ct);

            if (referenced > 0)
                return APIResponseWith<RoomDTO>.WithMessage(false, InUseMessage(referenced));

            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(entity, parents: null, withReferences: false, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Phòng {RoomId} không còn khi xoá (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id);
            return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }
}
