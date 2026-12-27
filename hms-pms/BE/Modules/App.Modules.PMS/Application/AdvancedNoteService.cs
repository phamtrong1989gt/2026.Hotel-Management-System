using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using System.Data;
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
/// Dịch vụ nghiệp vụ của ghi chú nâng cao (MOD-01 · F-01-05, module #4) — danh mục THEO KHÁCH SẠN (A-97): <c>HotelId</c> do repository gán / lọc theo vai trò (A-83, A-84); bản ghi khách sạn khác gọi theo Id ⇒ 403 (R-01-05-17). KHÔNG cache danh mục (A-84 mục 4).
/// <para>Luồng (chia partial: <c>.Read.cs</c> đọc · <c>.Batch.cs</c> thao tác hàng loạt · <c>.Helpers.cs</c> hook + hàm dùng chung): SearchPaged / Count (lọc Mã · Tên · Loại kể cả «Chưa phân loại» · Trạng thái) → GetById → Create / Edit (cắt khoảng trắng ở lệnh, kiểm miền Loại,
/// kiểm trùng Mã / Tên TRONG khách sạn không phân biệt hoa thường kể cả Ngừng sử dụng, kiểm toán, nhật ký một dòng mỗi trường — A-67; KHÔNG có luật xác nhận đổi tên)
/// → Delete (đếm lại tham chiếu <c>RoomAdvancedNote.AdvancedNoteId</c> trong cùng giao dịch xoá, &gt; 0 thì chặn — R-01-05-9/11) · CountReferences / CountReferencesBatch (đếm trước cho giao diện — R-01-05-8/9/23)
/// · BatchDelete / BatchActivate / BatchDeactivate (R-01-05-21…23; nhật ký lô = MỘT dòng tổng kết do <c>BatchActionExecutor</c> ghi). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22).</para>
/// Phụ thuộc: <see cref="IAdvancedNoteRepository"/> (có phạm vi khách sạn), <see cref="IRoomAdvancedNoteRepository"/> (CHỈ ĐỌC để đếm), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class AdvancedNoteService : IAdvancedNoteService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("RoomAdvancedNote", "AdvancedNoteId")];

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
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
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
    /// [Rule] Thứ tự kiểm: miền Loại (<c>Enum.IsDefined</c> khi có giá trị — R-01-05-10) → trùng Mã rồi Tên với MỌI bản ghi CỦA KHÁCH SẠN (kể cả Ngừng sử dụng), không phân biệt hoa thường → từ chối, không ghi (R-01-05-3/4/5); khách sạn khác được dùng cùng Mã / Tên. Loại trống KHÔNG là lỗi. <c>HotelId</c> do repository gán từ vai trò (R-01-05-17). Điền CreatedDate / CreatedUser = người đang đăng nhập (R-01-05-15, A-59).
    /// [Side-effect] Ghi <c>dbo.AdvancedNote</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu).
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
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; ERR-STATE (<c>Field = ExpectedUpdatedDate</c>); hoặc lỗi Loại / trùng Mã / Tên; bản ghi khách sạn khác ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Lệnh Sửa là GHI ĐÈ ĐẦY ĐỦ (PUT): <c>Type</c> trống = đặt lại «Chưa phân loại» (api.yaml Edit). Thứ tự kiểm: NOT_FOUND / khách sạn khác (403) → định dạng (Trạng thái, mốc <c>ExpectedUpdatedDate</c> bắt buộc) →
    /// mốc = <c>UpdatedDate ?? CreatedDate</c> theo tick, lệch ⇒ ERR-STATE không ghi (A-140 C2; <c>UpdatedDate</c> là concurrency token nên ghi chen giữa lúc nạp và lúc lưu cũng ra ERR-STATE) → miền Loại (R-01-05-10) → trùng Mã / Tên TRONG khách sạn, LOẠI TRỪ chính bản ghi (R-01-05-5); <c>HotelId</c> không đổi (R-01-05-17). KHÔNG có luật xác nhận đổi tên; KHÔNG đòi cờ xác nhận khi Status đổi true → false
    /// (kể cả khi còn <c>RoomAdvancedNote</c> tham chiếu) — cảnh báo M4 là của giao diện (decisions #11, R-01-05-8).
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có [AI-PROPOSED: A-67 "một dòng mỗi trường đổi"].
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-01-05-15) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<AdvancedNoteDTO>> Edit(EditAdvancedNoteCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403 (R-01-05-17)
            // [Guard] Không còn bản ghi để sửa → "Dữ liệu không tồn tại" (PRD 9.8).
            if (existing == null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Status là nullable BẮT BUỘC ở lệnh sửa (không mặc định — chỉ lệnh THÊM mới mặc định bật): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ bật lại bản ghi đang Ngừng sử dụng.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditAdvancedNoteCommand.Status));
            // [Guard] Mốc khoá lạc quan BẮT BUỘC (A-140 C2) — như Status: API đã chặn bằng [Required], guard che đường gọi thẳng dịch vụ.
            if (model.ExpectedUpdatedDate is not { } expected)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            // [Guard] Người khác đã ghi (Sửa / bật-tắt hàng loạt) từ lúc mở hộp → ERR-STATE, không ghi (A-140 C2; so theo tick).
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, expected))
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-01-05-6, dev 2026-12-09): lệnh mang Mã khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, KHÔNG ghi gì.
            var codeLocked = CatalogCodeLock.Check<AdvancedNoteDTO>(existing.Code, model.Code);
            if (codeLocked != null)
                return codeLocked;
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
                var stamp = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc mới LUÔN lớn hơn mốc cũ (khoá lạc quan, A-140 C2)
                _mapper.Map(model, existing);
                existing.UpdatedDate = stamp;
                existing.UpdatedUser = _currentUser.UserId;

                await BeforeEditMutateAsync(model, existing, ct);

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            await AfterEditAsync(existing, ct);

            return APIResponseWith<AdvancedNoteDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UPDATE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: hàng bị xoá (PRD 9.8) HOẶC bị người khác ghi chen (A-140 C2) — đọc lại để phân biệt.
            _logger.LogInformation("Ghi chú nâng cao {AdvancedNoteId} đã đổi / không còn khi lưu (người khác ghi chen).", model.Id);
            return await StaleOrGoneAsync(model.Id, CatalogEditStamp.Field, ct);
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
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc "Không thể xoá vì đã có N bản ghi khác sử dụng"; ghi chú của khách sạn khác ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Đếm lại <c>RoomAdvancedNote.AdvancedNoteId</c> của ghi chú (đã xác nhận thuộc khách sạn đang mở — R-01-05-9/11) NGAY TRƯỚC khi xoá, trong cùng giao dịch xoá mức <c>Serializable</c> (khoá khoảng đọc tới khi commit — phòng mới gắn nhãn không chen được giữa lúc đếm và lúc xoá; A-140 C3, lessons #26);
    /// &gt; 0 ⇒ CHẶN, giữ bản ghi (IN_USE — R-01-05-9, R-01-05-11, PRD 9.7 / 9.11). Hai lượt tranh chấp có thể bế tắc ⇒ lượt thua lùi cả lượt (lỗi chung), người dùng làm lại. Không xoá mềm, không cascade; Mã / Tên được dùng lại sau khi xoá thật (R-01-05-4).
    /// [Side-effect] Xoá dòng <c>dbo.AdvancedNote</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<AdvancedNoteDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại" (PRD 9.8).
            if (entity == null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Hook kiểm tra tuỳ biến (Tier 2) — trả lỗi để dừng trước khi xoá.
            var customError = await BeforeDeleteValidateAsync(id, entity, ct);
            if (customError != null) return customError;

            // Đếm lại + xoá trong MỘT giao dịch SERIALIZABLE (PRD 9.11, A-140 C3): còn tham chiếu thì trả tổng, không ghi gì.
            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceItemsAsync(id, ct)).Sum(x => x.Count);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa ghi chú nâng cao: '{entity.Name}' (mã '{entity.Code}')");
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn RoomAdvancedNote tham chiếu → chặn xoá, giữ bản ghi (R-01-05-9); giao dịch trên đã không ghi gì.
            if (referenced > 0)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, InUseMessage(referenced));

            await AfterDeleteAsync(entity, ct);

            return _response.StatusOk<AdvancedNoteDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE ... WHERE UpdatedDate = <mốc đã nạp> chạm 0 dòng: hàng bị xoá (PRD 9.8) hoặc bị người khác sửa chen (A-140 C2) — đọc lại để phân biệt.
            _logger.LogInformation("Ghi chú nâng cao {AdvancedNoteId} đã đổi / không còn khi xoá (người khác ghi chen).", id);
            return await StaleOrGoneAsync(id, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE của Xoá tranh khoá khoảng với lượt ghi khác — A-140 C3): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (review A-140 nhóm 2 mục 5).
            _logger.LogInformation("Deadlock khi xoá ghi chú nâng cao {Id} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }
}
