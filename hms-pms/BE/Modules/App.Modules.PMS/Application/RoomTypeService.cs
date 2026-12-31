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
/// Dịch vụ nghiệp vụ của loại phòng (MOD-02 · F-02-04) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-04-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c>), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — kiểm miền Sức chứa 1..20 và Thứ tự 0..9999 (R-02-04-7/8; việc cắt khoảng trắng đầu / cuối của Mã, Tên đã làm ở setter của <c>CreateRoomTypeCommand</c> / <c>EditRoomTypeCommand</c>), kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường (kể cả Ngừng sử dụng — R-02-04-4/5/6),
/// chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE — R-02-04-11), chặn đổi ô «Không lưu trú» khi còn phòng-đơn Booked / Checkin (R-02-04-23), đếm lại tham chiếu 8 cột của 7 bảng TRONG cùng giao dịch xoá (IN_USE — R-02-04-13/20), nhật ký một dòng mỗi trường (A-67).
/// Phần đọc: <c>RoomTypeService.Read.cs</c>; thao tác hàng loạt: <c>RoomTypeService.Batch.cs</c>; hàm dùng chung: <c>RoomTypeService.Helpers.cs</c>. Export có HAI chế độ: theo bộ lọc dùng <c>SearchPagedAsync</c> (dịch vụ là <c>ISearchPagedService</c>, lặp từng trang); «dòng đã chọn» (<c>SelectedIds</c>) KHÔNG qua dịch vụ mà <c>ExportService</c> đọc bằng <c>GetByIdsAsync</c> của repository có phạm vi
/// ⇒ <c>HotelAccessDeniedException</c> (403) khi danh sách chứa Id khách sạn khác, không sinh tệp. Import đi qua <c>RoomTypeImportService</c> → <see cref="Create"/>.</para>
/// Phụ thuộc: <see cref="IRoomTypeRepository"/>; sáu repository CHỈ ĐỌC để đếm (<see cref="IRoomRepository"/> · <see cref="IReservationRoomRepository"/> · <see cref="IRoomMoveHistoryRepository"/> · <see cref="ITicketPriceForDayRepository"/> · <see cref="ITicketPriceForHourRepository"/> · <see cref="ITicketPriceEALCheckInRepository"/>)
/// + <see cref="INightAuditAvailabilityRepository"/> (không theo khách sạn); <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class RoomTypeService : IRoomTypeService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Room", "RoomTypeId"), new("ReservationRoom", "RoomTypeId"), new("RoomMoveHistory", "FromRoomTypeId"), new("RoomMoveHistory", "ToRoomTypeId"), new("TicketPriceForDay", "RoomTypeId"), new("TicketPriceForHour", "RoomTypeId"), new("TicketPriceEALCheckIn", "RoomTypeId"), new("NightAuditAvailability", "RoomTypeId"), new("ChannelRoomMap", "RoomTypeId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-04-17; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-04-17; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Cận dưới của Sức chứa (CHECK <c>CK_RoomType_GuestNumber</c>; R-02-04-7).</summary>
    private const int GuestNumberMin = 1;

    /// <summary>Cận trên của Sức chứa (CHECK <c>CK_RoomType_GuestNumber</c>; R-02-04-7).</summary>
    private const int GuestNumberMax = 20;

    /// <summary>Cận dưới của Thứ tự (CHECK <c>CK_RoomType_Order</c>; R-02-04-8).</summary>
    private const int OrderMin = 0;

    /// <summary>Cận trên của Thứ tự (CHECK <c>CK_RoomType_Order</c>; R-02-04-8) — cũng là trần của <c>GetNextOrder</c>.</summary>
    private const int OrderMax = 9999;

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên loại phòng đã tồn tại";

    /// <summary>Câu báo Sức chứa thiếu / ngoài miền 1..20 (R-02-04-7).</summary>
    private const string MSG_GUEST_NUMBER = "Sức chứa phải là số nguyên từ 1 đến 20";

    /// <summary>Câu báo Thứ tự thiếu / ngoài miền 0..9999 (R-02-04-8).</summary>
    private const string MSG_ORDER = "Thứ tự phải là số nguyên từ 0 đến 9999";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Thứ tự rồi Mã tăng dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Order", "Code", "Name", "GuestNumber", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IRoomTypeRepository _repository;
    private readonly IRoomRepository _roomRepository;
    private readonly IReservationRoomRepository _reservationRoomRepository;
    private readonly IRoomMoveHistoryRepository _roomMoveHistoryRepository;
    private readonly ITicketPriceForDayRepository _ticketPriceForDayRepository;
    private readonly ITicketPriceForHourRepository _ticketPriceForHourRepository;
    private readonly ITicketPriceEALCheckInRepository _ticketPriceEALCheckInRepository;
    private readonly INightAuditAvailabilityRepository _nightAuditAvailabilityRepository;
    private readonly IChannelRoomMapRepository _channelRoomMapRepository;
    private readonly IRoomStockLock _stockLock;
    private readonly IChannelStockQueue _channelStock;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository loại phòng + bảy repository chỉ-đọc để đếm tham chiếu, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository loại phòng (có phạm vi khách sạn).</param>
    /// <param name="roomRepository">Repository phòng — chỉ đọc để đếm <c>Room.RoomTypeId</c> (tổng + đang Sử dụng).</param>
    /// <param name="reservationRoomRepository">Repository phòng-đơn — chỉ đọc để đếm <c>ReservationRoom.RoomTypeId</c>.</param>
    /// <param name="roomMoveHistoryRepository">Repository lịch sử đổi phòng — chỉ đọc để đếm <c>FromRoomTypeId</c> / <c>ToRoomTypeId</c>.</param>
    /// <param name="ticketPriceForDayRepository">Repository giá theo ngày — chỉ đọc để đếm <c>RoomTypeId</c>.</param>
    /// <param name="ticketPriceForHourRepository">Repository giá theo giờ — chỉ đọc để đếm <c>RoomTypeId</c>.</param>
    /// <param name="ticketPriceEALCheckInRepository">Repository phụ phí đến sớm / về muộn — chỉ đọc để đếm <c>RoomTypeId</c>.</param>
    /// <param name="nightAuditAvailabilityRepository">Repository số phòng trống đã chốt — chỉ đọc để đếm <c>RoomTypeId</c> (không theo khách sạn).</param>
    /// <param name="stockLock">Khoá chung của lệnh làm giảm phòng bán — lấy khoá tồn của khách sạn trong giao dịch ghi khi Ngừng sử dụng (R-02-04-11, đề bài «tồn phòng» 2026-12-26).</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public RoomTypeService(
        ILogger<RoomTypeService> logger,
        IRoomTypeRepository repository,
        IRoomRepository roomRepository,
        IReservationRoomRepository reservationRoomRepository,
        IRoomMoveHistoryRepository roomMoveHistoryRepository,
        ITicketPriceForDayRepository ticketPriceForDayRepository,
        ITicketPriceForHourRepository ticketPriceForHourRepository,
        ITicketPriceEALCheckInRepository ticketPriceEALCheckInRepository,
        INightAuditAvailabilityRepository nightAuditAvailabilityRepository,
        IChannelRoomMapRepository channelRoomMapRepository,
        IRoomStockLock stockLock,
        IChannelStockQueue channelStock,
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
        _roomRepository = roomRepository;
        _reservationRoomRepository = reservationRoomRepository;
        _roomMoveHistoryRepository = roomMoveHistoryRepository;
        _ticketPriceForDayRepository = ticketPriceForDayRepository;
        _ticketPriceForHourRepository = ticketPriceForHourRepository;
        _ticketPriceEALCheckInRepository = ticketPriceEALCheckInRepository;
        _nightAuditAvailabilityRepository = nightAuditAvailabilityRepository;
        _channelRoomMapRepository = channelRoomMapRepository;
        _stockLock = stockLock;
        _channelStock = channelStock;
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

    /// <summary>Thêm loại phòng mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã được setter của lệnh cắt khoảng trắng đầu / cuối; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi Sức chứa / Thứ tự ngoài miền / trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: Sức chứa 1..20 rồi Thứ tự 0..9999 (R-02-04-7/8; che đường gọi trực tiếp dịch vụ — đường API đã bị chặn bởi <c>[Required]</c> / <c>[Range]</c> ở lệnh) → trùng Mã rồi Tên TRONG khách sạn của vai trò, kể cả Ngừng sử dụng, không phân biệt hoa thường
    /// (R-02-04-4/5/6; <c>DuplicateValidator</c> chạy trên repository có phạm vi). <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (giá trị nào khác bị bỏ — R-02-04-1); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400).
    /// Điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-04-15, A-59). KHÔNG tự tăng Thứ tự khi lưu (R-02-04-9).
    /// [Side-effect] Ghi <c>dbo.RoomType</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện (R-02-04-18).
    /// </remarks>
    public async Task<APIResponse<RoomTypeDTO>> Create(CreateRoomTypeCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Sức chứa / Thứ tự thiếu hoặc ngoài miền → từ chối dưới đúng ô, không ghi (R-02-04-7/8).
            var range = ValidateRanges(model.GuestNumber, model.Order);
            if (range != null)
                return range;

            var dup = await DuplicateValidator.ValidateFields<RoomType>(
                _repository,
                (x => x.Code, model.Code, "Mã loại phòng", null),
                (x => x.Name, model.Name, "Tên loại phòng", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-02-04-6). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var data = _mapper.Map<RoomType>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-04-16). HotelId do repository gán trong AddAsync.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<RoomTypeDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi loại phòng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomTypeDTO>(ex); }
    }

    /// <summary>Sửa loại phòng.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã được setter của lệnh cắt khoảng trắng đầu / cuối; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Sức chứa / Thứ tự / trùng / CHILD_ACTIVE.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (PRD §5 / api.yaml): NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-02-04-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu / lệch ⇒ ERR-STATE, A-140 C2) → định dạng (Trạng thái bắt buộc) → miền Sức chứa 1..20 / Thứ tự 0..9999 (R-02-04-7/8) → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-02-04-6)
    /// → (Status true → false: ĐẦU giao dịch ghi lấy khoá tồn của khách sạn (<see cref="IRoomStockLock"/>; chờ quá hạn ⇒ <c>ERR-BUSY</c>), rồi còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số phòng, rồi còn phòng-đơn Booked / Checkin của loại ⇒ STAY_ACTIVE «Không ngừng sử dụng được: loại phòng đang có [n] phòng đã đặt hoặc đang ở» — cả hai dưới ô Trạng thái, R-02-04-11). Phép đếm chạy TRONG giao dịch ghi (đếm lại ngay trước khi ghi). KHÔNG đòi cờ xác nhận khi chỉ còn tham chiếu khác (phòng đã ngừng, đơn, lịch sử, bảng giá…) —
    /// cảnh báo M4 là của giao diện (R-02-04-12) [AI-PROPOSED; PRD Q3 điều phối đã chốt: mặc định KHÔNG]. Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// <c>HotelId</c> không bao giờ đổi (lệnh không mang; <c>Update</c> của repository có phạm vi cũng bỏ cột). [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-04-15) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<RoomTypeDTO>> Edit(EditRoomTypeCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking; khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (NOT_FOUND / 403 đứng TRƯỚC kiểm định dạng và miền — PRD §5, api.yaml).
            if (existing == null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2): thiếu mốc / mốc lệch (người khác đã sửa, bật / tắt hàng loạt sau lúc mở hộp) ⇒ ERR-STATE dưới khoá ExpectedUpdatedDate, KHÔNG ghi — giao diện nạp lại bản ghi.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-02-04-21, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<RoomTypeDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditRoomTypeCommand.Status));
            // [Guard] Sức chứa / Thứ tự thiếu hoặc ngoài miền → từ chối dưới đúng ô, không ghi (R-02-04-7/8).
            var range = ValidateRanges(model.GuestNumber, model.Order);
            if (range != null)
                return range;

            var newStatus = model.Status.Value;
            var statusChanged = newStatus != existing.Status;
            var newNonLodging = model.IsNonLodging ?? existing.IsNonLodging;   // bỏ trường = giữ nguyên (R-02-04-22)

            var dup = await DuplicateValidator.ValidateFields<RoomType>(
                _repository,
                (x => x.Code, model.Code, "Mã loại phòng", model.Id),
                (x => x.Name, model.Name, "Tên loại phòng", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-02-04-6). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<RoomTypeDTO>.StatusOk(await ToDtoAsync(existing));

            // Đếm lại + ghi trong MỘT giao dịch SERIALIZABLE (A-140 C3): khoá khoảng của phép đếm phòng đang Sử dụng tới khi commit; vi phạm CHILD_ACTIVE thì trả lỗi, không ghi gì (giao dịch trống).
            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<RoomTypeDTO>?>(async () =>
            {
                // R-02-04-11 (đề bài «tồn phòng» 2026-12-26): Sử dụng → Ngừng làm GIẢM chỗ bán ⇒ lấy khoá tồn của khách sạn (cùng khoá với lệnh tạo đơn) ĐẦU giao dịch, TRƯỚC khi đếm phòng / phòng-đơn. Không lấy khoá hàng phòng (loại phòng không còn phòng Sử dụng).
                if (existing.Status && !newStatus)
                    await _stockLock.LockAsync([], ct);
                var guard = await CheckEditGuardsAsync(existing, newStatus, newNonLodging, ct);
                if (guard != null) return guard;

                var nextStamp = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);
                _mapper.Map(model, existing);
                existing.IsNonLodging = newNonLodging;   // ánh xạ bool? trống sẽ thành false — đặt lại đúng giá trị đã chốt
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

            // Ngừng dùng / dùng lại loại phòng đã ghép đổi số đẩy lên kênh (R-16-04-2).
            if (statusChanged)
                await _channelStock.EnqueueRoomTypesAsync([existing.Id], ct);

            return APIResponseWith<RoomTypeDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (RoomTypeConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch ExpectedUpdatedDate (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            _logger.LogInformation("Loại phòng {RoomTypeId} đã đổi / không còn khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (ReservationLockTimeoutException)
        {
            // Chờ khoá tồn quá hạn (Đóng ngày hoặc lệnh khác đang giữ) ⇒ ERR-BUSY, không ghi gì (giao dịch đã huỷ) — đề bài «tồn phòng» 2026-12-26.
            _logger.LogInformation("Chờ khoá tồn quá hạn khi ngừng sử dụng loại phòng — giao dịch đã huỷ, báo ERR-BUSY.");
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, ReservationRules.MsgBusy);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && (ex is ReservationTransactionAbortedException || PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex)))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi loại phòng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomTypeDTO>(ex); }
    }

    /// <summary>Xoá THẬT một loại phòng khi không còn tham chiếu ở 8 cột của 7 bảng.</summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; ERR-STATE (Field = ExpectedUpdatedDate) khi người khác vừa sửa / bật-tắt bản ghi giữa lúc nạp và lúc xoá (A-145); hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại 8 cột (<c>Room</c> · <c>ReservationRoom</c> · <c>RoomMoveHistory</c> From + To · <c>TicketPriceForDay</c> · <c>TicketPriceForHour</c> · <c>TicketPriceEALCheckIn</c> · <c>NightAuditAvailability</c>; MỌI trạng thái, bảng có <c>HotelId</c> trong khách sạn của vai trò)
    /// NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-02-04-13/20). Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-02-04-5).
    /// Giao dịch xoá chạy ở mức SERIALIZABLE (A-140 C3) — không khoá ngoại vật lý (A-60) nên khoá khoảng của phép đếm là thứ chặn bản ghi tham chiếu chen vào.
    /// [Side-effect] Xoá dòng <c>dbo.RoomType</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<RoomTypeDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            // Đếm lại + xoá trong MỘT giao dịch: còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountAllReferencesAsync([id], ct)).Total(id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xoá loại phòng: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-140 C3, lessons #26): khoá khoảng của 8 phép đếm tham chiếu tới khi commit — bản ghi tham chiếu chen vào giữa lúc đếm và lúc xoá phải chờ

            // [Guard] Còn tham chiếu → chặn xoá, giữ bản ghi (R-02-04-13); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, InUseMessage(referenced));

            return _response.StatusOk<RoomTypeDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE … WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng (UpdatedDate là concurrency token): người khác vừa SỬA / bật-tắt (hàng CÒN ⇒ ERR-STATE, không xoá — giao diện nạp lại)
            // HOẶC vừa XOÁ (hàng MẤT ⇒ «Dữ liệu không tồn tại») — đọc lại để phân biệt (A-145, khuôn GuestClass / Service).
            var stillThere = await _repository.ExistsAsync(id, ct);
            _logger.LogInformation("Loại phòng {RoomTypeId} đổi / mất khi xoá (người khác vừa ghi) — còn: {StillThere}.", id, stillThere);
            return stillThere ? CatalogEditStamp.StateChanged<RoomTypeDTO>() : APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && PTCore.Persistence.Base.SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review N1).
            _logger.LogInformation("Deadlock khi ghi loại phòng — giao dịch đã huỷ, báo người dùng thử lại.");
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomTypeDTO>(ex); }
    }
}
