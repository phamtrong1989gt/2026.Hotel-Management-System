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
/// Dịch vụ nghiệp vụ của hạng khách (MOD-01 · F-01-02) — danh mục THEO KHÁCH SẠN (A-97): <c>HotelId</c> do repository gán / lọc theo vai trò (A-83, A-84); bản ghi khách sạn khác gọi theo Id ⇒ 403 (R-01-02-17).
/// <para>Luồng: SearchPaged / Count (lọc Mã · Tên · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng, kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường, kiểm toán, nhật ký một dòng mỗi trường — A-67)
/// → Delete (đếm lại tham chiếu <c>Customer.GuestClassId</c> của khách sạn trong cùng giao dịch xoá, &gt; 0 thì chặn — R-01-02-9) · CountReferences (đếm trước cho giao diện — R-01-02-8/9). KHÔNG cache danh mục (A-84 mục 4).</para>
/// Phụ thuộc: <see cref="IGuestClassRepository"/>, <see cref="ICustomerRepository"/> (CHỈ ĐỌC để đếm — có phạm vi khách sạn), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class GuestClassService : IGuestClassService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("Customer", "GuestClassId")];

    /// <summary>Cỡ trang mặc định khi client không gửi (R-01-02-18, BR-M01-040) — khung mặc định 20 nên đặt ở đây.</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (R-01-02-18, BR-M01-040) — khung mặc định trần 1000 nên cắt ở đây.</summary>
    private const int MaxPageSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu (DC-12 — hiện chỉ <c>Customer</c>).</summary>
    private const string ReferenceTableCustomer = "Customer";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước) mà KHÔNG nhận ra trường từ tên chỉ mục — nhận ra thì trả câu + khoá trường qua <see cref="CatalogUniqueViolation"/> (A-145).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên hạng khách đã tồn tại";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "IsHighlighted", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IGuestClassRepository _repository;
    private readonly ICustomerRepository _customerRepository;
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
    /// <param name="repository">Repository hạng khách.</param>
    /// <param name="customerRepository">Repository khách hàng — chỉ đọc để đếm tham chiếu.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public GuestClassService(
        ILogger<GuestClassService> logger,
        IGuestClassRepository repository,
        ICustomerRepository customerRepository,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _customerRepository = customerRepository;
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

    /// <summary>Tìm kiếm phân trang hạng khách CỦA KHÁCH SẠN của vai trò theo Mã / Tên / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="GuestClassDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-01-02-18); thứ tự mặc định Id giảm dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<GuestClassDTO>>> SearchPagedAsync(GuestClassSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<GuestClass, GuestClassSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<GuestClass, GuestClassDTO>(data);
            await _userMapping.MapUserObjectsAsync<GuestClassDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<GuestClassDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2). [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(GuestClassCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<GuestClass, GuestClassCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy hạng khách mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-01-02 luồng Sửa bước 1).</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.7); bản ghi khách sạn khác ⇒ 403 (R-01-02-17).</returns>
    public async Task<APIResponse<GuestClassDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<GuestClassDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<GuestClassDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một hạng khách theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4).</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0; rỗng = không còn tham chiếu.</returns>
    /// <remarks>[Rule] Đếm trong khách sạn của vai trò (R-01-02-8/9, A-97): hạng khách sạn khác ⇒ 403 TRƯỚC khi đếm, không còn ⇒ rỗng; repository khách có phạm vi nên chỉ thấy khách của khách sạn đó. [Side-effect] Chỉ đọc, không nhật ký.</remarks>
    public async Task<APIResponse<List<GuestClassReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Hạng của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<GuestClassReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<GuestClassReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<GuestClassReferenceCountDTO>>(ex); }
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm hạng khách mới.</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Trùng Mã hoặc Tên với MỌI bản ghi CỦA KHÁCH SẠN (kể cả Ngừng sử dụng), không phân biệt hoa thường → từ chối, không ghi (R-01-02-3/4/5); khách sạn khác được dùng cùng Mã / Tên. Điền CreatedDate / CreatedUser = người đang đăng nhập (R-01-02-15, A-59); <c>HotelId</c> do repository gán (R-01-02-17).
    /// [Side-effect] Ghi <c>dbo.GuestClass</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu).
    /// </remarks>
    public async Task<APIResponse<GuestClassDTO>> Create(CreateGuestClassCommand model, CancellationToken ct = default)
    {
        try
        {
            var dup = await DuplicateValidator.ValidateFields<GuestClass>(
                _repository,
                (x => x.Code, model.Code, "Mã hạng khách", null),
                (x => x.Name, model.Name, "Tên hạng khách", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-01-02-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<GuestClassDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeCreateValidateAsync(model);
            if (customError != null) return customError;

            var data = _mapper.Map<GuestClass>(model);
            data.Note = NormalizeNote(model.Note);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            await BeforeCreateMutateAsync(model, data);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-01-02-16).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            await AfterCreateAsync(data);

            return APIResponseWith<GuestClassDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<GuestClassDTO>(ex, MSG_DUPLICATE, "Mã hạng khách", model.Code, "Tên hạng khách", model.Name);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<GuestClassDTO>(ex); }
    }

    /// <summary>Sửa hạng khách.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] NOT_FOUND / khách sạn khác (403) TRƯỚC mọi kiểm khác; kiểm trùng TRONG khách sạn, LOẠI TRỪ chính bản ghi (R-01-02-5); không trường nào bị khoá, kể cả Mã (R-01-02-6), <c>HotelId</c> không đổi (R-01-02-17). KHÔNG đòi cờ xác nhận khi Status đổi true → false — cảnh báo M4 là của giao diện (decisions #6, PRD 5.5).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-01-02-15) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<GuestClassDTO>> Edit(EditGuestClassCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Lệnh sửa KHÔNG có mặc định cho Status (khác lệnh thêm): thiếu trường ⇒ từ chối, KHÔNG lặng lẽ bật lại bản ghi đang Ngừng sử dụng.
            // Lớp chặn thứ nhất là [Required] của lệnh (MVC); đây là chốt thứ hai cho nơi gọi thẳng dịch vụ mà không qua MVC.
            if (model.Status is null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditGuestClassCommand.Status));
            // [Guard] Cờ Nổi bật cũng KHÔNG có mặc định ở lệnh sửa (A-140, lessons #13): thiếu trường ⇒ từ chối, KHÔNG lặng lẽ tắt cờ. Chốt thứ hai sau [Required] của lệnh.
            if (model.IsHighlighted is null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, "Nổi bật không được để trống", nameof(EditGuestClassCommand.IsHighlighted));
            // [Guard] Thiếu mốc của bản ghi lúc mở hộp ⇒ từ chối, không đọc / ghi (A-140 C2). Chốt thứ hai sau [Required] của lệnh.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            var status = model.Status.Value;              // từ đây CHỈ dùng giá trị đã kiểm
            var highlighted = model.IsHighlighted.Value;

            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403 (R-01-02-17)
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (PRD 9.7).
            if (existing == null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Mốc lệch theo tick ⇒ ERR-STATE (A-140 C2): người khác đã sửa hạng sau lúc mở hộp — KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất.
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return CatalogEditStamp.StateChanged<GuestClassDTO>();

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-01-02-6, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<GuestClassDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;

            var dup = await DuplicateValidator.ValidateFields<GuestClass>(
                _repository,
                (x => x.Code, model.Code, "Mã hạng khách", model.Id),
                (x => x.Name, model.Name, "Tên hạng khách", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC (loại trừ chính nó) → từ chối, không ghi (R-01-02-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<GuestClassDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeEditValidateAsync(model, existing);
            if (customError != null) return customError;

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model, highlighted, status);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (decisions #17).
            if (changeLines.Count == 0)
                return APIResponseWith<GuestClassDTO>.StatusOk(await ToDtoAsync(existing));

            _mapper.Map(model, existing);
            existing.Note = NormalizeNote(model.Note);
            existing.IsHighlighted = highlighted;   // giá trị ĐÃ kiểm — không phó mặc bộ ánh xạ cho bool? → bool
            existing.Status = status;
            existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // luôn > mốc cũ (khoá lạc quan)
            existing.UpdatedUser = _currentUser.UserId;

            await BeforeEditMutateAsync(model, existing);

            _repository.Update(existing);
            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch; dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            await AfterEditAsync(existing);

            return APIResponseWith<GuestClassDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa ghi (ERR-STATE) hoặc vừa xoá ("không còn", PRD 9.7) — giao dịch đã huỷ, kể cả dòng nhật ký.
            return await ConcurrencyReplyAsync(model.Id, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Hai request cùng ghi trùng Mã / Tên, cả hai qua bước kiểm trước ⇒ chỉ mục duy nhất chặn: trả câu + khoá trường ("Code" / "Name") theo TÊN chỉ mục để giao diện đặt lỗi dưới đúng ô (A-145).
            return CatalogUniqueViolation.Reply<GuestClassDTO>(ex, MSG_DUPLICATE, "Mã hạng khách", model.Code, "Tên hạng khách", model.Name);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<GuestClassDTO>(ex); }
    }

    /// <summary>Xoá THẬT một hạng khách khi không còn khách tham chiếu.</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng"; hạng của khách sạn khác ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>Customer.GuestClassId</c> của khách sạn NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; &gt; 0 ⇒ CHẶN, giữ bản ghi (R-01-02-9, R-01-02-13, PRD 9.10). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-01-02-4).
    /// Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.10].
    /// [Side-effect] Xoá dòng <c>dbo.GuestClass</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<GuestClassDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.7).
            if (entity == null)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (PRD 9.10, A-140 C3, lessons #26): khoá khoảng đọc tới khi commit nên khách gán hạng chen vào giữa lúc đếm và lúc xoá bị chặn;
            // còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa hạng khách: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn khách tham chiếu → chặn xoá, giữ bản ghi (R-01-02-9); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<GuestClassDTO>.WithMessage(false, $"Không thể xoá vì đã có {referenced} bản ghi khác sử dụng");

            await AfterDeleteAsync(entity);

            return _response.StatusOk<GuestClassDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: người khác vừa sửa (ERR-STATE, không xoá) hoặc vừa xoá ("không còn", PRD 9.7).
            return await ConcurrencyReplyAsync(id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không coi là lỗi hệ thống.
            _logger.LogInformation("Deadlock khi xoá hạng khách {GuestClassId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<GuestClassDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<GuestClassDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HOOKS (Tier 2 — mặc định no-op; ghi đè ở lớp con)
    // ──────────────────────────────────────────

    /// <summary>Hook kiểm tra tuỳ biến trước khi thêm — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<GuestClassDTO>?> BeforeCreateValidateAsync(CreateGuestClassCommand model)
        => Task.FromResult<APIResponse<GuestClassDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi thêm.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="data">Entity sắp lưu.</param>
    protected virtual Task BeforeCreateMutateAsync(CreateGuestClassCommand model, GuestClass data) => Task.CompletedTask;

    /// <summary>Hook sau khi thêm thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    protected virtual Task AfterCreateAsync(GuestClass data) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi sửa — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="existing">Entity hiện có (chưa đổi).</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<GuestClassDTO>?> BeforeEditValidateAsync(EditGuestClassCommand model, GuestClass existing)
        => Task.FromResult<APIResponse<GuestClassDTO>?>(null);

    /// <summary>Hook chỉnh dữ liệu trước khi lưu khi sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="data">Entity đã ánh xạ, sắp lưu.</param>
    protected virtual Task BeforeEditMutateAsync(EditGuestClassCommand model, GuestClass data) => Task.CompletedTask;

    /// <summary>Hook sau khi sửa thành công.</summary>
    /// <param name="data">Entity đã lưu.</param>
    protected virtual Task AfterEditAsync(GuestClass data) => Task.CompletedTask;

    /// <summary>Hook kiểm tra tuỳ biến trước khi xoá — trả phản hồi lỗi để dừng, <c>null</c> để cho qua.</summary>
    /// <param name="id">Id cần xoá.</param>
    /// <param name="existing">Entity hiện có.</param>
    /// <returns><c>null</c> = hợp lệ.</returns>
    protected virtual Task<APIResponse<GuestClassDTO>?> BeforeDeleteValidateAsync(int id, GuestClass existing)
        => Task.FromResult<APIResponse<GuestClassDTO>?>(null);

    /// <summary>Hook sau khi xoá thành công.</summary>
    /// <param name="data">Entity đã xoá.</param>
    protected virtual Task AfterDeleteAsync(GuestClass data) => Task.CompletedTask;

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    /// <summary>
    /// Hàm làm gì: dịch <see cref="DbUpdateConcurrencyException"/> (UPDATE / DELETE chạm 0 dòng vì <c>UpdatedDate</c> là concurrency token — A-140 C2) thành câu cho người dùng: hàng CÒN ⇒ người khác vừa ghi ⇒ ERR-STATE;
    /// hàng MẤT ⇒ đã bị xoá ⇒ "Dữ liệu không tồn tại" (PRD 9.7). Tham số: <paramref name="id"/> — Id hạng; <paramref name="ct"/> — token huỷ. Trả về: phong bì lỗi. Tác dụng phụ: một lần đọc CSDL, một dòng log kỹ thuật.
    /// </summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phong bì lỗi.</returns>
    private async Task<APIResponse<GuestClassDTO>> ConcurrencyReplyAsync(int id, CancellationToken ct)
    {
        var stillThere = await _repository.ExistsAsync(id, ct);
        _logger.LogInformation("Hạng khách {GuestClassId} đổi / mất khi lưu (người khác vừa ghi) — còn: {StillThere}.", id, stillThere);
        return stillThere ? CatalogEditStamp.StateChanged<GuestClassDTO>() : APIResponseWith<GuestClassDTO>.WithMessage(false, ResponseMessages.NotFound);
    }

    /// <summary>
    /// Hàm làm gì: ghi chú rỗng / toàn khoảng trắng coi như KHÔNG có ghi chú (lưu NULL) để so sánh "đổi hay không" không lệch giữa "" và NULL [AI-PROPOSED].
    /// </summary>
    /// <param name="note">Ghi chú client gửi.</param>
    /// <returns><c>null</c> khi trống, ngược lại nguyên văn.</returns>
    private static string? NormalizeNote(string? note)
        => string.IsNullOrWhiteSpace(note) ? null : note;

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="GuestClassDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<GuestClassDTO> ToDtoAsync(GuestClass entity)
    {
        var dto = _mapper.Map<GuestClassDTO>(entity);
        await _userMapping.MapUserObjectAsync<GuestClassDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu hạng khách theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <see cref="Delete"/> (đếm lại ở máy chủ).
    /// Hiện chỉ <c>Customer.GuestClassId</c> (R-01-02-13); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT dòng ở đây.
    /// Đếm qua repository CÓ PHẠM VI nên chỉ trong khách sạn của vai trò — đúng vì khách chỉ được gán hạng CÙNG khách sạn (R-01-02-18, R-03-03-16).
    /// </summary>
    /// <param name="guestClassId">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có Count &gt; 0.</returns>
    private async Task<List<GuestClassReferenceCountDTO>> CountReferenceItemsAsync(int guestClassId, CancellationToken ct)
    {
        var items = new List<GuestClassReferenceCountDTO>();
        var customers = await _customerRepository.CountAsync(x => x.GuestClassId == guestClassId, ct);
        if (customers > 0)
            items.Add(new GuestClassReferenceCountDTO { TableName = ReferenceTableCustomer, Count = customers });
        return items;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, (Ghi chú), Nổi bật, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(GuestClass data)
    {
        var lines = new List<string>
        {
            $"Mã: (trống) → {ChangeLogText.Quote(data.Code)}",
            $"Tên: (trống) → {ChangeLogText.Quote(data.Name)}",
        };
        if (!string.IsNullOrEmpty(data.Note))
            lines.Add($"Ghi chú: (trống) → {ChangeLogText.Quote(data.Note)}");
        lines.Add($"Nổi bật: (trống) → {ChangeLogText.FlagText(data.IsHighlighted, "Có", "Không")}");
        lines.Add($"Trạng thái: (trống) → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (Mã, Tên, Ghi chú mới).</param>
    /// <param name="highlighted">Nổi bật mới — giá trị ĐÃ kiểm khác null.</param>
    /// <param name="status">Trạng thái mới — giá trị ĐÃ kiểm khác null.</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(GuestClass before, EditGuestClassCommand after, bool highlighted, bool status)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        var oldNote = NormalizeNote(before.Note);
        var newNote = NormalizeNote(after.Note);
        if (!string.Equals(oldNote, newNote, StringComparison.Ordinal))
            lines.Add($"Ghi chú: {ChangeLogText.Quote(oldNote)} → {ChangeLogText.Quote(newNote)}");
        if (before.IsHighlighted != highlighted)
            lines.Add($"Nổi bật: {ChangeLogText.FlagText(before.IsHighlighted, "Có", "Không")} → {ChangeLogText.FlagText(highlighted, "Có", "Không")}");
        if (before.Status != status)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }
}
