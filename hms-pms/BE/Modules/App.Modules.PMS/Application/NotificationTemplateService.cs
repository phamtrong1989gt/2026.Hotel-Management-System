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
using PTCore.Persistence.Base;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ mẫu thông báo (MOD-14 · F-14-01) — mẫu THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-14-01-1, A-101, H1) nhờ repository có phạm vi; dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục. Chức năng không gửi thông báo, không ghi <c>NotificationRule</c> / <c>NotificationLog</c> (chỉ đếm).
/// <para>Phần ghi (tệp này): Create / Edit / Delete; phần đọc: <c>NotificationTemplateService.Read.cs</c>; hàng loạt: <c>NotificationTemplateService.Batch.cs</c>; hàm dùng chung: <c>NotificationTemplateService.Helpers.cs</c>.
/// Luật nội dung nằm ở hàm thuần <see cref="NotificationTemplateRules"/>.</para>
/// Phụ thuộc: <see cref="INotificationTemplateRepository"/>, <see cref="INotificationRuleRepository"/> + <see cref="INotificationLogRepository"/> (chỉ đọc để đếm), <see cref="ILogService"/>, <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class NotificationTemplateService : INotificationTemplateService
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("NotificationRule", "TemplateId"), new("NotificationLog", "TemplateId")];

    /// <summary>Cỡ trang mặc định (R-14-01-32, DC-14).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (R-14-01-32).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô (R-14-01-35).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Câu báo trùng Mã trong khách sạn (R-14-01-3).</summary>
    private const string MSG_DUPLICATE = "Mã đã tồn tại";

    /// <summary>Câu báo đổi trường bất biến (IMMUTABLE_FIELD) [AI đề xuất câu chữ].</summary>
    private const string MSG_IMMUTABLE = "Không đổi được Loại thông báo và Kênh của mẫu đã tạo";

    /// <summary>Câu báo sửa đồng thời (R-14-01-17).</summary>
    private const string MSG_CONCURRENT = "Mẫu đã bị người khác sửa, hãy tải lại";

    /// <summary>Câu chặn xoá mẫu đang hoạt động (R-14-01-14).</summary>
    private const string MSG_TEMPLATE_ACTIVE = "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá.";

    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Code", "Name", "TriggerCode", "Channel", "Subject", "IsActive", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly INotificationTemplateRepository _repository;
    private readonly INotificationRuleRepository _ruleRepository;
    private readonly INotificationLogRepository _logRepository;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository mẫu (có phạm vi khách sạn).</param>
    /// <param name="ruleRepository">Repository quy tắc thông báo — chỉ đọc để đếm.</param>
    /// <param name="logRepository">Repository nhật ký gửi — chỉ đọc để đếm.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public NotificationTemplateService(
        ILogger<NotificationTemplateService> logger,
        INotificationTemplateRepository repository,
        INotificationRuleRepository ruleRepository,
        INotificationLogRepository logRepository,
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
        _ruleRepository = ruleRepository;
        _logRepository = logRepository;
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

    /// <summary>Thêm mẫu mới cho khách sạn đang mở.</summary>
    /// <param name="model">Dữ liệu thêm (Mã đã chuẩn hoá, Tên đã cắt khoảng trắng ở lệnh; KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu; lỗi dưới đúng ô; hoặc cảnh báo cần xác nhận (<c>Field = ConfirmMissingOptOut</c>).</returns>
    /// <remarks>
    /// [Rule] Thứ tự: Mã, Tên (R-14-01-2, -4) → loại / kênh (R-14-01-6) → Tiêu đề, Nội dung, biến (R-14-01-7 … -11) → trùng Mã TRONG khách sạn, kể cả mẫu không hoạt động (R-14-01-3) → thiếu <c>{{OptOutText}}</c> mà chưa xác nhận (R-14-01-12).
    /// <c>HotelId</c> do repository có phạm vi gán (R-14-01-1); <c>IsActive</c> bỏ trống = true (R-14-01-13); SMS lưu Tiêu đề NULL.
    /// [Side-effect] Ghi một hàng + MỘT dòng <c>adm.Log</c> cùng giao dịch (R-14-01-29).
    /// </remarks>
    public async Task<APIResponse<NotificationTemplateDTO>> Create(CreateNotificationTemplateCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Thiếu loại / kênh (đường gọi trực tiếp dịch vụ; đường API đã bị [Required] chặn).
            if (model.TriggerCode is not { } trigger || !Enum.IsDefined(trigger))
                return Fail<NotificationTemplateDTO>(NotificationTemplateRules.TriggerMessage, nameof(model.TriggerCode));
            if (model.Channel is not { } channel)
                return Fail<NotificationTemplateDTO>(NotificationTemplateRules.ChannelMessage, nameof(model.Channel));

            var error = NotificationTemplateRules.CheckCode(model.Code)
                        ?? NotificationTemplateRules.CheckName(model.Name)
                        ?? NotificationTemplateRules.CheckContent(trigger, channel, model.Subject, model.BodyTemplate);
            if (error != null)
                return Fail<NotificationTemplateDTO>(error.Message, error.Field);

            var duplicate = await DuplicateValidator.ValidateFields<NotificationTemplate>(_repository, (x => x.Code, model.Code, "Mã", null));
            // [Guard] Trùng Mã trong khách sạn (không phân biệt hoa thường) → câu của đặc tả dưới ô Mã (R-14-01-3).
            if (duplicate != null)
                return Fail<NotificationTemplateDTO>(MSG_DUPLICATE, nameof(model.Code));

            // [Guard] Mẫu nhắc / tiếp thị thiếu {{OptOutText}} chỉ lưu sau khi người dùng xác nhận (R-14-01-12).
            if (!model.ConfirmMissingOptOut && NotificationTemplateRules.IsMissingOptOut(trigger, model.BodyTemplate))
                return Fail<NotificationTemplateDTO>(NotificationTemplateRules.MissingOptOutMessage, nameof(model.ConfirmMissingOptOut));

            var data = _mapper.Map<NotificationTemplate>(model);
            data.Subject = NotificationTemplateRules.HasSubject(channel) ? model.Subject : null;
            data.IsActive = model.IsActive ?? true;
            data.CreatedDate = AppClock.Now;
            data.CreatedUser = _currentUser.UserId;

            // Khoá chỉ có SAU lần lưu đầu → bản ghi + dòng nhật ký = nhiều commit → bọc giao dịch.
            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(data.Id, CreateLogLine(data));
            }, cancellationToken: ct);

            return APIResponseWith<NotificationTemplateDTO>.StatusOk(await ToDtoAsync(data));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail<NotificationTemplateDTO>(MSG_DUPLICATE, nameof(CreateNotificationTemplateCommand.Code));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationTemplateDTO>(ex); }
    }

    /// <summary>Sửa mẫu, kiểm <c>RowVersion</c> đã nạp.</summary>
    /// <param name="model">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu; "Dữ liệu không tồn tại"; CODE_IMMUTABLE (<c>Field = Code</c>); IMMUTABLE_FIELD (Loại / Kênh); CONCURRENT_EDIT (<c>Field = RowVersion</c>); lỗi dưới đúng ô; hoặc cảnh báo cần xác nhận.</returns>
    /// <remarks>
    /// [Rule] Thứ tự: không còn / khách sạn khác (403) → Mã gửi lên khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code (R-14-01-2) → Loại / Kênh khác bản lưu ⇒ IMMUTABLE_FIELD → <c>RowVersion</c> lệch ⇒ chặn, không ghi đè (R-14-01-17) → kiểm Tên và nội dung theo loại / kênh ĐANG LƯU → không trường nào đổi ⇒ không ghi
    /// → thiếu <c>{{OptOutText}}</c> (R-14-01-12) → tắt mẫu còn quy tắc hoạt động dùng mà thiếu <c>ConfirmDeactivate</c> (R-14-01-13).
    /// Lượt TẮT mẫu chạy giao dịch SERIALIZABLE: phép đếm quy tắc khoá khoảng đọc tới khi commit nên quy tắc không chen được vào giữa lúc đếm và lúc ghi; lượt khác giữ mức mặc định.
    /// Deadlock (bị chọn làm nạn nhân) ⇒ câu «tải lại» dưới ô <c>RowVersion</c>, không lỗi chung (A-140).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser + MỘT dòng <c>adm.Log</c> mỗi trường đổi (BodyTemplate chỉ "đã đổi") cùng giao dịch (R-14-01-29, -31).
    /// </remarks>
    public async Task<APIResponse<NotificationTemplateDTO>> Edit(EditNotificationTemplateCommand model, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (existing == null)
                return Fail<NotificationTemplateDTO>(ResponseMessages.NotFound);

            // [Guard] Mã KHÔNG đổi được sau khi tạo (R-14-01-2, dev 2026-12-09): CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, tách khỏi IMMUTABLE_FIELD của Loại / Kênh.
            if (IsCodeChanged(existing, model))
                return Fail<NotificationTemplateDTO>(CatalogCodeLock.Message, CatalogCodeLock.Field);

            var immutable = ChangedImmutableField(existing, model);
            // [Guard] Loại / Kênh bất biến (R-14-01-5, -6).
            if (immutable != null)
                return Fail<NotificationTemplateDTO>(MSG_IMMUTABLE, immutable);

            // [Guard] Người khác đã sửa từ lúc nạp → không ghi đè (R-14-01-17). Thiếu RowVersion coi như lệch.
            if (model.RowVersion is null || !model.RowVersion.AsSpan().SequenceEqual(existing.RowVersion))
                return Fail<NotificationTemplateDTO>(MSG_CONCURRENT, nameof(model.RowVersion));

            // [Guard] IsActive bắt buộc — không ánh xạ null → false lặng lẽ.
            if (model.IsActive is not { } newActive)
                return Fail<NotificationTemplateDTO>("Trạng thái không được để trống", nameof(model.IsActive));

            var error = NotificationTemplateRules.CheckName(model.Name)
                        ?? NotificationTemplateRules.CheckContent(existing.TriggerCode, existing.Channel, model.Subject, model.BodyTemplate);
            if (error != null)
                return Fail<NotificationTemplateDTO>(error.Message, error.Field);

            var newSubject = NotificationTemplateRules.HasSubject(existing.Channel) ? model.Subject : null;
            // Chụp thay đổi TRƯỚC khi gán đè (cần giá trị cũ để ghi "cũ → mới").
            var changes = BuildChangeLines(existing, model.Name, newSubject, model.BodyTemplate, newActive);
            if (changes.Count == 0)
                return APIResponseWith<NotificationTemplateDTO>.StatusOk(await ToDtoAsync(existing));

            // [Guard] Cảnh báo thiếu {{OptOutText}} (R-14-01-12).
            if (!model.ConfirmMissingOptOut && NotificationTemplateRules.IsMissingOptOut(existing.TriggerCode, model.BodyTemplate))
                return Fail<NotificationTemplateDTO>(NotificationTemplateRules.MissingOptOutMessage, nameof(model.ConfirmMissingOptOut));

            var deactivating = existing.IsActive && !newActive;
            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<NotificationTemplateDTO>?>(async () =>
            {
                // [Guard] Tắt mẫu đang được quy tắc hoạt động dùng — đòi xác nhận, kể cả khi gọi thẳng API (R-14-01-13).
                if (deactivating && !model.ConfirmDeactivate)
                {
                    var activeRules = (await _ruleRepository.CountByTemplateAsync([existing.Id], activeOnly: true, ct)).GetValueOrDefault(existing.Id);
                    if (activeRules > 0)
                        return Fail<NotificationTemplateDTO>(DeactivateWarning(activeRules), nameof(model.ConfirmDeactivate));
                }

                existing.Name = model.Name;
                existing.Subject = newSubject;
                existing.BodyTemplate = model.BodyTemplate;
                existing.IsActive = newActive;
                existing.UpdatedDate = AppClock.Now;
                existing.UpdatedUser = _currentUser.UserId;

                // UPDATE … WHERE RowVersion = giá trị người dùng đã nạp (chốt cuối của R-14-01-17).
                _repository.SetOriginalRowVersion(existing, model.RowVersion);
                foreach (var line in changes)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                return null;
            }, deactivating ? IsolationLevel.Serializable : IsolationLevel.RepeatableRead, ct);

            if (blocked != null)
                return blocked;

            return APIResponseWith<NotificationTemplateDTO>.StatusOk(await ToDtoAsync(existing));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng đổi hoặc bị xoá giữa lúc nạp và lúc lưu ⇒ phân biệt để báo đúng câu.
            _logger.LogInformation("Mẫu thông báo {TemplateId} đã đổi hoặc không còn khi lưu.", model.Id);
            return await ConcurrencyFailureAsync(model.Id, nameof(EditNotificationTemplateCommand.RowVersion), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Lượt TẮT mẫu (SERIALIZABLE) chạm lượt ghi quy tắc ⇒ giao dịch đã huỷ, không ghi gì; báo «tải lại» dưới ô RowVersion để hộp hiện dải «Nạp lại» (A-140).
            _logger.LogInformation("Deadlock khi sửa mẫu thông báo {TemplateId} — huỷ giao dịch, báo người dùng tải lại.", model.Id);
            return Fail<NotificationTemplateDTO>(NotificationTemplateRules.ConcurrentWriteMessage, nameof(EditNotificationTemplateCommand.RowVersion));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationTemplateDTO>(ex); }
    }

    /// <summary>Xoá THẬT một mẫu đã ngừng hoạt động và không còn tham chiếu.</summary>
    /// <param name="id">Id mẫu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản vừa xoá; "Dữ liệu không tồn tại"; TEMPLATE_ACTIVE; hoặc IN_USE.</returns>
    /// <remarks>
    /// [Rule] Đang hoạt động ⇒ chặn; còn <c>NotificationRule</c> (mọi trạng thái) hoặc <c>NotificationLog</c> trỏ <c>TemplateId</c> trong khách sạn ⇒ chặn kèm tổng N; đếm lại NGAY TRƯỚC khi xoá trong giao dịch SERIALIZABLE (không khoá ngoại vật lý) (R-14-01-14, DC-12).
    /// [Side-effect] Xoá một hàng + một dòng <c>adm.Log</c> cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<NotificationTemplateDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
            if (entity == null)
                return Fail<NotificationTemplateDTO>(ResponseMessages.NotFound);

            // [Guard] Mẫu đang hoạt động không xoá được (R-14-01-14).
            if (entity.IsActive)
                return Fail<NotificationTemplateDTO>(MSG_TEMPLATE_ACTIVE);

            var referenced = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var total = (await CountReferenceTotalsAsync([id], ct)).GetValueOrDefault(id);
                if (total > 0) return total;

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, DeleteLogLine(entity));
                await _repository.SaveChangesAsync(ct);
                return 0;
            }, IsolationLevel.Serializable, ct);

            // [Guard] Còn bản ghi tham chiếu → chặn xoá, giữ bản ghi (R-14-01-14).
            if (referenced > 0)
                return Fail<NotificationTemplateDTO>(InUseMessage(referenced));

            return _response.StatusOk<NotificationTemplateDTO>(entity);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh)
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Mẫu thông báo {TemplateId} đã đổi hoặc không còn khi xoá.", id);
            return await ConcurrencyFailureAsync(id, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi xoá mẫu thông báo {TemplateId} — huỷ giao dịch, báo người dùng tải lại.", id);
            return Fail<NotificationTemplateDTO>(NotificationTemplateRules.ConcurrentWriteMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationTemplateDTO>(ex); }
    }
}
