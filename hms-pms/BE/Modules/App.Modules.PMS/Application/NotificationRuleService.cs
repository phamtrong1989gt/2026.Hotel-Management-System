using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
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
/// Dịch vụ nghiệp vụ quy tắc thông báo (MOD-14 · F-14-02 ĐỢT 1) — quy tắc THEO KHÁCH SẠN: mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-14-02-1, A-101, H1) nhờ repository có phạm vi; dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>,
/// KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục. Chức năng không xử lý sự kiện, không gửi thông báo, không ghi nhật ký gửi (R-14-02-31…71 để đợt 2).
/// <para>Phần ghi (tệp này): Create / Edit / Delete; phần đọc: <c>NotificationRuleService.Read.cs</c>; hàng loạt: <c>NotificationRuleService.Batch.cs</c>; hàm dùng chung: <c>NotificationRuleService.Helpers.cs</c>.
/// Luật thuần nằm ở <see cref="NotificationRuleRules"/>.</para>
/// Phụ thuộc: <see cref="INotificationRuleRepository"/>; <see cref="INotificationTemplateRepository"/>, <see cref="INotificationHotelSettingRepository"/>, <see cref="IHotelRepository"/> (CHỈ ĐỌC); <see cref="IHotelContext"/>, <see cref="ILogService"/>,
/// <see cref="ITransactionExecutor"/>, <see cref="IBatchActionExecutor"/>, <see cref="IUserMappingService"/>.
/// </summary>
public partial class NotificationRuleService : INotificationRuleService
{
    /// <summary>Cỡ trang mặc định (R-14-02-29, DC-14).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (R-14-02-29).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Trần số dòng một lô (R-14-02-74).</summary>
    private const int MaxBatchSize = 100;

    /// <summary>Trần số mẫu khớp ô lọc «Mẫu» đưa vào điều kiện IN của danh sách quy tắc (A-140) [AI-PROPOSED].</summary>
    private const int MaxTemplateFilterMatches = 500;

    private static readonly HashSet<string> _sortableFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "TriggerCode", "Channel", "LeadOffset", "SendAtTime", "IsActive", "CreatedDate", "UpdatedDate"
    };

    private readonly ILogger _logger;
    private readonly INotificationRuleRepository _repository;
    private readonly INotificationTemplateRepository _templates;
    private readonly INotificationHotelSettingRepository _settings;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IBatchActionExecutor _batchExecutor;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository quy tắc (có phạm vi khách sạn).</param>
    /// <param name="templates">Repository mẫu thông báo — chỉ đọc.</param>
    /// <param name="settings">Tham số gửi thông báo của khách sạn — chỉ đọc chu kỳ quét.</param>
    /// <param name="hotels">Khách sạn — chỉ đọc điện thoại và email.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="response">Bộ dựng phản hồi phân trang của lõi.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ Mapster.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    /// <param name="batchExecutor">Bộ chạy thao tác hàng loạt của lõi.</param>
    /// <param name="userMapping">Dịch vụ gắn thông tin người tạo / sửa.</param>
    public NotificationRuleService(
        ILogger<NotificationRuleService> logger,
        INotificationRuleRepository repository,
        INotificationTemplateRepository templates,
        INotificationHotelSettingRepository settings,
        IHotelRepository hotels,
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
        _templates = templates;
        _settings = settings;
        _hotels = hotels;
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

    /// <summary>Thêm quy tắc cho khách sạn đang mở.</summary>
    /// <param name="model">Dữ liệu thêm (KHÔNG có <c>HotelId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu; lỗi dưới đúng ô; hoặc cảnh báo cần xác nhận (<c>Field = ConfirmWarnings</c>).</returns>
    /// <remarks>
    /// [Rule] Thứ tự: loại, kênh (R-14-02-3, -4) → mẫu trống → số nhắc (-7) → giờ gửi (-8) → TRONG giao dịch SERIALIZABLE: trùng bộ ba kể cả quy tắc tắt (-2) → mẫu cùng khách sạn, khớp, đang hoạt động (-5, -72; mẫu khách sạn khác ⇒ 403 theo H1)
    /// → cảnh báo chưa xác nhận (-9, -18). <c>HotelId</c> do repository có phạm vi gán (-1); <c>IsActive</c> bỏ trống = true (-10).
    /// [Side-effect] Ghi một hàng + MỘT dòng <c>adm.Log</c> cùng giao dịch (R-14-02-27, -28).
    /// </remarks>
    public async Task<APIResponse<NotificationRuleDTO>> Create(CreateNotificationRuleCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Thiếu loại / kênh / mẫu (đường gọi trực tiếp dịch vụ; đường API đã bị [Required] chặn).
            if (model.TriggerCode is not { } trigger || !Enum.IsDefined(trigger))
                return Fail<NotificationRuleDTO>(NotificationRuleRules.TriggerMessage, nameof(model.TriggerCode));
            if (model.Channel is not { } channel)
                return Fail<NotificationRuleDTO>(NotificationRuleRules.ChannelRequiredMessage, nameof(model.Channel));

            var channelError = NotificationRuleRules.CheckChannel(trigger, channel);
            if (channelError != null)
                return Fail<NotificationRuleDTO>(channelError);
            if (model.TemplateId is not { } templateId)
                return Fail<NotificationRuleDTO>(NotificationRuleRules.TemplateRequiredMessage, nameof(model.TemplateId));
            var error = NotificationRuleRules.CheckLeadOffset(trigger, model.LeadOffset);
            if (error != null)
                return Fail<NotificationRuleDTO>(error);
            error = NotificationRuleRules.CheckSendAt(trigger, model.SendAtTime, out var sendAt);
            if (error != null)
                return Fail<NotificationRuleDTO>(error);

            var code = NotificationTriggerCodes.ToCode(trigger);
            var data = new NotificationRule
            {
                TriggerCode = code,
                Channel = channel,
                TemplateId = templateId,
                LeadOffset = model.LeadOffset,
                SendAtTime = sendAt,
                IsActive = model.IsActive ?? true,
                CreatedDate = AppClock.Now,
                CreatedUser = _currentUser.UserId,
            };

            var refused = await _transaction.ExecuteInTransactionAsync<APIResponse<NotificationRuleDTO>?>(async () =>
            {
                // [Guard] Trùng bộ ba trong khách sạn (repository có phạm vi) — đọc trong giao dịch nên khoá khoảng tới khi commit (R-14-02-2).
                if (await _repository.AnyAsync(x => x.TriggerCode == code && x.Channel == channel, ct))
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.DuplicateMessage, nameof(model.Channel));

                // [Guard] Mẫu phải cùng khách sạn (khách sạn khác ⇒ 403 — H1), cùng loại, cùng kênh và đang hoạt động (R-14-02-5, -72).
                var template = await _templates.ExistsInSameHotelAsync(templateId, ct) ? await LoadTemplateAsync(templateId, ct) : null;
                var mismatch = NotificationRuleRules.CheckChosenTemplate(trigger, channel, template);
                if (mismatch != null)
                    return Fail<NotificationRuleDTO>(mismatch);

                var warnings = await BuildWarningsAsync([new NotificationRuleWarningInput(trigger, data.LeadOffset, data.IsActive)], ct);
                // [Guard] Còn cảnh báo chưa xác nhận → không ghi (R-14-02-9, -18).
                if (warnings.Count > 0 && !model.ConfirmWarnings)
                    return Fail<NotificationRuleDTO>(JoinWarnings(warnings), nameof(model.ConfirmWarnings));

                await _repository.AddAsync(data, ct);
                await _repository.SaveChangesAsync(ct);
                await _logService.AddLogAsync(data.Id, CreateLogLine(data, template!.Code));
                return null;
            }, IsolationLevel.Serializable, ct);

            return refused ?? APIResponseWith<NotificationRuleDTO>.StatusOk(await ToDtoAsync(data, ct));
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail<NotificationRuleDTO>(NotificationRuleRules.DuplicateMessage, nameof(CreateNotificationRuleCommand.Channel));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi thêm quy tắc thông báo — huỷ giao dịch, báo người dùng thử lại.");
            return Fail<NotificationRuleDTO>(NotificationRuleRules.ConcurrentWriteMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRuleDTO>(ex); }
    }

    /// <summary>Sửa mẫu, số nhắc, giờ gửi và trạng thái của một quy tắc.</summary>
    /// <param name="model">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản đã lưu; "Dữ liệu không tồn tại"; REGISTERED_READONLY; IMMUTABLE_FIELD; ERR-STATE (<c>Field = ExpectedUpdatedDate</c>); lỗi dưới đúng ô; hoặc cảnh báo cần xác nhận.</returns>
    /// <remarks>
    /// [Rule] Toàn bộ trong MỘT giao dịch SERIALIZABLE (bản ghi đọc lại trong giao dịch; bảng không có RowVersion): không còn / khách sạn khác (403) → dòng đăng ký (R-14-02-16) → loại / kênh gửi lên khác bản lưu (-3)
    /// → <c>ExpectedUpdatedDate</c> thiếu / lệch <c>UpdatedDate ?? CreatedDate</c> đang lưu ⇒ từ chối (A-140 C2) → số nhắc, giờ gửi theo loại ĐANG LƯU
    /// → không trường nào đổi ⇒ không ghi → mẫu đổi: phải khớp và đang hoạt động; mẫu giữ mà quy tắc để hoạt động: mẫu còn hoạt động (-5, -72) → cảnh báo chưa xác nhận (-9, -18).
    /// [Side-effect] Điền UpdatedDate / UpdatedUser + MỘT dòng <c>adm.Log</c> mỗi trường đổi cùng giao dịch (R-14-02-27, -28).
    /// </remarks>
    public async Task<APIResponse<NotificationRuleDTO>> Edit(EditNotificationRuleCommand model, CancellationToken ct = default)
    {
        try
        {
            NotificationRule? saved = null;
            var refused = await _transaction.ExecuteInTransactionAsync<APIResponse<NotificationRuleDTO>?>(async () =>
            {
                var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
                if (existing == null)
                    return Fail<NotificationRuleDTO>(ResponseMessages.NotFound);
                // [Guard] Dòng đăng ký của module khác không sửa (R-14-02-16).
                if (existing.Channel is not { } channel || NotificationRuleRules.TriggerOf(existing.TriggerCode) is not { } trigger)
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.RegisteredMessage);

                var immutable = ChangedImmutableField(trigger, channel, model);
                // [Guard] Loại / kênh bất biến (R-14-02-3).
                if (immutable != null)
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.ImmutableMessage, immutable);

                // [Guard] Khoá lạc quan (A-140 C2): thiếu mốc ⇒ từ chối; mốc lệch bản đang lưu (đọc trong giao dịch SERIALIZABLE) ⇒ ERR-STATE «tải lại», không ghi đè lặng lẽ.
                if (model.ExpectedUpdatedDate is not { } expected)
                    return Fail<NotificationRuleDTO>(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
                if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, expected))
                    return Fail<NotificationRuleDTO>(CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field);

                // [Guard] IsActive bắt buộc — không ánh xạ null → false lặng lẽ.
                if (model.IsActive is not { } newActive)
                    return Fail<NotificationRuleDTO>("Trạng thái không được để trống", nameof(model.IsActive));
                if (model.TemplateId is not { } templateId)
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.TemplateRequiredMessage, nameof(model.TemplateId));

                var error = NotificationRuleRules.CheckLeadOffset(trigger, model.LeadOffset);
                if (error != null)
                    return Fail<NotificationRuleDTO>(error);
                error = NotificationRuleRules.CheckSendAt(trigger, model.SendAtTime, out var sendAt);
                if (error != null)
                    return Fail<NotificationRuleDTO>(error);

                var templateChanged = existing.TemplateId != templateId;
                if (!templateChanged && existing.LeadOffset == model.LeadOffset && existing.SendAtTime == sendAt && existing.IsActive == newActive)
                {
                    saved = existing;
                    return null;
                }

                string? newTemplateCode = null;
                if (templateChanged)
                {
                    // [Guard] Chọn mẫu KHÁC: cùng khách sạn (khác ⇒ 403 — H1), khớp và đang hoạt động, kể cả khi quy tắc tắt (R-14-02-5, -72).
                    var chosen = await _templates.ExistsInSameHotelAsync(templateId, ct) ? await LoadTemplateAsync(templateId, ct) : null;
                    var mismatch = NotificationRuleRules.CheckChosenTemplate(trigger, channel, chosen);
                    if (mismatch != null)
                        return Fail<NotificationRuleDTO>(mismatch);
                    newTemplateCode = chosen!.Code;
                }
                else if (newActive)
                {
                    // [Guard] Giữ mẫu mà để quy tắc hoạt động: mẫu phải còn hoạt động, kiểm trong giao dịch ghi (R-14-02-72).
                    var kept = NotificationRuleRules.CheckActivationTemplate(trigger, channel, await LoadTemplateAsync(templateId, ct));
                    if (kept != null)
                        return Fail<NotificationRuleDTO>(kept);
                }

                var warnings = await BuildWarningsAsync([new NotificationRuleWarningInput(trigger, model.LeadOffset, newActive, existing.LeadOffset != model.LeadOffset)], ct);
                // [Guard] Còn cảnh báo chưa xác nhận → không ghi (R-14-02-9, -18).
                if (warnings.Count > 0 && !model.ConfirmWarnings)
                    return Fail<NotificationRuleDTO>(JoinWarnings(warnings), nameof(model.ConfirmWarnings));

                var oldTemplateCode = templateChanged && existing.TemplateId is { } oldId ? (await LoadTemplateAsync(oldId, ct))?.Code : null;
                // Chụp thay đổi TRƯỚC khi gán đè (cần giá trị cũ để ghi "cũ → mới").
                var changes = BuildChangeLines(existing, templateId, oldTemplateCode, newTemplateCode, model.LeadOffset, sendAt, newActive);

                existing.TemplateId = templateId;
                existing.LeadOffset = model.LeadOffset;
                existing.SendAtTime = sendAt;
                existing.IsActive = newActive;
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn tăng (A-140 C2)
                existing.UpdatedUser = _currentUser.UserId;

                foreach (var line in changes)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);
                saved = existing;
                return null;
            }, IsolationLevel.Serializable, ct);

            return refused ?? APIResponseWith<NotificationRuleDTO>.StatusOk(await ToDtoAsync(saved!, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Hàng bị xoá giữa lúc nạp và lúc lưu ⇒ phân biệt để báo đúng câu.
            _logger.LogInformation("Quy tắc thông báo {RuleId} đã đổi hoặc không còn khi lưu.", model.Id);
            return await ConcurrencyFailureAsync(model.Id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi sửa quy tắc thông báo {RuleId} — huỷ giao dịch, báo người dùng thử lại.", model.Id);
            return Fail<NotificationRuleDTO>(NotificationRuleRules.ConcurrentWriteMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRuleDTO>(ex); }
    }

    /// <summary>Xoá THẬT một quy tắc đã ngừng hoạt động.</summary>
    /// <param name="id">Id quy tắc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản vừa xoá; "Dữ liệu không tồn tại"; REGISTERED_READONLY; hoặc RULE_ACTIVE.</returns>
    /// <remarks>
    /// [Rule] Đọc và xoá trong MỘT giao dịch SERIALIZABLE (người khác bật quy tắc giữa lúc kiểm và lúc xoá bị chặn); dòng đăng ký (R-14-02-16) và quy tắc đang hoạt động (R-14-02-12) bị chặn. Nhật ký gửi đã ghi không bị ảnh hưởng.
    /// [Side-effect] Xoá một hàng + một dòng <c>adm.Log</c> cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<NotificationRuleDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            NotificationRule? removed = null;
            var refused = await _transaction.ExecuteInTransactionAsync<APIResponse<NotificationRuleDTO>?>(async () =>
            {
                var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // TRACKED; khách sạn khác ⇒ 403
                if (entity == null)
                    return Fail<NotificationRuleDTO>(ResponseMessages.NotFound);
                // [Guard] Dòng đăng ký của module khác không xoá (R-14-02-16).
                if (NotificationRuleRules.IsRegistered(entity.TriggerCode, entity.Channel))
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.RegisteredMessage);
                // [Guard] Quy tắc đang hoạt động không xoá được (R-14-02-12).
                if (entity.IsActive)
                    return Fail<NotificationRuleDTO>(NotificationRuleRules.RuleActiveMessage);

                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, DeleteLogLine(entity));
                await _repository.SaveChangesAsync(ct);
                removed = entity;
                return null;
            }, IsolationLevel.Serializable, ct);

            return refused ?? _response.StatusOk<NotificationRuleDTO>(removed!);   // Delete chỉ map — không gắn người dùng (quy ước bộ sinh)
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Quy tắc thông báo {RuleId} đã đổi hoặc không còn khi xoá.", id);
            return await ConcurrencyFailureAsync(id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi xoá quy tắc thông báo {RuleId} — huỷ giao dịch, báo người dùng thử lại.", id);
            return Fail<NotificationRuleDTO>(NotificationRuleRules.ConcurrentWriteMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NotificationRuleDTO>(ex); }
    }
}
