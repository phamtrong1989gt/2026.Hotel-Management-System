using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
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
/// Dịch vụ nghiệp vụ của nhóm đối tác (MOD-03 · F-03-01) — danh mục THEO KHÁCH SẠN: mọi thao tác GHI chỉ trong khách sạn của vai trò đang dùng (R-03-01-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c>), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — đối chiếu <c>HotelId</c> của lệnh với khách sạn của vai trò (khác ⇒ 403, A-88), bắt buộc / độ dài (R-03-01-3/4), kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường (kể cả Ngừng sử dụng — R-03-01-5/6/8),
/// Ngừng sử dụng KHÔNG chặn / không đếm (R-03-01-12), đếm lại tham chiếu năm bảng TRONG cùng giao dịch xoá (IN_USE — R-03-01-13), nhật ký một dòng mỗi trường (R-03-01-19, A-67).
/// Phần đọc (gồm ĐỌC CHÉO khách sạn CHỈ-ĐỌC): <c>PartnerGroupService.Read.cs</c>; thao tác hàng loạt: <c>PartnerGroupService.Batch.cs</c>; hàm dùng chung: <c>PartnerGroupService.Helpers.cs</c>. Export dùng <c>SearchPagedAsync</c>; Import đi qua <c>PartnerGroupImportService</c> → <see cref="Create"/>.</para>
/// Phụ thuộc: <see cref="IPartnerGroupRepository"/>, <see cref="IPartnerRepository"/> + <see cref="IReservationRepository"/> + ba repository bảng giá (CHỈ ĐỌC để đếm), <see cref="IHotelRepository"/> (ô lọc Khách sạn), <see cref="IHotelContext"/>, <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class PartnerGroupService : IPartnerGroupService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Partner", "PartnerGroupId"), new("Reservation", "PartnerGroupId"), new("TicketPriceForDay", "PartnerGroupId"), new("TicketPriceForHour", "PartnerGroupId"), new("TicketPriceEALCheckIn", "PartnerGroupId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-03-01-20; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-03-01-20; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Số khách sạn tối đa trả cho ô lọc Khách sạn một lần (select-api của khung: ≤ 10 mục).</summary>
    private const int MaxHotelOptions = 10;

    /// <summary>Độ dài tối đa của Mã (DDL <c>nvarchar(50)</c>, R-03-01-3).</summary>
    private const int CodeMaxLength = 50;

    /// <summary>Độ dài tối đa của Tên (DDL <c>nvarchar(200)</c>, R-03-01-4).</summary>
    private const int NameMaxLength = 200;

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên nhóm đối tác đã tồn tại";

    /// <summary>Câu báo khi khách sạn cần xem không tồn tại hoặc đã Ngừng sử dụng (chỉ khách sạn Sử dụng chọn được — R-03-01-2, VW-07).</summary>
    private const string MSG_HOTEL_INVALID = "Khách sạn không hợp lệ";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần), không báo lỗi.</summary>
    private static readonly string[] _sortableFields = ["Id", "Code", "Name", "IsOta", "Status", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly IPartnerGroupRepository _repository;
    private readonly IPartnerRepository _partnerRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly ITicketPriceForDayRepository _ticketPriceForDayRepository;
    private readonly ITicketPriceForHourRepository _ticketPriceForHourRepository;
    private readonly ITicketPriceEALCheckInRepository _ticketPriceEALCheckInRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ICrossHotelAccess _crossHotel;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository nhóm + năm bảng đếm + khách sạn, ngữ cảnh khách sạn, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository nhóm đối tác (có phạm vi khách sạn).</param>
    /// <param name="partnerRepository">Repository đối tác — chỉ đọc để đếm <c>Partner.PartnerGroupId</c>.</param>
    /// <param name="reservationRepository">Repository đơn đặt phòng — chỉ đọc để đếm <c>Reservation.PartnerGroupId</c>.</param>
    /// <param name="ticketPriceForDayRepository">Repository giá theo ngày — chỉ đọc để đếm.</param>
    /// <param name="ticketPriceForHourRepository">Repository giá theo giờ — chỉ đọc để đếm.</param>
    /// <param name="ticketPriceEALCheckInRepository">Repository phụ phí đến sớm / về muộn — chỉ đọc để đếm.</param>
    /// <param name="hotelRepository">Repository khách sạn — dựng ô lọc Khách sạn và kiểm khách sạn cần xem.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request (khách sạn của vai trò).</param>
    /// <param name="crossHotel">Tập khách sạn khác người dùng được xem (A-243).</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public PartnerGroupService(
        ILogger<PartnerGroupService> logger,
        IPartnerGroupRepository repository,
        IPartnerRepository partnerRepository,
        IReservationRepository reservationRepository,
        ITicketPriceForDayRepository ticketPriceForDayRepository,
        ITicketPriceForHourRepository ticketPriceForHourRepository,
        ITicketPriceEALCheckInRepository ticketPriceEALCheckInRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        ICrossHotelAccess crossHotel,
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
        _partnerRepository = partnerRepository;
        _reservationRepository = reservationRepository;
        _ticketPriceForDayRepository = ticketPriceForDayRepository;
        _ticketPriceForHourRepository = ticketPriceForHourRepository;
        _ticketPriceEALCheckInRepository = ticketPriceEALCheckInRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _crossHotel = crossHotel;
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

    /// <summary>Thêm nhóm đối tác mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh; <c>HotelId</c> chỉ để đối chiếu).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi bắt buộc / độ dài / trùng Mã / Tên; <c>HotelId</c> khác khách sạn của vai trò ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: khách sạn của lệnh (khác khách sạn của vai trò ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-03-01-1) → bắt buộc / độ dài (R-03-01-3/4) → trùng Mã rồi Tên TRONG khách sạn của vai trò, kể cả Ngừng sử dụng, không phân biệt hoa thường (R-03-01-5/6/8; <c>DuplicateValidator</c> chạy trên repository có phạm vi).
    /// <c>HotelId</c> của bản ghi do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (lệnh KHÔNG ghi vào entity); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400). Điền CreatedDate / CreatedUser = người đang đăng nhập (R-03-01-18, A-59).
    /// [Side-effect] Ghi <c>dbo.PartnerGroup</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện (F-03-01).
    /// </remarks>
    public async Task<APIResponse<PartnerGroupDTO>> Create(CreatePartnerGroupCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh ghi mang HotelId khác khách sạn của vai trò (ví dụ đang xem khách sạn khác) → 403, không ghi (R-03-01-1, A-84).
            await EnsureWriteHotelAsync(model.HotelId, ct);

            // [Guard] Bắt buộc / độ dài ở máy chủ (che đường gọi trực tiếp dịch vụ — R-03-01-3/4).
            var invalid = ValidateInput<PartnerGroupDTO>(model.Code, model.Name);
            if (invalid != null)
                return invalid;

            var dup = await DuplicateValidator.ValidateFields<PartnerGroup>(
                _repository,
                (x => x.Code, model.Code, "Mã nhóm đối tác", null),
                (x => x.Name, model.Name, "Tên nhóm đối tác", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-03-01-8). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            var data = _mapper.Map<PartnerGroup>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-03-01-19). HotelId do repository gán trong AddAsync.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<PartnerGroupDTO>.StatusOk(await ToDtoAsync(data, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<PartnerGroupDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerGroupDTO>(ex); }
    }

    /// <summary>Sửa nhóm đối tác.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh; <c>HotelId</c> chỉ để đối chiếu).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi bắt buộc / độ dài / trùng.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (api.yaml Edit): khách sạn của lệnh (403) → NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-03-01-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu ⇒ từ chối; lệch ⇒ ERR-STATE, <c>Field = ExpectedUpdatedDate</c> — A-140 C2) → bắt buộc IsOta / Status (không mặc định — lessons #13) → bắt buộc / độ dài → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-03-01-8).
    /// Mã KHÔNG đổi được sau khi tạo (R-03-01-9, CODE_IMMUTABLE); sửa được cờ Nhóm OTA (R-03-01-16); tắt Trạng thái KHÔNG đếm tham chiếu, KHÔNG cờ xác nhận (R-03-01-12) NHƯNG bị chặn khi nhóm đang chứa đối tác mặc định «Khách lẻ» (R-03-01-23, DEFAULT_PARTNER_IN_GROUP, trường Status; kiểm lại trong giao dịch SERIALIZABLE).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"]. <c>HotelId</c> không bao giờ đổi (lệnh không ghi vào entity; <c>Update</c> của repository có phạm vi cũng bỏ cột).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-03-01-18) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67, kể cả IsOta) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<PartnerGroupDTO>> Edit(EditPartnerGroupCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh ghi mang HotelId khác khách sạn của vai trò → 403, không đọc, không ghi (R-03-01-1, A-84).
            await EnsureWriteHotelAsync(model.HotelId, ct);

            // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng: bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại".
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            if (existing == null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2, CatalogEditStamp): thiếu mốc ⇒ từ chối; mốc lệch (người khác đã sửa / bật-tắt hàng loạt từ lúc mở hộp) ⇒ ERR-STATE, không ghi — giao diện nạp lại.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-03-01-9, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<PartnerGroupDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            // [Guard] IsOta / Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ (lessons #13).
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.IsOta is null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, "Nhóm OTA không được để trống", nameof(EditPartnerGroupCommand.IsOta));
            if (model.Status is null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditPartnerGroupCommand.Status));

            var invalid = ValidateInput<PartnerGroupDTO>(model.Code, model.Name);
            if (invalid != null)
                return invalid;

            var dup = await DuplicateValidator.ValidateFields<PartnerGroup>(
                _repository,
                (x => x.Code, model.Code, "Mã nhóm đối tác", model.Id),
                (x => x.Name, model.Name, "Tên nhóm đối tác", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC của khách sạn (loại trừ chính nó) → từ chối, không ghi (R-03-01-8). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<PartnerGroupDTO>.StatusOk(await ToDtoAsync(existing, ct));

            // Ngừng sử dụng một nhóm đang chứa đối tác mặc định «Khách lẻ» bị chặn (R-03-01-23, dev 2026-12-09): kiểm LẠI trong giao dịch ghi, SERIALIZABLE khi đang tắt (khoá khoảng đọc của Partner —
            // đối tác mặc định chen vào nhóm sau lần kiểm phải chờ); đang không tắt thì giữ mức mặc định.
            var deactivating = existing.Status && !model.Status.Value;
            var isolation = deactivating ? IsolationLevel.Serializable : IsolationLevel.RepeatableRead;
            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch, dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<PartnerGroupDTO>?>(async () =>
            {
                if (deactivating)
                {
                    var defaultPartner = await FindDefaultPartnerInGroupsAsync([existing.Id], ct);
                    if (defaultPartner.TryGetValue(existing.Id, out var partnerName))
                        return APIResponseWith<PartnerGroupDTO>.WithMessage(false, DefaultPartnerInGroupMessage(partnerName), nameof(EditPartnerGroupCommand.Status));
                }

                var nextStamp = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);
                _mapper.Map(model, existing);
                existing.UpdatedDate = nextStamp;
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, isolation, ct);
            if (blocked != null)
                return blocked;

            return APIResponseWith<PartnerGroupDTO>.StatusOk(await ToDtoAsync(existing, ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 của giao dịch SERIALIZABLE khi ngừng sử dụng nhóm: SQL Server ĐÃ rollback, không ghi gì ⇒ báo «thử lại».
            _logger.LogInformation("Deadlock khi sửa nhóm đối tác {PartnerGroupId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (PartnerGroupConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch mốc (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại» — PRD 9.8).
            _logger.LogInformation("Nhóm đối tác {PartnerGroupId} đã bị đổi / xoá bởi người khác khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<PartnerGroupDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<PartnerGroupDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerGroupDTO>(ex); }
    }

    /// <summary>Xoá THẬT một nhóm đối tác khi không còn đối tác / đơn / bảng giá tham chiếu.</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại tham chiếu năm bảng (MỌI trạng thái, DC-12) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá ở mức SERIALIZABLE (A-140 C3, lessons #26); tổng &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-03-01-13, PRD 9.7). Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403).
    /// Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-03-01-7). Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.7].
    /// [Side-effect] Xoá dòng <c>dbo.PartnerGroup</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<PartnerGroupDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.8).
            if (entity == null)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.NotFound);

            // Đếm lại + xoá trong MỘT giao dịch (PRD 9.7): còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferencesAsync([id], ct)).Total(id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa nhóm đối tác: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (lessons #26, A-140 C3): khoá khoảng đọc của phép đếm tới khi commit — tham chiếu mới không chen được giữa lúc đếm và lúc xoá

            // [Guard] Còn đối tác / đơn / bảng giá tham chiếu → chặn xoá, giữ bản ghi (R-03-01-13); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<PartnerGroupDTO>.WithMessage(false, InUseMessage(referenced));

            return _response.StatusOk<PartnerGroupDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (mục tiêu đã đạt — «không còn», PRD 9.8) HOẶC người khác vừa sửa (UpdatedDate là concurrency token) ⇒ hàng còn ⇒ ERR-STATE, không xoá.
            _logger.LogInformation("Nhóm đối tác {PartnerGroupId} đã bị đổi / xoá bởi người khác khi xoá.", id);
            return await _repository.AnyAsync(x => x.Id == id, CancellationToken.None)
                ? APIResponseWith<PartnerGroupDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage)
                : APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt ghi khác — A-140 C3, A-145): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không coi là lỗi hệ thống.
            _logger.LogInformation("Deadlock khi xoá nhóm đối tác {PartnerGroupId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<PartnerGroupDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerGroupDTO>(ex); }
    }
}
