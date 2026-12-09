using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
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

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của mức thuế phí (MOD-02 · F-02-13) — danh mục THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-02-13-1, A-83, A-84) nhờ repository có phạm vi (<c>HotelScopedRepository</c>); dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (nạp bản ghi có phạm vi rồi cập nhật THEO DÕI + <c>SaveChangesAsync</c>), KHÔNG cache danh mục (A-84 mục 4).
/// <para>Phần ghi (tệp này): Create / Edit / Delete — kiểm Loại (<c>Enum.IsDefined</c>), miền Mức THEO Loại (<see cref="TaxAndServiceChargeRules.ValidatePercentage"/>: Tax 0 / 5 / 8 / 10, ServiceCharge 0–100 ≤ 2 chữ số thập phân), chặn mức đang là MẶC ĐỊNH của khách sạn
/// (DEFAULT_LEVEL_LOCKED — R-02-13-10: không xoá / ngừng / đổi Loại hay Mức), kiểm trùng CẶP (Loại, Mức) TRONG khách sạn (R-02-13-6), nhật ký một dòng mỗi trường (A-67). KHÔNG đếm tham chiếu: số tham chiếu luôn 0 (R-02-13-8).
/// Phần đọc: <c>TaxAndServiceChargeService.Read.cs</c>; thao tác hàng loạt: <c>TaxAndServiceChargeService.Batch.cs</c>; hàm dùng chung: <c>TaxAndServiceChargeService.Helpers.cs</c>. Export dùng <c>SearchPagedAsync</c>; Import đi qua <c>TaxAndServiceChargeImportService</c> → <see cref="Create"/>.</para>
/// Phụ thuộc: <see cref="ITaxAndServiceChargeRepository"/>, <see cref="IHotelRepository"/> (CHỈ ĐỌC hai cột mặc định của khách sạn đang làm việc), <see cref="IHotelContext"/>, <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class TaxAndServiceChargeService : ITaxAndServiceChargeService
{
    /// <summary>Cỡ trang mặc định khi client không gửi — số lấy từ <c>model.yaml root.listStandard.pageSize.default</c> (R-02-13-15).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa — số lấy từ <c>model.yaml root.listStandard.pageSize.max</c> (R-02-13-15).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô — = cỡ trang tối đa (chỉ chọn trong trang hiện tại; <c>model.yaml root.batchActions.maxBatchSize</c>, R53.G).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Mã lỗi từng dòng của thao tác hàng loạt khi dòng là mức mặc định của khách sạn (R-02-13-10).</summary>
    private const string CodeDefaultLocked = "DEFAULT_LEVEL_LOCKED";

    /// <summary>Danh sách cột cho phép sắp xếp (model.yaml search.sortableFields) — cột ngoài danh sách rơi về thứ tự mặc định (Loại rồi Mức tăng dần), không báo lỗi.</summary>
    private static readonly string[] _sortableFields = ["Id", "Type", "Percentage", "Status", "CreatedDate", "UpdatedDate"];

    private readonly ILogger _logger;
    private readonly ITaxAndServiceChargeRepository _repository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository mức thuế phí có phạm vi, repository khách sạn chỉ đọc, ngữ cảnh khách sạn, nhật ký thao tác, ánh xạ, người dùng hiện tại, giao dịch, thao tác hàng loạt, gắn người tạo / sửa).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository mức thuế phí (có phạm vi khách sạn).</param>
    /// <param name="hotelRepository">Repository khách sạn — chỉ đọc hai cột mặc định.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request (suy từ vai trò — A-83).</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi / ánh xạ phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public TaxAndServiceChargeService(
        ILogger<TaxAndServiceChargeService> logger,
        ITaxAndServiceChargeRepository repository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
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
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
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

    /// <summary>Thêm mức thuế phí mới (cũng là đường ghi mỗi dòng của Nhập Excel).</summary>
    /// <param name="model">Dữ liệu thêm (KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; hoặc lỗi Loại / Mức ngoài miền / trùng cặp.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: Loại có + trong miền (<c>Enum.IsDefined</c>, R-02-13-2) → Mức có + trong miền THEO Loại (R-02-13-3/4/11) → trùng cặp (Loại, Mức) TRONG khách sạn của vai trò, kể cả Ngừng sử dụng (R-02-13-6; <c>AnyAsync</c> trên repository có phạm vi).
    /// <c>HotelId</c> do <c>HotelScopedRepository.AddAsync</c> gán từ ngữ cảnh khách sạn (giá trị nào khác bị bỏ — R-02-13-1); đơn vị chưa gán khách sạn ⇒ <c>HotelContextRequiredException</c> (fail-closed, 400). Điền CreatedDate / CreatedUser = người đang đăng nhập (R-02-13-13, A-59).
    /// [Side-effect] Ghi <c>dbo.TaxAndServiceCharge</c> + MỘT dòng <c>adm.Log</c> mỗi trường (A-67) trong CÙNG giao dịch (khoá chỉ có sau lần lưu đầu); KHÔNG cache danh mục, KHÔNG phát sự kiện.
    /// </remarks>
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Create(CreateTaxAndServiceChargeCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Loại / Mức bắt buộc + trong miền, KHÔNG lặng lẽ thành mặc định (R-02-13-2/3/4; lessons #13). Giá trị số ngoài miền vẫn giải mã được từ JSON nên phải kiểm tường minh.
            var invalid = ValidateInput(model.Type, model.Percentage, nameof(CreateTaxAndServiceChargeCommand.Type), nameof(CreateTaxAndServiceChargeCommand.Percentage));
            if (invalid != null)
                return invalid;

            var type = model.Type!.Value;
            var percentage = TaxAndServiceChargeRules.Normalize(model.Percentage!.Value);

            // [Guard] Trùng cặp (Loại, Mức) với bản ghi bất kỳ CỦA KHÁCH SẠN (kể cả Ngừng sử dụng) → từ chối dưới ô Mức, không ghi (R-02-13-6).
            if (await _repository.AnyAsync(x => x.Type == type && x.Percentage == percentage, ct))
                return DuplicateResponse();

            var data = new TaxAndServiceCharge { Type = type, Percentage = percentage, Status = model.Status };
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + các dòng nhật ký = nhiều commit → bọc giao dịch (luật L1, R-02-13-14). HotelId do repository gán trong AddAsync.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                foreach (var line in BuildCreateLogLines(data))
                    await _logService.AddLogAsync(data.Id, line);
            }, cancellationToken: ct);

            return APIResponseWith<TaxAndServiceChargeDTO>.StatusOk(await ToDtoAsync(data, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return DuplicateResponse();
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TaxAndServiceChargeDTO>(ex); }
    }

    /// <summary>Sửa mức thuế phí.</summary>
    /// <param name="model">Dữ liệu sửa (Id + Loại + Mức + Trạng thái; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu; "Dữ liệu không tồn tại"; hoặc lỗi Loại / Mức / trùng cặp / DEFAULT_LEVEL_LOCKED.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm (api.yaml Edit): NOT_FOUND (bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, R-02-13-1) → mốc <c>ExpectedUpdatedDate</c> (thiếu ⇒ từ chối; lệch ⇒ ERR-STATE, <c>Field = ExpectedUpdatedDate</c> — A-140 C2) → định dạng (bắt buộc Loại / Mức / Trạng thái) → miền Loại → miền Mức THEO Loại (R-02-13-3/4/11)
    /// → mức LÀ MẶC ĐỊNH của khách sạn mà đổi Loại / Mức hoặc tắt Trạng thái ⇒ DEFAULT_LEVEL_LOCKED dưới ô bị chặn (R-02-13-10) → trùng cặp LOẠI TRỪ chính bản ghi (R-02-13-6). Bước mặc định + trùng cặp + ghi chạy TRONG MỘT giao dịch SERIALIZABLE (đọc lại Hotel ngay trước khi ghi — A-145); nạn nhân bế tắc 1205 ⇒ <c>ResponseMessages.ConcurrentWrite</c>, không ghi.
    /// Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67 «một dòng mỗi trường đổi»); bật lại Trạng thái của mức mặc định KHÔNG bị chặn. <c>HotelId</c> không bao giờ đổi (lệnh không mang). Dịch vụ đã dùng mức cũ giữ nguyên số phần trăm đã lưu (R-02-13-8).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser (R-02-13-13) + MỘT dòng <c>adm.Log</c> "trường: cũ → mới" cho mỗi trường đổi (A-67) cùng giao dịch, dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Edit(EditTaxAndServiceChargeCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] NOT_FOUND / khách sạn khác TRƯỚC mọi kiểm định dạng: bản ghi khách sạn khác ⇒ HotelAccessDeniedException (403), không còn ⇒ "Dữ liệu không tồn tại".
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED — GetByIdAsync mặc định AsNoTracking
            if (existing == null)
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.NotFound);

            // [Guard] Khoá lạc quan (A-140 C2 — mức thuế phí ảnh hưởng TIỀN, CatalogEditStamp): thiếu mốc ⇒ từ chối; mốc lệch (người khác đã đổi Loại / Mức / Trạng thái từ lúc mở hộp) ⇒ ERR-STATE, không ghi — giao diện nạp lại.
            if (model.ExpectedUpdatedDate is null)
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, model.ExpectedUpdatedDate.Value))
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

            // [Guard] Status / Type / Percentage là nullable BẮT BUỘC ở lệnh sửa (không mặc định — lessons #13): thiếu ⇒ từ chối, KHÔNG ánh xạ null → giá trị mặc định lặng lẽ.
            // Đường API đã bị chặn bởi [Required] ở lệnh; guard này che đường gọi trực tiếp dịch vụ (không qua MVC).
            if (model.Status is null)
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, "Trạng thái không được để trống", nameof(EditTaxAndServiceChargeCommand.Status));
            var invalid = ValidateInput(model.Type, model.Percentage, nameof(EditTaxAndServiceChargeCommand.Type), nameof(EditTaxAndServiceChargeCommand.Percentage));
            if (invalid != null)
                return invalid;

            var type = model.Type!.Value;
            var percentage = TaxAndServiceChargeRules.Normalize(model.Percentage!.Value);
            var status = model.Status.Value;

            // Chụp thay đổi TRƯỚC khi ánh xạ đè lên entity (cần giá trị cũ để ghi "cũ → mới").
            var changeLines = BuildChangeLines(existing, type, percentage, status);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký, trả bản ghi hiện có (A-67).
            if (changeLines.Count == 0)
                return APIResponseWith<TaxAndServiceChargeDTO>.StatusOk(await ToDtoAsync(existing, ct));

            var retypes = type != existing.Type;
            var repercents = percentage != existing.Percentage;
            var deactivates = existing.Status && !status;

            // Kiểm mặc định + ghi trong MỘT giao dịch: vi phạm DEFAULT_LEVEL_LOCKED thì trả lỗi, không ghi gì (giao dịch trống). Nhiều dòng nhật ký, mỗi AddLogAsync tự lưu → dòng nhật ký đứng TRƯỚC SaveChanges cuối (luật L1).
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<TaxAndServiceChargeDTO>?>(async () =>
            {
                var locked = await CheckEditLockAsync(existing, retypes, repercents, deactivates, ct);
                if (locked != null) return locked;

                // [Guard] Trùng cặp (Loại, Mức) với bản ghi KHÁC của khách sạn (loại trừ chính nó) — chỉ cần khi cặp đổi (R-02-13-6).
                if ((retypes || repercents) && await _repository.AnyAsync(x => x.Id != existing.Id && x.Type == type && x.Percentage == percentage, ct))
                    return DuplicateResponse();

                var nextStamp = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);
                existing.Type = type;
                existing.Percentage = percentage;
                existing.Status = status;
                existing.UpdatedDate = nextStamp;
                existing.UpdatedUser = _currentUser.UserId;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (A-145, dev chốt — ảnh hưởng TIỀN): hàng Hotel vừa đọc ở CheckEditLockAsync bị khoá tới khi commit; phía Hotel Edit đọc lại mức TRONG giao dịch SERIALIZABLE trước khi đặt mặc định
                                                     // ⇒ hai lượt chen nhau thì một bên chờ hoặc là nạn nhân bế tắc 1205 (⇒ ConcurrentWrite), không bao giờ «mặc định của khách sạn trỏ mức vừa tắt / đổi».

            if (blocked != null)
                return blocked;

            return APIResponseWith<TaxAndServiceChargeDTO>.StatusOk(await ToDtoAsync(existing, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // UpdatedDate là concurrency token (TaxAndServiceChargeConfiguration): người khác đã sửa / bật-tắt / xoá giữa lúc nạp và lúc lưu ⇒ UPDATE chạm 0 dòng ⇒ cùng ERR-STATE như lệch mốc (A-140 C2);
            // giao diện nạp lại (đã bị xoá ⇒ GetById báo «Dữ liệu không tồn tại»).
            _logger.LogInformation("Mức thuế phí {LevelId} đã bị đổi / xoá bởi người khác khi lưu — trả ERR-STATE.", model.Id);
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            // Nạn nhân bế tắc 1205 (giao dịch SERIALIZABLE tranh khoá với Hotel Edit / lượt Sửa khác): SQL Server ĐÃ rollback, không ghi gì ⇒ «thử lại», không phải lỗi hệ thống (A-145).
            _logger.LogInformation("Deadlock khi sửa mức thuế phí {LevelId} — giao dịch đã huỷ, báo người dùng thử lại.", model.Id);
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return DuplicateResponse();
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TaxAndServiceChargeDTO>(ex); }
    }

    /// <summary>Xoá THẬT một mức thuế phí (số tham chiếu luôn 0 — R-02-13-8).</summary>
    /// <param name="id">Id mức.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá; "Dữ liệu không tồn tại"; hoặc DEFAULT_LEVEL_LOCKED khi là mức mặc định của khách sạn.</returns>
    /// <remarks>
    /// [Rule] KHÔNG đếm tham chiếu (không có khoá ngoại tới bảng này; dịch vụ lưu SỐ phần trăm). Mức LÀ MẶC ĐỊNH của khách sạn (đọc Hotel NGAY TRƯỚC khi xoá, trong cùng giao dịch SERIALIZABLE — A-140 C3) ⇒ CHẶN, giữ bản ghi (R-02-13-10).
    /// Bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Không xoá mềm, không cascade. DELETE chạm 0 dòng ⇒ đọc lại: còn ⇒ ERR-STATE, mất ⇒ «Dữ liệu không tồn tại»; nạn nhân bế tắc 1205 ⇒ ConcurrentWrite (A-145).
    /// [Side-effect] Xoá dòng <c>dbo.TaxAndServiceCharge</c> + một dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).
    /// </remarks>
    public async Task<APIResponse<TaxAndServiceChargeDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED để xoá; khách sạn khác ⇒ 403
            // [Guard] Không còn bản ghi để xoá → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.NotFound);

            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<TaxAndServiceChargeDTO>?>(async () =>
            {
                // [Guard] Mức đang là mặc định của khách sạn → chặn xoá, giữ bản ghi (R-02-13-10).
                var (defaultTax, defaultCharge) = await LoadHotelDefaultsAsync(ct);
                if (TaxAndServiceChargeRules.IsHotelDefault(entity.Type, entity.Percentage, defaultTax, defaultCharge))
                    return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, TaxAndServiceChargeRules.DefaultLockedMessage(entity.Type));

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, $"Xóa mức thuế phí: {entity.Type.ToDisplayName()} {TaxAndServiceChargeRules.FormatPercentage(entity.Percentage)}%");
                await _repository.SaveChangesAsync(ct);
                return null;
            }, IsolationLevel.Serializable, ct);   // SERIALIZABLE (lessons #26, A-140 C3): hàng Hotel vừa đọc bị khoá tới khi commit — đổi mức mặc định của khách sạn không chen được giữa lúc kiểm và lúc xoá

            if (blocked != null)
                return blocked;

            return _response.StatusOk<TaxAndServiceChargeDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh M5)
        }
        catch (DbUpdateConcurrencyException)
        {
            // DELETE chạm 0 dòng: hàng đã bị xoá (mục tiêu đã đạt — «không còn») HOẶC người khác vừa sửa (UpdatedDate là concurrency token) ⇒ hàng còn ⇒ ERR-STATE, không xoá.
            _logger.LogInformation("Mức thuế phí {LevelId} đã bị đổi / xoá bởi người khác khi xoá.", id);
            return await _repository.AnyAsync(x => x.Id == id, CancellationToken.None)
                ? APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage)
                : APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex))
        {
            // Nạn nhân bế tắc 1205 của giao dịch SERIALIZABLE (A-145): SQL Server ĐÃ rollback, bản ghi còn nguyên ⇒ «thử lại», không phải lỗi hệ thống.
            _logger.LogInformation("Deadlock khi xoá mức thuế phí {LevelId} — giao dịch đã huỷ, báo người dùng thử lại.", id);
            return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TaxAndServiceChargeDTO>(ex); }
    }

    /// <summary>Hàm làm gì: có phải nạn nhân bế tắc 1205 không (dùng <see cref="SqlConcurrencyErrors.IsDeadlock"/> của lõi — kể cả khi bị bọc trong <c>DbUpdateException</c>); huỷ request KHÔNG tính. Tham số: <paramref name="ex"/> — ngoại lệ bắt được. Trả về: true ⇒ báo ConcurrentWrite. Tác dụng phụ: không.</summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    /// <returns>Là nạn nhân bế tắc.</returns>
    private static bool IsDeadlockVictim(Exception ex) => ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex);
}
