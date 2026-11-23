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
/// Dịch vụ nghiệp vụ của ghi chú nâng cao (MOD-01 · F-01-05, module #4) — danh mục DÙNG CHUNG, KHÔNG có <c>HotelId</c> (BR-M01-015, A-10, R-01-05-17): repository thường, được cache danh mục lõi (<c>categoryData.AdvancedNotes</c>).
/// <para>Luồng (chia partial: <c>.Read.cs</c> đọc · <c>.Batch.cs</c> thao tác hàng loạt · <c>.Helpers.cs</c> hook + hàm dùng chung): SearchPaged / Count (lọc Mã · Tên · Loại kể cả «Chưa phân loại» · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng ở lệnh, kiểm miền Loại,
/// kiểm trùng Mã / Tên không phân biệt hoa thường kể cả Ngừng sử dụng, kiểm toán, nhật ký một dòng mỗi trường — A-67, vá cache danh mục; KHÔNG có luật xác nhận đổi tên)
/// → Delete (đếm lại tham chiếu <c>RoomAdvancedNote.AdvancedNoteId</c> trong cùng giao dịch xoá, &gt; 0 thì chặn — R-01-05-9/11) · CountReferences / CountReferencesBatch (đếm trước cho giao diện — R-01-05-8/9/23)
/// · BatchDelete / BatchActivate / BatchDeactivate (R-01-05-21…23; nhật ký lô = MỘT dòng tổng kết do <c>BatchActionExecutor</c> ghi). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22).</para>
/// Phụ thuộc: <see cref="IAdvancedNoteRepository"/>, <see cref="IRoomAdvancedNoteRepository"/> (CHỈ ĐỌC để đếm), <see cref="ICategoryCacheService{T}"/> (gói categoryData <c>AdvancedNotes</c>), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class AdvancedNoteService : IAdvancedNoteService
{
    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-01-05-18, BR-M01-040; khung mặc định 20).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-01-05-18, BR-M01-040; khung mặc định trần 1000).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Tên bảng hiện trong kết quả đếm tham chiếu — ghi chú nâng cao gắn phòng (<c>RoomAdvancedNote.AdvancedNoteId</c>, DC-12).</summary>
    private const string ReferenceTableRoomAdvancedNote = "RoomAdvancedNote";

    /// <summary>Câu báo khi hai request cùng thêm / sửa trùng Mã hoặc Tên và chỉ mục duy nhất của CSDL chặn (khe hở sau bước kiểm trước — không biết trường nào).</summary>
    private const string MSG_DUPLICATE = "Mã hoặc Tên ghi chú nâng cao đã tồn tại";

    /// <summary>Câu báo Loại ngoài miền {trống, 0, 1} (TYPE_INVALID; R-01-05-10) — hiện dưới ô Loại.</summary>
    private const string MSG_TYPE_INVALID = "Loại không hợp lệ";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Id giảm dần), không báo lỗi.</summary>
    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "Type", "Status", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly IAdvancedNoteRepository _repository;
    private readonly IRoomAdvancedNoteRepository _roomAdvancedNoteRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly ICategoryCacheService<AdvancedNote> _cache;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, cache danh mục, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository ghi chú nâng cao.</param>
    /// <param name="roomAdvancedNoteRepository">Repository ghi chú gắn phòng — chỉ đọc để đếm tham chiếu <c>RoomAdvancedNote.AdvancedNoteId</c>.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="cache">Cache danh mục <c>AdvancedNote</c> (categoryData).</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public AdvancedNoteService(
        ILogger<AdvancedNoteService> logger,
        IAdvancedNoteRepository repository,
        IRoomAdvancedNoteRepository roomAdvancedNoteRepository,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IBatchActionExecutor batchExecutor,
        ICategoryCacheService<AdvancedNote> cache,
        IUserMappingService userMapping)
    {
        _logger = logger;
        _repository = repository;
        _roomAdvancedNoteRepository = roomAdvancedNoteRepository;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _batchExecutor = batchExecutor;
        _cache = cache;
        _userMapping = userMapping;
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm ghi chú nâng cao mới (cũng là đường ghi của «Lưu và tạo mới tiếp» — giao diện gọi cùng hàm này, R-01-05-13).</summary>
    /// <param name="model">Dữ liệu thêm (Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi Loại / trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: miền Loại (<c>Enum.IsDefined</c> khi có giá trị — R-01-05-10) → trùng Mã rồi Tên với MỌI bản ghi (kể cả Ngừng sử dụng), không phân biệt hoa thường → từ chối, không ghi (R-01-05-3/4/5). Loại trống KHÔNG là lỗi. Điền CreatedDate / CreatedUser = người đang đăng nhập (R-01-05-15, A-59).
    /// [Side-effect] Ghi <c>dbo.AdvancedNote</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); vá cache danh mục <c>AdvancedNotes</c>.
    /// </remarks>
    public async Task<APIResponse<AdvancedNoteDTO>> Create(CreateAdvancedNoteCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Loại ngoài miền {trống, 0, 1} → từ chối dưới ô Loại, không ghi (R-01-05-10). Giá trị số ngoài miền vẫn giải mã được từ JSON nên phải kiểm tường minh.
            if (model.Type is { } type && !Enum.IsDefined(type))
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, MSG_TYPE_INVALID, nameof(CreateAdvancedNoteCommand.Type));

            var dup = await DuplicateValidator.ValidateFields<AdvancedNote>(
                _repository,
                (x => x.Code, model.Code, "Mã ghi chú nâng cao", null),
                (x => x.Name, model.Name, "Tên ghi chú nâng cao", null));
            // [Guard] Trùng Mã / Tên với bản ghi bất kỳ (kể cả Ngừng sử dụng, không phân biệt hoa thường) → từ chối, không ghi (R-01-05-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeCreateValidateAsync(model, ct);
            if (customError != null) return customError;

            var data = _mapper.Map<AdvancedNote>(model);
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            await BeforeCreateMutateAsync(model, data, ct);

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-01-05-16).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            await _cache.ExecuteAsync(ECacheAction.Create, data);   // vá gói categoryData.AdvancedNotes (R51); SAU commit KHÔNG truyền ct (R51.ct)

            await AfterCreateAsync(data, ct);

            return APIResponseWith<AdvancedNoteDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }

    /// <summary>Sửa ghi chú nâng cao.</summary>
    /// <param name="model">Dữ liệu sửa (Id + các trường; Mã, Tên đã cắt khoảng trắng ở lệnh).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Loại / trùng Mã / Tên.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: NOT_FOUND → định dạng (Trạng thái bắt buộc) → miền Loại (R-01-05-10) → trùng Mã / Tên LOẠI TRỪ chính bản ghi (R-01-05-5). KHÔNG có luật xác nhận đổi tên; KHÔNG đòi cờ xác nhận khi Status đổi true → false
    /// (kể cả khi còn <c>RoomAdvancedNote</c> tham chiếu) — cảnh báo M4 là của giao diện (decisions #11, R-01-05-8).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-01-05-15) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu; vá cache danh mục.
    /// </remarks>
    public async Task<APIResponse<AdvancedNoteDTO>> Edit(EditAdvancedNoteCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetSingleAsync(false, x => x.Id == model.Id, ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (PRD 9.8).
            if (existing == null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định bật): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ bật lại bản ghi đang Ngừng sử dụng.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditAdvancedNoteCommand.Status));
            // [Guard] Loại ngoài miền {trống, 0, 1} → từ chối dưới ô Loại (R-01-05-10).
            if (model.Type is { } type && !Enum.IsDefined(type))
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, MSG_TYPE_INVALID, nameof(EditAdvancedNoteCommand.Type));

            var dup = await DuplicateValidator.ValidateFields<AdvancedNote>(
                _repository,
                (x => x.Code, model.Code, "Mã ghi chú nâng cao", model.Id),
                (x => x.Name, model.Name, "Tên ghi chú nâng cao", model.Id));
            // [Guard] Trùng Mã / Tên với bản ghi KHÁC (loại trừ chính nó) → từ chối, không ghi (R-01-05-5). Mang theo khoá trường ("Code" / "Name") để FE đặt lỗi dưới đúng ô.
            if (dup != null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(dup.Status, dup.Message, dup.Field);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi ghi.
            var customError = await BeforeEditValidateAsync(model, existing, ct);
            if (customError != null) return customError;

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, model);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 "một dòng mỗi trường đổi").
            if (changeLines.Count == 0)
                return APIResponseWith<AdvancedNoteDTO>.StatusOk(await ToDtoAsync(existing));

            // Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → bọc giao dịch; dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _mapper.Map(model, existing);
                existing.UpdatedDate = AppClock.Now;
                existing.UpdatedUser = _currentUser.UserId;

                await BeforeEditMutateAsync(model, existing, ct);

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            await _cache.ExecuteAsync(ECacheAction.Edit, existing);   // vá gói categoryData.AdvancedNotes (R51); SAU commit KHÔNG truyền ct (R51.ct)

            await AfterEditAsync(existing, ct);

            return APIResponseWith<AdvancedNoteDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ EF ném lỗi đồng thời (kể cả không có [Timestamp]) — với bảng này nghĩa là "không còn" (PRD 9.8).
            _logger.LogInformation("Ghi chú nâng cao {AdvancedNoteId} không còn khi lưu (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", model.Id);
            return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, MSG_DUPLICATE);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }

    /// <summary>Xoá THẬT một ghi chú nâng cao khi không còn <c>RoomAdvancedNote</c> tham chiếu.</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>RoomAdvancedNote.AdvancedNoteId</c> (TOÀN hệ thống) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá; &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-01-05-9, R-01-05-11, PRD 9.7 / 9.11). Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-01-05-4).
    /// Khe hở còn lại (không khoá ngoại vật lý — A-60) chấp nhận [AI-PROPOSED, PRD 9.11].
    /// [Side-effect] Xoá dòng <c>dbo.AdvancedNote</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu); vá cache danh mục.
    /// </remarks>
    public async Task<APIResponse<AdvancedNoteDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetSingleAsync(false, x => x.Id == id, ct);   // TRACKED để xoá
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.8).
            if (entity == null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity, ct);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch (PRD 9.11): còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa ghi chú nâng cao: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, cancellationToken: ct);

            // [Guard] Còn RoomAdvancedNote tham chiếu → chặn xoá, giữ bản ghi (R-01-05-9); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, InUseMessage(referenced));

            await _cache.ExecuteAsync(ECacheAction.Delete, entity);   // vá gói categoryData.AdvancedNotes (R51); SAU commit KHÔNG truyền ct (R51.ct)

            await AfterDeleteAsync(entity, ct);

            return _response.StatusOk<AdvancedNoteDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá bởi người khác giữa lúc nạp và lúc xoá ⇒ DELETE chạm 0 dòng ⇒ EF ném lỗi đồng thời (kể cả không có [Timestamp]) — mục tiêu đã đạt: "không còn" (PRD 9.8).
            _logger.LogInformation("Ghi chú nâng cao {AdvancedNoteId} không còn khi xoá (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id);
            return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }
}
