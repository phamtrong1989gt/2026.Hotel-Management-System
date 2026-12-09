using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="ICustomerCommands"/> (CMD-04, CMD-09): mọi ghi chỉ ở khách sạn của ngữ cảnh; chống gửi trùng bằng <see cref="CommandRequestGuard"/> (DC-08) — <c>ResultJson</c> chỉ có Id và cờ, KHÔNG dữ liệu cá nhân.
/// Nhật ký ghi với tên đối tượng TƯỜNG MINH <c>Customer</c> vì controller của request có thể là module gọi.
/// </summary>
public class CustomerCommands : ICustomerCommands
{
    /// <summary>Trần ứng viên trùng trả về (R-03-03-47).</summary>
    private const int MaxCandidates = 20;

    /// <summary>Câu ERR-STATE của CMD-09 (R-03-04-16).</summary>
    public const string ConsentStateMessage = "Khách đã ẩn danh hoá hoặc đã gộp, không ghi được đồng ý nhận thông báo";

    /// <summary>CMD thiếu khách sạn (HOTEL_REQUIRED — R-03-03-44).</summary>
    public const string HotelRequiredMessage = "Thiếu khách sạn của lệnh";

    /// <summary>CMD-09 chỉ bật (CONSENT_ONLY_TRUE).</summary>
    public const string OnlyTrueMessage = "Lệnh này chỉ ghi đồng ý bật; tắt đồng ý thực hiện ở hộp Đồng ý nhận thông báo";

    /// <summary>Nguồn không hợp lệ (CONSENT_SOURCE_INVALID).</summary>
    public const string SourceInvalidMessage = "Nguồn ghi nhận đồng ý không hợp lệ";

    /// <summary>Kênh không hợp lệ.</summary>
    public const string ChannelInvalidMessage = "Kênh nhận thông báo không hợp lệ";

    /// <summary>Hai lệnh cùng ghi một khách (ERR-BUSY; không lưu theo <c>RequestId</c>).</summary>
    public const string BusyMessage = "Dữ liệu đang được cập nhật, vui lòng thử lại";

    private const string ReasonReadOnly = "CUSTOMER_READONLY";

    private readonly ILogger _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly CustomerInputValidator _validator;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;
    private readonly CustomerRegistrar _registrar;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ lệnh. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="commandRequests">Repository chống gửi trùng (có phạm vi).</param>
    /// <param name="validator">Bộ kiểm hồ sơ.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public CustomerCommands(
        ILogger<CustomerCommands> logger,
        ICustomerRepository repository,
        ICustomerChannelConsentRepository consents,
        ICommandRequestRepository commandRequests,
        CustomerInputValidator validator,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _validator = validator;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _registrar = new CustomerRegistrar(repository, consents, logService, currentUser);
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: HotelId bắt buộc, đúng ngữ cảnh → (Apply) RequestId + tra kết quả cũ → trường bắt buộc / cặp giấy tờ / ngày sinh (không lưu) → <c>Existing</c> (trùng giấy tờ + quốc tịch, bất kể chính sách)
    /// → <c>Duplicate</c> theo chính sách → <c>Created</c> (đòi quốc tịch / hạng khách đang Sử dụng [AI-PROPOSED]). Apply: tra lại và ghi trong giao dịch Serializable cùng dòng <c>CommandRequest</c>;
    /// bế tắc 1205 ⇒ tra Replay theo RequestId trước, chưa có ⇒ <c>ResponseMessages.ConcurrentWrite</c> (A-142).
    /// [Side-effect] <c>Check</c> không ghi gì; <c>Apply</c> ghi khách + đồng ý + nhật ký khi <c>Created</c>, và luôn ghi <c>CommandRequest</c>.
    /// </remarks>
    public async Task<APIResponse<CustomerFindOrCreateResultDTO>> FindOrCreateAsync(FindOrCreateCustomerCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        var apply = command.Mode == ECustomerCommandMode.Apply;
        try
        {
            if (command.HotelId is not { } hotelId || hotelId <= 0)
                return APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, HotelRequiredMessage, nameof(FindOrCreateCustomerCommand.HotelId));
            await EnsureHotelAsync(hotelId, ct);

            if (apply)
            {
                var shape = CommandRequestGuard.ValidateRequestId<CustomerFindOrCreateResultDTO>(requestId);
                if (shape != null)
                    return shape;
                var replay = await ReplayCustomerAsync(requestId, ct);
                if (replay != null)
                    return replay;
            }

            var invalid = CustomerInputValidator.ValidateValues(command)
                ?? await _validator.ValidateReferencesAsync(command, existing: null, requireActive: false, ct);
            if (invalid is { } bad)
                return APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, bad.Message, bad.Field);

            if (!apply)
            {
                var preview = await ResolveAsync(command, ct);
                if (preview.Outcome == ECustomerCommandOutcome.Created
                    && await _validator.ValidateReferencesAsync(command, existing: null, requireActive: true, ct) is { } inactive)
                    return APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, inactive.Message, inactive.Field);
                return APIResponseWith<CustomerFindOrCreateResultDTO>.StatusOk(preview);
            }

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var result = await ResolveAsync(command, ct);
                if (result.Outcome == ECustomerCommandOutcome.Created)
                {
                    if (await _validator.ValidateReferencesAsync(command, existing: null, requireActive: true, ct) is { } inactive)
                        return APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, inactive.Message, inactive.Field);
                    result.CustomerId = (await _registrar.InsertAsync(command, ct)).Id;
                }
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return APIResponseWith<CustomerFindOrCreateResultDTO>.StatusOk(result);
            }, IsolationLevel.Serializable, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Lần gửi song song cùng RequestId đã thắng ⇒ trả kết quả đã lưu (không báo lỗi).
            return await ReplayCustomerAsync(requestId, ct)
                ?? APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, BusyMessage);
        }
        catch (Exception ex) when (apply && CustomerService.IsDeadlockVictim(ex))
        {
            // [Guard] Nạn nhân bế tắc 1205 của giao dịch Serializable (SQL Server đã rollback, không ghi gì): XEM REPLAY TRƯỚC — lần gửi song song cùng RequestId có thể đã thắng
            // và commit ⇒ trả kết quả đã lưu; chưa có ⇒ «ghi cùng lúc», gửi lại cùng RequestId an toàn (A-140 C3, A-142).
            _logger.LogInformation("Bế tắc khi CMD-04 ghi khách — tra kết quả theo RequestId trước khi báo thử lại.");
            return await ReplayCustomerAsync(requestId, ct)
                ?? APIResponseWith<CustomerFindOrCreateResultDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerFindOrCreateResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Kiểm lệnh (chỉ true; nguồn Form thêm khách / Check-in; kênh Email / SMS) → tra kết quả cũ → giao dịch đọc lại khách: khách sạn khác ⇒ 403; ẩn danh / gộp ⇒ <c>ERR-STATE</c> (lưu theo <c>RequestId</c>);
    /// thiếu dòng ⇒ thêm; đang tắt ⇒ bật + nguồn; đang bật ⇒ giữ giá trị và <c>UpdatedDate</c>, chỉ điền nguồn còn trống (R-03-04-17).
    /// [Side-effect] Ghi <c>CustomerChannelConsent</c> + nhật ký mỗi trường đổi + <c>CommandRequest</c> trong cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<CustomerConsentCommandResultDTO>> GrantConsentAsync(GrantCustomerConsentCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            if (command.HotelId is not { } hotelId || hotelId <= 0)
                return ConsentError(HotelRequiredMessage, nameof(GrantCustomerConsentCommand.HotelId));
            await EnsureHotelAsync(hotelId, ct);

            var shape = CommandRequestGuard.ValidateRequestId<CustomerConsentCommandResultDTO>(requestId);
            if (shape != null)
                return shape;
            if (command.IsAllowed != true)
                return ConsentError(OnlyTrueMessage, nameof(GrantCustomerConsentCommand.IsAllowed));
            if (command.ConsentSource is not (EConsentSource.GuestForm or EConsentSource.CheckIn))
                return ConsentError(SourceInvalidMessage, nameof(GrantCustomerConsentCommand.ConsentSource));
            if (command.Channel is not (ENotificationChannel.Email or ENotificationChannel.Sms))
                return ConsentError(ChannelInvalidMessage, nameof(GrantCustomerConsentCommand.Channel));

            var replay = await _guard.ReplayAsync<CustomerConsentCommandResultDTO>(requestId, ConsentStateMessage, rebuild: null, ct);
            if (replay != null)
                return replay;

            var channel = command.Channel.Value;
            var source = command.ConsentSource.Value;
            var response = await _transaction.ExecuteInTransactionAsync<APIResponse<CustomerConsentCommandResultDTO>?>(async () =>
            {
                // Đọc lại khách TRONG giao dịch (khoá đọc giữ tới hết giao dịch) để không đua với ẩn danh hoá / gộp (R-03-04-16).
                var customer = await _repository.GetByIdAsync(command.CustomerId, asNoTracking: false, cancellationToken: ct);
                if (customer == null)
                    return ConsentError(ResponseMessages.NotFound, nameof(GrantCustomerConsentCommand.CustomerId));
                if (CustomerRules.IsReadOnly(customer))
                    return null;

                var row = await _consents.FirstOrDefaultAsync(x => x.CustomerId == customer.Id && x.Channel == channel, asNoTracking: false, cancellationToken: ct);
                var changed = await ApplyGrantAsync(customer, channel, source, row, ct);
                var result = new CustomerConsentCommandResultDTO { CustomerId = customer.Id, Channel = channel, Changed = changed };
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
                return APIResponseWith<CustomerConsentCommandResultDTO>.StatusOk(result);
            }, cancellationToken: ct);

            // [Guard] Khách đã ẩn danh hoá / gộp ⇒ ERR-STATE, lưu theo RequestId ở giao dịch riêng.
            return response ?? await _guard.RejectStateAsync<CustomerConsentCommandResultDTO>(requestId, ReasonReadOnly, ConsentStateMessage, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return await _guard.ReplayAsync<CustomerConsentCommandResultDTO>(requestId, ConsentStateMessage, rebuild: null, ct) ?? ConsentError(BusyMessage, null);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerConsentCommandResultDTO>(ex); }
    }

    /// <summary>Hàm làm gì: tra kết quả đã lưu của CMD-04.</summary>
    private Task<APIResponse<CustomerFindOrCreateResultDTO>?> ReplayCustomerAsync(string requestId, CancellationToken ct)
        => _guard.ReplayAsync<CustomerFindOrCreateResultDTO>(requestId, CustomerRules.StateChangedMessage, rebuild: null, ct);

    /// <summary>Hàm làm gì: lệnh phải mang đúng khách sạn của ngữ cảnh — khác ⇒ ghi nhận vi phạm rồi ném (403, HOTEL_MISMATCH — R-03-03-3).</summary>
    private async Task EnsureHotelAsync(int hotelId, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (hotelId == current)
            return;
        var denied = new HotelAccessDeniedException($"Lệnh mang khách sạn #{hotelId} khác khách sạn của ngữ cảnh (A-88).");
        _hotelContext.RecordViolation(denied);
        throw denied;
    }

    /// <summary>Hàm làm gì: tính kết quả CMD-04 từ dữ liệu hiện có (R-03-03-46…48). Tác dụng phụ: chỉ đọc.</summary>
    private async Task<CustomerFindOrCreateResultDTO> ResolveAsync(FindOrCreateCustomerCommand command, CancellationToken ct)
    {
        var same = await CustomerQueries.FindSameDocumentAsync(_repository, command.IdentificationCard, command.NationalityId, ct);
        if (same != null)
            return Existing(same, command.FullName);

        var candidates = await CustomerQueries.FindDuplicatesAsync(_repository, command.IdentificationCard, CustomerRules.NormalizePhone(command.Phone), 0, MaxCandidates, ct);
        if (candidates.Count == 0)
            return new CustomerFindOrCreateResultDTO { Outcome = ECustomerCommandOutcome.Created };

        var policy = command.DuplicatePolicy ?? (command.ForceCreate ? ECustomerDuplicatePolicy.ForceCreate : ECustomerDuplicatePolicy.Hold);
        return policy switch
        {
            ECustomerDuplicatePolicy.UseExisting => Existing(candidates[0], command.FullName),
            ECustomerDuplicatePolicy.ForceCreate => new CustomerFindOrCreateResultDTO { Outcome = ECustomerCommandOutcome.Created },
            _ => new CustomerFindOrCreateResultDTO { Outcome = ECustomerCommandOutcome.Duplicate, CandidateIds = candidates.Select(x => x.Id).ToList() },
        };
    }

    private static CustomerFindOrCreateResultDTO Existing(Customer customer, string sentName) => new()
    {
        Outcome = ECustomerCommandOutcome.Existing,
        CustomerId = customer.Id,
        NameMismatch = !string.Equals(CustomerRules.NormalizeFullName(customer.FullName), sentName, StringComparison.OrdinalIgnoreCase),
    };

    /// <summary>Hàm làm gì: áp lệnh bật vào dòng đồng ý và ghi nhật ký mỗi trường đổi. Trả về: có đổi không. Tác dụng phụ: INSERT / UPDATE + nhật ký.</summary>
    private async Task<bool> ApplyGrantAsync(Customer customer, ENotificationChannel channel, EConsentSource source, CustomerChannelConsent? row, CancellationToken ct)
    {
        var now = AppClock.Now;
        var oldAllowed = row?.IsAllowed ?? false;
        var oldSource = row?.ConsentSource;
        if (row == null)
        {
            await _consents.AddAsync(new CustomerChannelConsent { CustomerId = customer.Id, Channel = channel, IsAllowed = true, ConsentSource = source, CreatedDate = now, CreatedUser = _currentUser.UserId }, ct);
        }
        else if (!row.IsAllowed)
        {
            row.IsAllowed = true;
            row.ConsentSource = source;
            row.UpdatedDate = now;
            row.UpdatedUser = _currentUser.UserId;
        }
        else if (row.ConsentSource == null)
        {
            row.ConsentSource = source;
        }
        else
        {
            return false;
        }

        foreach (var line in CustomerChangeLog.ConsentLines(channel, oldAllowed, true, oldSource, source))
            await _logService.AddLogAsync(nameof(Customer), customer.Id, line);
        await _consents.SaveChangesAsync(ct);
        return true;
    }

    private static APIResponse<CustomerConsentCommandResultDTO> ConsentError(string message, string? field)
        => APIResponseWith<CustomerConsentCommandResultDTO>.WithMessage(false, message, field);
}
