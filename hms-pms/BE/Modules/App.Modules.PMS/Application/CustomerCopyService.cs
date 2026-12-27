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
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Sao chép hồ sơ khách từ khách sạn khác (F-03-08, K69 — A-121). Bất biến: (1) đích = khách sạn của vai trò, nguồn = khách sạn KHÁC đang Sử dụng, đọc CHỈ ĐỌC qua <c>GetAllFromHotelAsync</c> (R-03-08-4/5);
/// (2) KHÔNG ghi gì vào nguồn; (3) chỉ mười cột (R-03-08-18…21), hạng khách ánh xạ theo <c>Code</c> ở đích; (4) mỗi khách MỘT giao dịch Serializable, một khách lỗi không hoàn lại khách khác (R-03-08-15);
/// (5) nhật ký không số giấy tờ / giá trị cá nhân (R-03-08-23/24); <c>ResultJson</c> chỉ Id + mã (decisions #43); (6) không phát sự kiện (R-03-08-22).
/// </summary>
public class CustomerCopyService : ICustomerCopyService
{
    private readonly ILogger<CustomerCopyService> _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly ICommandRequestRepository _commandRequests;
    private readonly IHotelRepository _hotels;
    private readonly IGuestClassRepository _guestClasses;
    private readonly INationalityRepository _nationalities;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserRoleDepartmentRepository _userRoles;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật (không giá trị cá nhân).</param>
    /// <param name="repository">Repository khách (có phạm vi + đọc chéo chỉ đọc).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotels">Repository khách sạn.</param>
    /// <param name="guestClasses">Repository hạng khách (có phạm vi + đọc chéo chỉ đọc).</param>
    /// <param name="nationalities">Quốc tịch của lõi.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userRoles">Vai trò theo đơn vị của người dùng (lõi) — tập khách sạn nguồn được phép (A-129 mục 3).</param>
    public CustomerCopyService(
        ILogger<CustomerCopyService> logger,
        ICustomerRepository repository,
        ICustomerChannelConsentRepository consents,
        ICommandRequestRepository commandRequests,
        IHotelRepository hotels,
        IGuestClassRepository guestClasses,
        INationalityRepository nationalities,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserRoleDepartmentRepository userRoles)
    {
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _commandRequests = commandRequests;
        _hotels = hotels;
        _guestClasses = guestClasses;
        _nationalities = nationalities;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userRoles = userRoles;
    }

    /// <inheritdoc />
    public async Task<APIResponse<CustomerCopyPreviewDTO>> PreviewCopy(CopyCustomersCommand command, CancellationToken ct = default)
    {
        try
        {
            var scope = await ResolveScopeAsync(command, ct);
            if (scope.Refused is { } bad)
                return APIResponseWith<CustomerCopyPreviewDTO>.WithMessage(false, bad.Message, bad.Field);
            var (source, target, ids) = (scope.Source!, scope.Target!, scope.Ids);

            var sources = await _repository.GetAllFromHotelAsync(source.Id, x => ids.Contains(x.Id), ct);   // CHỈ ĐỌC
            var names = await CustomerLookups.NationalityNamesAsync(_nationalities, sources.Select(x => x.NationalityId), ct);
            var rows = new List<CustomerCopyPreviewRowDTO>();
            foreach (var id in ids)
            {
                var row = sources.First(x => x.Id == id);
                var (outcome, existingId, duplicates) = await EvaluateAsync(row, ct);
                rows.Add(new CustomerCopyPreviewRowDTO
                {
                    SourceCustomerId = row.Id,
                    FullName = row.FullName,
                    IdentificationCard = IdentityNumberMask.Apply(row.IdentificationCard),
                    NationalityName = names.GetValueOrDefault(row.NationalityId) ?? string.Empty,
                    Outcome = outcome,
                    OutcomeName = outcome.ToDisplayName(),
                    ExistingCustomerId = existingId,
                    Duplicates = await DuplicateDtosAsync(row, duplicates, ct),
                });
            }

            return APIResponseWith<CustomerCopyPreviewDTO>.StatusOk(new CustomerCopyPreviewDTO
            {
                SourceHotelId = source.Id,
                SourceHotelName = source.Name,
                TargetHotelId = target.Id,
                TargetHotelName = target.Name,
                Limit = Limit(target),
                Rows = rows,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerCopyPreviewDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] HotelId (403) → RequestId (gửi lại ⇒ bảng lần đầu, R-03-08-14) → kiểm cả lệnh như Xem trước → MỖI khách (Id tăng dần như danh sách chọn): giao dịch Serializable, đọc lại nguồn, chạy lại (1)–(4);
    /// Hợp lệ ⇒ ghi; Cảnh báo trùng ⇒ ghi CHỈ khi trong <c>ForceCreateIds</c>, ngược lại Bỏ qua (R-03-08-12/16); (1)(2)(3) ⇒ Bỏ qua kèm mã.
    /// [Side-effect] INSERT Customer + 2 dòng đồng ý mặc định ở ĐÍCH + 2 dòng nhật ký (thêm khách; CopyCustomer); CommandRequest OK cuối lệnh (bảng mỏng).
    /// </remarks>
    public async Task<APIResponse<CustomerCopyResultDTO>> Copy(CopyCustomersCommand command, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(command.RequestId);
        try
        {
            var scope = await ResolveScopeAsync(command, ct);
            if (CommandRequestGuard.ValidateRequestId<CustomerCopyResultDTO>(requestId) is { } badId)
                return badId;
            if (requestId.Length > CustomerCopyRules.RequestIdMaxLength || requestId.Contains('#'))
                return APIResponseWith<CustomerCopyResultDTO>.WithMessage(false, CustomerCopyRules.MsgRequestIdInvalid, CommandRequestGuard.FieldRequestId);
            var guard = new CommandRequestGuard(_commandRequests, _transaction, _logger);
            if (await guard.ReplayAsync<CustomerCopyResultDTO>(requestId, CustomerRules.StateChangedMessage, RebuildAsync, ct) is { } replay)
                return replay;
            if (scope.Refused is { } bad)
                return APIResponseWith<CustomerCopyResultDTO>.WithMessage(false, bad.Message, bad.Field);
            var (source, target, ids) = (scope.Source!, scope.Target!, scope.Ids);

            var force = (command.ForceCreateIds ?? []).ToHashSet();
            var classMap = await GuestClassMapAsync(source.Id, ct);
            var result = new CustomerCopyResultDTO { SourceHotelId = source.Id };
            foreach (var id in ids)
                result.Rows.Add(await CopyOneAsync(source.Id, target.Id, id, force.Contains(id), classMap, guard, CustomerCopyRules.RowRequestId(requestId, id), ct));

            Count(result);
            var slim = new CustomerCopyResultDTO
            {
                SourceHotelId = result.SourceHotelId,
                Rows = result.Rows.Select(x => new CustomerCopyResultRowDTO { SourceCustomerId = x.SourceCustomerId, Result = x.Result, ResultName = x.ResultName, Code = x.Code, TargetCustomerId = x.TargetCustomerId }).ToList(),
            };
            try
            {
                await _transaction.ExecuteInTransactionAsync(async () => await guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(slim), ct), cancellationToken: ct);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                _logger.LogInformation("CommandRequest {RequestId} của lệnh sao chép đã được lưu bởi lần gửi song song", requestId);
            }
            await RebuildAsync(result);   // họ tên + số giấy tờ ĐÃ CHE của nguồn cho bảng kết quả (R-03-08-11, R-03-03-20) — không nằm trong ResultJson
            return APIResponseWith<CustomerCopyResultDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerCopyResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: MỘT khách = MỘT giao dịch Serializable (R-03-08-15/16; đọc nguồn trong giao dịch Serializable = khoá CHIA SẺ phạm vi tới commit — nguồn là khách sạn khác nên không khoá được bằng LockRowsAsync qua bộ lọc khách sạn).
    /// KẾT QUẢ DÒNG lưu ở <c>CommandRequest</c> «RequestId#mã nguồn» TRONG CÙNG giao dịch (A-129 mục 6): gửi lại cùng mã sau khi bị huỷ giữa chừng ⇒ dòng đã có kết quả trả lại kết quả cũ, KHÔNG sao trùng.
    /// Trả về: dòng kết quả. Tác dụng phụ: có thể INSERT Customer + 2 đồng ý + MỘT dòng nhật ký ở đích; lỗi ⇒ bỏ thực thể đang theo dõi, dòng Lỗi (không lưu ⇒ gửi lại sẽ thử lại).
    /// </summary>
    private async Task<CustomerCopyResultRowDTO> CopyOneAsync(int sourceHotelId, int targetHotelId, int sourceId, bool forced, Dictionary<int, int?> classMap, CommandRequestGuard guard, string rowKey, CancellationToken ct)
    {
        if (await _commandRequests.GetByRequestIdAsync(rowKey, ct) is { } stored && CustomerCopyRules.ParseRow(stored.ResultJson) is { } done)
            return done;   // dòng đã có kết quả ở lần gửi trước

        var touched = new List<object>();
        try
        {
            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                async Task<CustomerCopyResultRowDTO> Store(CustomerCopyResultRowDTO row)
                {
                    await guard.StoreOkAsync(rowKey, CommandRequestGuard.Serialize(row), ct);   // CHỈ Id + mã — không dữ liệu cá nhân
                    return row;
                }

                var source = (await _repository.GetAllFromHotelAsync(sourceHotelId, x => x.Id == sourceId, ct)).FirstOrDefault();   // đọc lại, CHỈ ĐỌC
                if (source == null)
                    return await Store(Row(sourceId, ECustomerCopyResult.Skipped, CustomerCopyRules.CodeSkippedChanged, null));
                var (outcome, _, _) = await EvaluateAsync(source, ct);
                var skip = outcome switch
                {
                    ECustomerCopyOutcome.SourceMerged => CustomerCopyRules.CodeSourceMerged,
                    ECustomerCopyOutcome.SourceAnonymized => CustomerCopyRules.CodeSourceAnonymized,
                    ECustomerCopyOutcome.AlreadyExists => CustomerCopyRules.CodeAlreadyExists,
                    ECustomerCopyOutcome.DuplicateWarning when !forced => CustomerCopyRules.CodeDuplicateWarning,
                    _ => null,
                };
                if (skip != null)
                    return await Store(Row(sourceId, ECustomerCopyResult.Skipped, skip, null));

                var now = AppClock.Now;
                var me = _currentUser.UserId;
                var copy = CustomerCopyRules.BuildCopy(source, source.GuestClassId is { } g ? classMap.GetValueOrDefault(g) : null, now, me);
                touched.Add(copy);
                await _repository.AddAsync(copy, ct);
                await _repository.SaveChangesAsync(ct);

                foreach (var channel in new[] { ENotificationChannel.Email, ENotificationChannel.Sms })
                {
                    var consent = new CustomerChannelConsent { CustomerId = copy.Id, Channel = channel, IsAllowed = false, CreatedDate = now, CreatedUser = me };
                    touched.Add(consent);
                    await _consents.AddAsync(consent, ct);
                }
                await _logService.AddLogAsync(copy.Id, CustomerCopyRules.CopyLogLine(sourceHotelId, sourceId, targetHotelId, copy.Id));   // R-03-08-23: MỘT dòng mỗi khách sao
                await _consents.SaveChangesAsync(ct);
                return await Store(Row(sourceId, ECustomerCopyResult.Copied, null, copy.Id));
            }, IsolationLevel.Serializable, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Sao chép khách nguồn {SourceCustomerId} lỗi khi ghi", sourceId);
            foreach (var entity in touched)
            {
                try { await _repository.ReloadEntityAsync(entity, ct); }
                catch (Exception reload) when (reload is not OperationCanceledException) { _logger.LogWarning(reload, "Không bỏ được thay đổi chưa lưu sau dòng sao chép lỗi"); }
            }
            return Row(sourceId, ECustomerCopyResult.Error, CustomerCopyRules.CodeRowError, null);
        }
    }

    /// <summary>
    /// Hàm làm gì: kết quả của MỘT khách nguồn theo thứ tự (1) gộp (2) ẩn danh (3) đã có (4) cảnh báo trùng (5) hợp lệ (R-03-08-7…10) — so trong khách sạn ĐÍCH (repository có phạm vi), chỉ khách chưa ẩn danh / chưa gộp.
    /// Trả về: (kết quả, mã khách ở đích khi Đã có, khách trùng khi Cảnh báo trùng). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(ECustomerCopyOutcome Outcome, int? ExistingId, List<(Customer Row, ECustomerDuplicateType Type)> Duplicates)> EvaluateAsync(Customer source, CancellationToken ct)
    {
        if (source.MergedIntoId is not null)
            return (ECustomerCopyOutcome.SourceMerged, null, []);
        if (source.IsAnonymized)
            return (ECustomerCopyOutcome.SourceAnonymized, null, []);

        var card = CustomerRules.NormalizeIdentificationCard(source.IdentificationCard);
        if (await CustomerQueries.FindSameDocumentAsync(_repository, card, source.NationalityId, ct) is { } existing)
            return (ECustomerCopyOutcome.AlreadyExists, existing.Id, []);

        var phone = CustomerRules.NormalizePhone(source.Phone);
        var found = (await CustomerQueries.FindDuplicatesAsync(_repository, card, phone, 0, CustomerCopyRules.MaxDuplicates, ct))
            .Select(x => (Row: x, Type: card != null && x.IdentificationCard == card ? ECustomerDuplicateType.IdOtherNationality : ECustomerDuplicateType.Phone))
            .ToList();
        // [Rule] Tiêu chí thứ ba — CHỈ khi khách nguồn không số giấy tờ và không điện thoại, cả hai có ngày sinh (R-03-08-10).
        if (card is null && phone is null && source.Birthday is { } birthday)
        {
            var key = CustomerCopyRules.NameKey(source.FullName);
            var day = birthday.Date;
            var nationalityId = source.NationalityId;
            var candidates = await _repository.SearchTopAsync(CustomerCopyRules.MaxDuplicates,
                x => !x.IsAnonymized && x.MergedIntoId == null && x.NationalityId == nationalityId && x.Birthday != null && x.Birthday >= day && x.Birthday < day.AddDays(1),
                q => q.OrderBy(x => x.Id), cancellationToken: ct);
            found.AddRange(candidates.Where(x => CustomerCopyRules.NameKey(x.FullName) == key).Select(x => (Row: x, Type: ECustomerDuplicateType.NameBirthdayNationality)));
        }
        return found.Count > 0 ? (ECustomerCopyOutcome.DuplicateWarning, null, found) : (ECustomerCopyOutcome.Valid, null, []);
    }

    private async Task<List<CustomerDuplicateDTO>> DuplicateDtosAsync(Customer source, List<(Customer Row, ECustomerDuplicateType Type)> duplicates, CancellationToken ct)
    {
        if (duplicates.Count == 0)
            return [];
        var names = await CustomerLookups.NationalityNamesAsync(_nationalities, duplicates.Select(x => x.Row.NationalityId), ct);
        return duplicates.Select(x => new CustomerDuplicateDTO
        {
            Id = x.Row.Id,
            FullName = x.Row.FullName,
            IdentificationCard = IdentityNumberMask.Apply(x.Row.IdentificationCard),
            NationalityId = x.Row.NationalityId,
            NationalityName = names.GetValueOrDefault(x.Row.NationalityId) ?? string.Empty,
            Phone = x.Row.Phone,
            CreatedDate = x.Row.CreatedDate,
            MatchType = x.Type,
            MatchTypeName = x.Type.ToDisplayName(),
            IsBlocking = false,
        }).OrderBy(x => x.MatchType).ThenBy(x => x.Id).ToList();
    }

    /// <summary>
    /// Hàm làm gì: kiểm CẢ lệnh (R-03-08-2/4/6): đích = khách sạn của vai trò (HotelId khác ⇒ 403); chọn ≥ 1; ≤ CF-11 của đích; nguồn tồn tại, đang Sử dụng, khác đích; mọi mã khách thuộc nguồn.
    /// Trả về: (nguồn, đích, mã khách Id tăng dần) hoặc lỗi (câu, ô). Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(Hotel? Source, Hotel? Target, List<int> Ids, (string Message, string? Field)? Refused)> ResolveScopeAsync(CopyCustomersCommand command, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (command.HotelId is { } requested && requested != current)
        {
            var denied = new HotelAccessDeniedException($"Lệnh sao chép mang khách sạn đích #{requested} khác khách sạn của vai trò (R-03-08-5).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }

        var ids = (command.CustomerIds ?? []).Where(x => x > 0).Distinct().Order().ToList();
        if (ids.Count == 0)
            return (null, null, ids, (CustomerCopyRules.MsgSelectionRequired, nameof(CopyCustomersCommand.CustomerIds)));
        var target = await _hotels.GetByIdAsync(current, cancellationToken: ct);
        if (target == null)
            return (null, null, ids, (CustomerCopyRules.MsgSourceInvalid, nameof(CopyCustomersCommand.HotelId)));
        if (ids.Count > Limit(target))
            return (null, null, ids, (CustomerCopyRules.LimitMessage(Limit(target)), nameof(CopyCustomersCommand.CustomerIds)));

        // [Guard] Nguồn trùng đích / không tồn tại / Ngừng sử dụng ⇒ từ chối CẢ lệnh (R-03-08-4).
        if (command.SourceHotelId is not { } sourceId || sourceId == current
            || await _hotels.GetByIdAsync(sourceId, cancellationToken: ct) is not { Status: true } source
            || !(await CopySourceHotelIdsAsync(ct)).Contains(sourceId))   // A-129 mục 3: chỉ khách sạn người dùng có vai trò (R-03-08-4, VW-07)
            return (null, null, ids, (CustomerCopyRules.MsgSourceInvalid, nameof(CopyCustomersCommand.SourceHotelId)));
        // [Guard] Mọi mã khách phải thuộc nguồn (đọc chéo CHỈ ĐỌC, R-03-08-4).
        if ((await _repository.GetAllFromHotelAsync(source.Id, x => ids.Contains(x.Id), ct)).Count != ids.Count)
            return (null, null, ids, (CustomerCopyRules.MsgSourceInvalid, nameof(CopyCustomersCommand.CustomerIds)));
        return (source, target, ids, null);
    }

    /// <inheritdoc />
    public async Task<HashSet<int>> CopySourceHotelIdsAsync(CancellationToken ct = default)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        var userId = _currentUser.UserId;
        var departments = (await _userRoles.GetAllAsync(x => x.UserId == userId, ct)).Select(x => x.DepartmentId).Distinct().ToList();
        if (departments.Count == 0)
            return [];
        return (await _hotels.GetAllAsync(x => x.Status && departments.Contains(x.DepartmentMappingId) && x.Id != current, ct)).Select(x => x.Id).ToHashSet();
    }

    /// <summary>Hàm làm gì: ánh xạ hạng khách nguồn → hạng cùng <c>Code</c> ở đích (không phân biệt hoa thường, kể cả hạng Ngừng sử dụng; không thấy ⇒ null — R-03-08-18, A-97).</summary>
    private async Task<Dictionary<int, int?>> GuestClassMapAsync(int sourceHotelId, CancellationToken ct)
    {
        var sourceClasses = await _guestClasses.GetAllFromHotelAsync(sourceHotelId, x => true, ct);   // CHỈ ĐỌC
        var targetByCode = (await _guestClasses.GetAllAsync(x => true, ct))
            .GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.Min(c => c.Id), StringComparer.OrdinalIgnoreCase);
        return sourceClasses.ToDictionary(x => x.Id, x => targetByCode.TryGetValue(x.Code, out var id) ? id : (int?)null);
    }

    /// <summary>Hàm làm gì: dựng lại họ tên / số giấy tờ (không lưu ở ResultJson) khi phát lại kết quả cũ.</summary>
    private async Task RebuildAsync(CustomerCopyResultDTO result)
    {
        var ids = result.Rows.Select(x => x.SourceCustomerId).ToList();
        if (ids.Count == 0 || result.SourceHotelId <= 0)
            return;
        var sources = await _repository.GetAllFromHotelAsync(result.SourceHotelId, x => ids.Contains(x.Id), CancellationToken.None);   // CHỈ ĐỌC
        foreach (var row in result.Rows)
        {
            var source = sources.FirstOrDefault(x => x.Id == row.SourceCustomerId);
            row.FullName = source?.FullName ?? string.Empty;
            row.IdentificationCard = IdentityNumberMask.Apply(source?.IdentificationCard);
        }
        Count(result);
    }

    private static int Limit(Hotel target) => Math.Max(1, target.BatchChunkSize);   // CF-11 của ĐÍCH

    private static void Count(CustomerCopyResultDTO result)
    {
        result.CopiedCount = result.Rows.Count(x => x.Result == ECustomerCopyResult.Copied);
        result.SkippedCount = result.Rows.Count(x => x.Result == ECustomerCopyResult.Skipped);
        result.ErrorCount = result.Rows.Count(x => x.Result == ECustomerCopyResult.Error);
    }

    private static CustomerCopyResultRowDTO Row(int sourceId, ECustomerCopyResult result, string? code, int? targetId)
        => new() { SourceCustomerId = sourceId, Result = result, ResultName = result.ToDisplayName(), Code = code, TargetCustomerId = targetId };
}
