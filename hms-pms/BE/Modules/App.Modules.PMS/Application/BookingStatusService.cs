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
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của nguồn đặt phòng (MOD-01 · F-01-04) — danh mục THEO KHÁCH SẠN (A-97): <c>HotelId</c> do repository gán / lọc theo vai trò (A-83, A-84); bản ghi khách sạn khác gọi theo Id ⇒ 403, trong lô ⇒ NOT_FOUND (R-01-04-15).
/// <para>Luồng: SearchPaged / Count (lọc Mã · Tên · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng, kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường, kiểm toán, nhật ký một dòng mỗi trường — A-67;
/// KHÔNG có luật xác nhận đổi tên) → Delete (đếm lại tham chiếu <c>Reservation.BookingStatusId</c> của khách sạn trong cùng giao dịch xoá, &gt; 0 thì chặn — R-01-04-9/11) · CountReferences / CountReferencesBatch (đếm trước cho giao diện — R-01-04-8/9/22). KHÔNG cache danh mục (A-84 mục 4).
/// · BatchDelete / BatchActivate / BatchDeactivate (R-01-04-20…22; nhật ký lô = MỘT dòng tổng kết do <c>BatchActionExecutor</c> ghi). Export dùng <c>SearchPagedAsync</c>; Import đi qua <c>BookingStatusImportService</c> → <see cref="Create"/>.</para>
/// Phụ thuộc: <see cref="IBookingStatusRepository"/>, <see cref="IReservationRepository"/> (CHỈ ĐỌC để đếm — lọc theo khách sạn), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class BookingStatusService : IBookingStatusService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Reservation", "BookingStatusId"), new("ChannelConnection", "BookingStatusId")];

    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-01-04-16, BR-M01-040; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-01-04-16, BR-M01-040; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — đơn đặt phòng (<c>Reservation.BookingStatusId</c>, DC-12).</summary>
    private const string ReferenceTableReservation = "Reservation";

    /// <summary>Tên bảng trả về khi nguồn tham chiếu là cấu hình Hotel Link (giá trị mặc định cho đơn từ kênh, R-16-02-9).</summary>
    private const string ReferenceTableChannelConnection = "ChannelConnection";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước) mà KHÔNG nhận ra trường từ tên chỉ mục — nhận ra thì trả câu + khoá trường qua <see cref="CatalogUniqueViolation"/> (A-145).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên nguồn đặt phòng đã tồn tại";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IBookingStatusRepository _repository;
    private readonly IReservationRepository _reservationRepository;
    private readonly IChannelConnectionRepository _channelConnectionRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository nguồn đặt phòng.</param>
    /// <param name="reservationRepository">Repository đơn đặt phòng — chỉ đọc để đếm tham chiếu <c>Reservation.BookingStatusId</c>.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public BookingStatusService(
        ILogger<BookingStatusService> logger,
        IBookingStatusRepository repository,
        IReservationRepository reservationRepository,
        IChannelConnectionRepository channelConnectionRepository,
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
        _reservationRepository = reservationRepository;
        _channelConnectionRepository = channelConnectionRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Tìm kiếm phân trang nguồn đặt phòng CỦA KHÁCH SẠN của vai trò theo Mã / Tên / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="BookingStatusDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-01-04-16); thứ tự mặc định Id giảm dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp (R-01-04-18). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<BookingStatusDTO>>> SearchPagedAsync(BookingStatusSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<BookingStatus, BookingStatusSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<BookingStatus, BookingStatusDTO>(data);
            await _userMapping.MapUserObjectsAsync<BookingStatusDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<BookingStatusDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2). [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(BookingStatusCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<BookingStatus, BookingStatusCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy nguồn đặt phòng mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-01-04 luồng Sửa bước 1).</summary>
    /// <param name="id">Id nguồn đặt phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.7); bản ghi khách sạn khác ⇒ 403 (R-01-04-15).</returns>
    public async Task<APIResponse<BookingStatusDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<BookingStatusDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BookingStatusDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một nguồn đặt phòng theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4).</summary>
    /// <param name="id">Id nguồn đặt phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0 (Reservation); rỗng = không còn tham chiếu.</returns>
    /// <remarks>[Rule] Đếm trong khách sạn của vai trò (R-01-04-8/9, A-97): nguồn khách sạn khác ⇒ 403 TRƯỚC khi đếm, không còn ⇒ rỗng; <c>Reservation.BookingStatusId</c> NULL không tính. [Side-effect] Chỉ đọc, không nhật ký.</remarks>
    public async Task<APIResponse<List<BookingStatusReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            var source = await _repository.GetByIdAsync(id, cancellationToken: ct);   // THEO ID: nguồn khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi ⇒ không có gì để đếm.
            if (source == null)
                return APIResponseWith<List<BookingStatusReferenceCountDTO>>.StatusOk([]);

            var items = await CountReferenceItemsAsync(source, ct);
            // Phần ĐANG MỞ chỉ có ở đơn đặt phòng, cho hộp cảnh báo Ngừng sử dụng (A-241)
            if (items.Find(x => x.TableName == ReferenceTableReservation) is { } orders)
                orders.OpenCount = (await _reservationRepository.CountOpenByBookingStatusAsync([source.Id], ct)).GetValueOrDefault(source.Id);
            return APIResponseWith<List<BookingStatusReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<BookingStatusReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-04-22): các dòng ĐANG Sử dụng trong số đã chọn có số đơn tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, số bản ghi tham chiếu gồm đơn và cấu hình Hotel Link; OpenCount chỉ đếm đơn) có số đếm &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Nạp theo Id: có Id của khách sạn khác ⇒ 403 cả yêu cầu (R-01-04-15); dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua (BatchDeactivate sẽ báo NOT_FOUND). Số đếm chỉ gồm đơn của khách sạn. Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác.
    /// [Side-effect] Hai truy vấn đọc (tải dòng theo Id + MỘT GROUP BY mỗi bảng tham chiếu: Reservation, ChannelConnection); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED] (decisions #5).
    /// </remarks>
    public async Task<APIResponse<List<BookingStatusBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<BookingStatusBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<BookingStatusBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            var counts = await CountDeleteReferencesAsync(active, ct);   // cùng cách đếm với Xoá: đơn đặt phòng + cấu hình Hotel Link (R-16-02-9)
            var open = await _reservationRepository.CountOpenByBookingStatusAsync(counts.Keys.ToList(), ct);   // phần ĐANG MỞ (A-241)

            var items = active
                .Where(x => counts.TryGetValue(x.Id, out var n) && n > 0)
                .OrderBy(x => x.Id)
                .Select(x => new BookingStatusBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts[x.Id], OpenCount = open.GetValueOrDefault(x.Id) })
                .ToList();
            return APIResponseWith<List<BookingStatusBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<BookingStatusBatchReferenceCountDTO>>(ex); }
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm nguồn đặt phòng mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Trùng Mã hoặc Tên với MỌI bản ghi CỦA KHÁCH SẠN (kể cả Ngừng sử dụng), không phân biệt hoa thường → từ chối, không ghi (R-01-04-3/4/5); khách sạn khác được dùng cùng Mã / Tên. Điền CreatedDate / CreatedUser = người đang đăng nhập (R-01-04-13, A-59); <c>HotelId</c> do repository gán (R-01-04-15).
    /// [Side-effect] Ghi <c>dbo.BookingStatus</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu).
    /// </remarks>
    public async Task<APIResponse<BookingStatusDTO>> Create(CreateBookingStatusCommand model, CancellationToken ct = default)
    {
        try
        {
            var dup = await DuplicateValidator.ValidateFields<BookingStatus>(
                _repository,
                (x => x.Code, model.Code, "Mã nguồn đặt phòng", null),
                (x => x.Name, model.Name, "Tên nguồn đặt phòng", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-01-04-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeCreateValidateAsync(model, ct);
            if (customError != null) return customError;

            var data = _mapper.Map<BookingStatus>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            await BeforeCreateMutateAsync(model, data, ct);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-01-04-14).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            await AfterCreateAsync(data, ct);

            return APIResponseWith<BookingStatusDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<BookingStatusDTO>(ex, MSG_DUPLICATE, "Mã nguồn đặt phòng", model.Code, "Tên nguồn đặt phòng", model.Name);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BookingStatusDTO>(ex); }
    }

    /// <summary>Sửa nguồn đặt phòng.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: dữ liệu (ở lệnh) → không còn / khách sạn khác (403) → trùng Mã / Tên TRONG khách sạn, LOẠI TRỪ chính bản ghi (R-01-04-5); <c>HotelId</c> không đổi (R-01-04-15). KHÔNG có luật xác nhận đổi tên (khác MeasureUnit); KHÔNG đòi cờ xác nhận khi Status đổi true → false — cảnh báo M4 là của giao diện (decisions #7).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-01-04-13) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<BookingStatusDTO>> Edit(EditBookingStatusCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh sửa KHÔNG có mặc định cho Status (khác lệnh thêm): thiếu trường ⇒ từ chối, KHÔNG lặng lẽ bật lại bản ghi đang Ngừng sử dụng.
            // Lớp chặn thứ nhất là [Required] của lệnh (MVC); đây là chốt thứ hai cho nơi gọi thẳng dịch vụ mà không qua MVC.
            if (model.Status is null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditBookingStatusCommand.Status));
            // [Guard] Thiếu mốc của bản ghi lúc mở hộp ⇒ từ chối, không đọc / ghi (A-140 C2). Chốt thứ hai sau [Required] của lệnh.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            var status = model.Status.Value;   // từ đây CHỈ dùng giá trị đã kiểm

            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403 (R-01-04-15)
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (PRD 9.7).
            if (existing == null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Mốc lệch theo tick ⇒ ERR-STATE (A-140 C2): người khác đã sửa / Đặt Sử dụng · Ngừng sử dụng hàng loạt sau lúc mở hộp — KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất.
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<BookingStatusDTO>();

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-01-04-6, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<BookingStatusDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            var dup = await DuplicateValidator.ValidateFields<BookingStatus>(
                _repository,
                (x => x.Code, model.Code, "Mã nguồn đặt phòng", model.Id),
                (x => x.Name, model.Name, "Tên nguồn đặt phòng", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC (loại trừ chính nó) → từ chối, không ghi (R-01-04-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeEditValidateAsync(model, existing, ct);
            if (customError != null) return customError;

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model, status);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<BookingStatusDTO>.StatusOk(await ToDtoAsync(existing));

            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch; dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _mapper.Map(model, existing);
                existing.Status = status;   // giá trị ĐÃ kiểm — không phó mặc bộ ánh xạ cho bool? → bool
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // luôn > mốc cũ (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;

                await BeforeEditMutateAsync(model, existing, ct);

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            await AfterEditAsync(existing, ct);

            return APIResponseWith<BookingStatusDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa ghi (ERR-STATE) hoặc vừa xoá ("không còn", PRD 9.7) — giao dịch đã huỷ, kể cả dòng nhật ký.
            return await ConcurrencyReplyAsync(model.Id, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<BookingStatusDTO>(ex, MSG_DUPLICATE, "Mã nguồn đặt phòng", model.Code, "Tên nguồn đặt phòng", model.Name);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BookingStatusDTO>(ex); }
    }

    /// <summary>Xoá THẬT một nguồn đặt phòng khi không còn đơn đặt phòng tham chiếu.</summary>
    /// <param name="id">Id nguồn đặt phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng"; nguồn của khách sạn khác ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Reservation.BookingStatusId</c> của khách sạn NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; &gt; 0 ⇒ CHẶN, giữ bản ghi (R-01-04-9, R-01-04-11, PRD 9.10). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-01-04-4).
    /// Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.10].
    /// [Side-effect] Xoá dòng <c>dbo.BookingStatus</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<BookingStatusDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity, ct);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (PRD 9.10, A-140 C3, lessons #26): khoá khoảng đọc tới khi commit nên đơn đặt phòng gán nguồn chen vào giữa lúc đếm và lúc xoá bị chặn;
            // còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(entity, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa nguồn đặt phòng: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn đơn đặt phòng tham chiếu → chặn xoá, giữ bản ghi (R-01-04-9); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<BookingStatusDTO>.WithMessage(false, InUseMessage(referenced));

            await AfterDeleteAsync(entity, ct);

            return _response.StatusOk<BookingStatusDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa sửa (ERR-STATE, không xoá) hoặc vừa xoá ("không còn", PRD 9.7).
            return await ConcurrencyReplyAsync(id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không coi là lỗi hệ thống.
            _logger.LogInformation("Deadlock khi xoá nguồn đặt phòng {BookingStatusId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<BookingStatusDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<BookingStatusDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── BATCH (R-01-04-20…22 — bộ chạy lô của lõi; nhật ký lô = MỘT dòng tổng kết do executor ghi, KHÔNG AddLogAsync trong PerRow)
    // ──────────────────────────────────────────

    /// <summary>Xoá THẬT hàng loạt nguồn đặt phòng — dòng còn đơn đặt phòng tham chiếu bị loại (IN_USE), dòng hợp lệ vẫn xoá (R-01-04-21).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100) + <c>ConfirmIrreversible = true</c> bắt buộc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng (thành công / thất bại kèm mã).</returns>
    /// <remarks>
    /// [Rule] Cùng luật với <see cref="Delete"/> (đối xứng — R57): <c>Validate</c> đếm <c>Reservation.BookingStatusId</c> bằng MỘT truy vấn gom cho cả lô; dòng còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên;
    /// dòng không còn hoặc của khách sạn khác (bộ lọc phạm vi của context che) ⇒ NOT_FOUND (do executor); đếm trong khách sạn (R-01-04-20, A-97). Đếm TRONG giao dịch xoá của lô (<c>ValidateInTransaction</c>,
    /// <c>AtomicIsolationLevel = Serializable</c> — A-140 C3, lessons #26, PRD 9.10): đơn đặt phòng gán nguồn chen vào giữa lúc nạp lô và lúc xoá vẫn bị bắt ⇒ IN_USE; hai lô tranh chấp bế tắc ⇒ lô rollback, người dùng làm lại.
    /// [Side-effect] Atomic: lỗi bất ngờ ở một dòng thì cả lô rollback; MỘT dòng <c>adm.Log</c> tổng kết do executor ghi (decisions #9).
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeleteAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<BookingStatus>(req,
            new BatchActionConfig<BookingStatus>
            {
                ActionName = "BatchDelete",
                Atomic = true,
                Irreversible = true,
                MaxSize = MaxBatchSize,
                AtomicIsolationLevel = IsolationLevel.Serializable,
                ValidateInTransaction = async (entities, ctx, c) =>
                {
                    var counts = await CountDeleteReferencesAsync(entities, c);   // MỘT truy vấn gom mỗi bảng cho cả lô, CÙNG DbContext + giao dịch của lô
                    return entities
                        .Where(e => counts.ContainsKey(e.Id))
                        .ToDictionary(e => e.Id, e => new BatchActionFailure { Id = e.Id, Message = InUseMessage(counts[e.Id]), Code = "IN_USE" });
                },
                PerRow = (entity, ctx, c) =>
                {
                    _repository.Delete(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,   // concurrency token chạm 0 dòng ⇒ ERR-STATE; deadlock ⇒ CONCURRENT_WRITE (review sau A-140)
                AuditAction = "BatchDelete BookingStatus"
            }, ct);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (R-01-04-22).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Không cần xác nhận; non-atomic, idempotent (<c>IsAlreadyInTargetState</c>); điền UpdatedDate / UpdatedUser từ <c>ctx.Now</c> / <c>ctx.ActorId</c> (R53.O). Tầng 3 tuỳ chỉnh vì bộ đặt sẵn đòi <c>Status</c> enum (decisions #8).
    /// [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi. Dòng của khách sạn khác ⇒ NOT_FOUND, không đổi (R-01-04-20).
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<BookingStatus>(req,
            new BatchActionConfig<BookingStatus>
            {
                ActionName = "BatchActivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = true;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng (khoá lạc quan của hộp Sửa — review sau A-140)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,
                AuditAction = "BatchActivate BookingStatus"
            }, ct);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng (R-01-04-22).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    /// <remarks>
    /// [Rule] Máy chủ KHÔNG ép cờ xác nhận — bước cảnh báo M6 (<see cref="CountReferencesBatch"/> + MỘT hộp chung) là của giao diện; từ chối ở M6 ⇒ giao diện KHÔNG gọi hàm này (R-01-04-22, decisions #7).
    /// Non-atomic, idempotent; điền UpdatedDate / UpdatedUser từ <c>ctx</c>. Dòng của khách sạn khác ⇒ NOT_FOUND, không đổi (R-01-04-20). [Side-effect] MỘT dòng <c>adm.Log</c> tổng kết do executor ghi.
    /// </remarks>
    public Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default)
        => _batchExecutor.RunAsync<BookingStatus>(req,
            new BatchActionConfig<BookingStatus>
            {
                ActionName = "BatchDeactivate",
                Atomic = false,
                Irreversible = false,
                MaxSize = MaxBatchSize,
                IsAlreadyInTargetState = entity => !entity.Status,
                PerRow = (entity, ctx, c) =>
                {
                    entity.Status = false;
                    entity.UpdatedDate = CatalogEditStamp.Next(entity.UpdatedDate, entity.CreatedDate, ctx.Now);   // mốc luôn tăng (khoá lạc quan của hộp Sửa — review sau A-140)
                    entity.UpdatedUser = ctx.ActorId;
                    _repository.Update(entity);
                    return Task.CompletedTask;
                },
                MapFailure = HotelCatalogWriteErrors.MapBatchFailure,
                AuditAction = "BatchDeactivate BookingStatus"
            }, ct);

    // ──────────────────────────────────────────
    // ── HOOKS (Tier 2 — mặc định no-op; ghi đè ở lớp con)
    // ──────────────────────────────────────────

    /// <summary>Hook kiểm tra tuỳ biến trước khi thêm — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<BookingStatusDTO>?> BeforeCreateValidateAsync(CreateBookingStatusCommand model, CancellationToken ct)
        => Task.FromResult<APIResponse<BookingStatusDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi thêm.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="data">Entity sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeCreateMutateAsync(CreateBookingStatusCommand model, BookingStatus data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi thêm thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterCreateAsync(BookingStatus data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi sửa — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="existing">Entity hiện có (chưa đổi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<BookingStatusDTO>?> BeforeEditValidateAsync(EditBookingStatusCommand model, BookingStatus existing, CancellationToken ct)
        => Task.FromResult<APIResponse<BookingStatusDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="data">Entity đã ánh xạ, sắp lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task BeforeEditMutateAsync(EditBookingStatusCommand model, BookingStatus data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook sau khi sửa thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterEditAsync(BookingStatus data, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi xoá — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="id">Id cần xoá.</param>
    /// <param name="existing">Entity hiện có.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<BookingStatusDTO>?> BeforeDeleteValidateAsync(int id, BookingStatus existing, CancellationToken ct)
        => Task.FromResult<APIResponse<BookingStatusDTO>?>(null);

    /// <summary>Hook sau khi xoá thành công.</summary>
    /// <param name="data">Entity đã xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    protected virtual Task AfterDeleteAsync(BookingStatus data, CancellationToken ct) => Task.CompletedTask;

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-01-04-9) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu.</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="BookingStatusDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<BookingStatusDTO> ToDtoAsync(BookingStatus entity)
    {
        var dto = _mapper.Map<BookingStatusDTO>(entity);
        await _userMapping.MapUserObjectAsync<BookingStatusDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu nguồn đặt phòng theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <see cref="Delete"/> (đếm lại ở máy chủ trong giao dịch ghi).
    /// MỘT tham chiếu <c>Reservation.BookingStatusId</c> của CÙNG khách sạn (hàng NULL không tính; R-01-04-11, DC-12, A-97); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// </summary>
    /// <param name="source">Nguồn đặt phòng ĐÃ nạp qua repository có phạm vi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có Count &gt; 0 (Reservation).</returns>
    private async Task<List<BookingStatusReferenceCountDTO>> CountReferenceItemsAsync(BookingStatus source, CancellationToken ct)
    {
        var items = new List<BookingStatusReferenceCountDTO>();
        var counts = await CountReservationsAsync([source], ct);
        if (counts.TryGetValue(source.Id, out var reservations) && reservations > 0)
            items.Add(new BookingStatusReferenceCountDTO { TableName = ReferenceTableReservation, Count = reservations });
        var channel = await _channelConnectionRepository.CountByBookingStatusAsync([source.Id], ct);
        if (channel.TryGetValue(source.Id, out var configs) && configs > 0)
            items.Add(new BookingStatusReferenceCountDTO { TableName = ReferenceTableChannelConnection, Count = configs });
        return items;
    }

    /// <summary>Tổng bản ghi CHẶN XOÁ theo từng Id của lô: đơn đặt phòng và cấu hình Hotel Link; chỉ gồm Id có tham chiếu.</summary>
    private async Task<Dictionary<int, int>> CountDeleteReferencesAsync(IReadOnlyCollection<BookingStatus> sources, CancellationToken ct)
    {
        var counts = await CountReservationsAsync(sources, ct);
        foreach (var (id, count) in await _channelConnectionRepository.CountByBookingStatusAsync(sources.Select(x => x.Id).ToList(), ct))
            counts[id] = counts.GetValueOrDefault(id) + count;
        return counts;
    }

    /// <summary>
    /// Hàm làm gì: đếm đơn đặt phòng theo từng nguồn đã nạp, CHỈ đơn cùng khách sạn với nguồn (A-97) — chỗ DUY NHẤT dịch vụ gọi repository đơn, dùng cho đếm một dòng, M6 và xoá hàng loạt.
    /// </summary>
    /// <param name="sources">Các nguồn ĐÃ nạp qua đường có phạm vi (cùng khách sạn của vai trò ⇒ thực tế MỘT truy vấn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>«BookingStatusId → số đơn» chỉ gồm nguồn CÓ đơn; rỗng khi không có nguồn nào.</returns>
    private async Task<Dictionary<int, int>> CountReservationsAsync(IEnumerable<BookingStatus> sources, CancellationToken ct)
    {
        var result = new Dictionary<int, int>();
        foreach (var hotel in sources.GroupBy(x => x.HotelId))
        {
            var counts = await _reservationRepository.CountByBookingStatusAsync(hotel.Key, hotel.Select(x => x.Id).ToList(), ct);
            foreach (var (id, count) in counts)
                result[id] = count;
        }
        return result;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(BookingStatus data)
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
    private static List<string> BuildChangeLines(BookingStatus before, EditBookingStatusCommand after, bool status)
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
    /// hàng MẤT ⇒ đã bị xoá ⇒ "Dữ liệu không tồn tại" (PRD 9.7). Tham số: <paramref name="id"/> — Id nguồn; <paramref name="ct"/> — token huỷ. Trả về: phong bì lỗi. Tác dụng phụ: một lần đọc CSDL, một dòng log kỹ thuật.
    /// </summary>
    /// <param name="id">Id nguồn đặt phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phong bì lỗi.</returns>
    private async Task<APIResponse<BookingStatusDTO>> ConcurrencyReplyAsync(int id, CancellationToken ct)
    {
        var stillThere = await _repository.ExistsAsync(id, ct);
        _logger.LogInformation("Nguồn đặt phòng {BookingStatusId} đổi / mất khi lưu (người khác vừa ghi) — còn: {StillThere}.", id, stillThere);
        return stillThere ? CatalogEditStamp.StateChanged<BookingStatusDTO>() : APIResponseWith<BookingStatusDTO>.WithMessage(false, ResponseMessages.NotFound);
    }
}
