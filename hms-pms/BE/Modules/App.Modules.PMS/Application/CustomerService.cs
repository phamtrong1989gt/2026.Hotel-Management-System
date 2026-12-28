using System.Data;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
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
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ hồ sơ khách (MOD-03 · F-03-03 / F-03-04) — dữ liệu CÁ NHÂN, THEO KHÁCH SẠN: mọi thao tác GHI chỉ trong khách sạn của vai trò (R-03-03-3/5) nhờ repository có phạm vi;
/// nhật ký, câu lỗi và log kỹ thuật KHÔNG chứa giá trị cá nhân (R-03-03-61). KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c>, KHÔNG cache danh mục theo khách sạn.
/// <para>Phần ghi (tệp này): CreateCustomer · Edit · Delete · CreatePartner. Phần đọc: <c>CustomerService.Read.cs</c>; đồng ý: <c>CustomerService.Consent.cs</c>; hàm dùng chung: <c>CustomerService.Helpers.cs</c>.</para>
/// </summary>
public partial class CustomerService : ICustomerService
{
    /// <summary>Cỡ trang mặc định (R-03-03-43).</summary>
    private const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (R-03-03-43).</summary>
    private const int MaxPageSize = 100;

    /// <summary>Số mục tối đa của ô chọn (khách sạn, nhân viên).</summary>
    private const int MaxOptions = 10;

    /// <summary>Số khách trùng tối đa trả cho hộp cảnh báo [AI-PROPOSED trần].</summary>
    private const int MaxDuplicates = 100;

    /// <summary>Dòng nhật ký của lần xoá (key K70); không kèm giá trị nào.</summary>
    public const string DeleteLogLine = "DeleteCustomer: xoá khách";

    /// <summary>Mã KHACH_LE bị từ chối khi tạo đối tác từ khách (R-03-03-56).</summary>
    public const string PartnerDefaultCodeMessage = "Mã KHACH_LE dành cho đối tác mặc định Khách lẻ, hãy nhập mã khác";

    /// <summary>Câu báo khi khách sạn cần xem không tồn tại hoặc đã Ngừng sử dụng.</summary>
    private const string MSG_HOTEL_INVALID = "Khách sạn không hợp lệ";

    private readonly ICustomerCardAccess _cardAccess;

    /// <summary>Cột cho phép sắp xếp (model.yaml search.sortableFields).</summary>
    private static readonly string[] _sortableFields = ["Id", "FullName", "Sex", "Phone", "Email", "Birthday", "NationalityId", "GuestClassId", "CreatedDate", "UpdatedDate"];

    /// <summary>Thứ tự tên hạng khách ở ô chọn: bảng so sánh tiếng Việt, không phân biệt hoa thường (R-01-02-18).</summary>
    private static readonly StringComparer _vietnameseOrder = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    private readonly ILogger _logger;
    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly IHotelRepository _hotelRepository;
    private readonly IGuestClassRepository _guestClasses;
    private readonly INationalityRepository _nationalities;
    private readonly IUserRepository _users;
    private readonly CustomerInputValidator _validator;
    private readonly CustomerReferenceCounter _references;
    private readonly ICustomerCommands _commands;
    private readonly ICustomerPartnerGateway _partners;
    private readonly IHotelContext _hotelContext;
    private readonly ICrossHotelAccess _crossHotel;
    private readonly ILogService _logService;
    private readonly IResponseService _response;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly IEventPublisher _events;
    private readonly CustomerRegistrar _registrar;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ khách. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository khách (có phạm vi khách sạn).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="hotelRepository">Repository khách sạn.</param>
    /// <param name="guestClasses">Danh mục hạng khách.</param>
    /// <param name="nationalities">Danh mục quốc tịch của lõi.</param>
    /// <param name="users">Người dùng của lõi.</param>
    /// <param name="validator">Bộ kiểm hồ sơ.</param>
    /// <param name="references">Bộ đếm tham chiếu DC-12.</param>
    /// <param name="commands">Lệnh CMD-09 (ô tick đồng ý khi thêm).</param>
    /// <param name="partners">Cửa gọi module Đối tác.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="crossHotel">Tập khách sạn khác người dùng được xem (A-243).</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="response">Bộ ánh xạ phản hồi phân trang.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="mapper">Bộ ánh xạ.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="userMapping">Gắn người tạo / sửa.</param>
    /// <param name="events">Cổng phát sự kiện (EV-29).</param>
    public CustomerService(
        ILogger<CustomerService> logger,
        ICustomerRepository repository,
        ICustomerChannelConsentRepository consents,
        IHotelRepository hotelRepository,
        IGuestClassRepository guestClasses,
        INationalityRepository nationalities,
        IUserRepository users,
        CustomerInputValidator validator,
        CustomerReferenceCounter references,
        ICustomerCommands commands,
        ICustomerPartnerGateway partners,
        IHotelContext hotelContext,
        ICrossHotelAccess crossHotel,
        ILogService logService,
        IResponseService response,
        ICurrentUserService currentUser,
        IMapper mapper,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        IEventPublisher events,
        ICustomerCardAccess cardAccess)
    {
        _cardAccess = cardAccess;
        _logger = logger;
        _repository = repository;
        _consents = consents;
        _hotelRepository = hotelRepository;
        _guestClasses = guestClasses;
        _nationalities = nationalities;
        _users = users;
        _validator = validator;
        _references = references;
        _commands = commands;
        _partners = partners;
        _hotelContext = hotelContext;
        _crossHotel = crossHotel;
        _logService = logService;
        _response = response;
        _currentUser = currentUser;
        _mapper = mapper;
        _transaction = transaction;
        _userMapping = userMapping;
        _events = events;
        _registrar = new CustomerRegistrar(repository, consents, logService, currentUser);
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Thêm khách mới (key K68).</summary>
    /// <param name="model">Dữ liệu thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hồ sơ đã lưu; lỗi dưới đúng ô; chặn trùng giấy tờ + quốc tịch; hoặc cảnh báo trùng mềm (<c>Field = ConfirmWarnings</c>); khách sạn của lệnh khác vai trò ⇒ 403.</returns>
    /// <remarks>
    /// [Rule] Thứ tự: khách sạn của lệnh (403) → giá trị (R-03-03-6…22) → danh mục đang Sử dụng → trong giao dịch Serializable: chặn trùng giấy tờ + quốc tịch (R-03-03-26) → cảnh báo mềm khi chưa «Vẫn tạo mới» (R-03-03-25) → ghi.
    /// [Side-effect] <c>Customer</c> + 2 dòng đồng ý mặc định + 1 dòng nhật ký trong MỘT giao dịch (R-03-03-27); SAU commit, khi tick: CMD-09 kênh Email rồi SMS, kênh lỗi không hoàn tác khách (R-03-03-28/29).
    /// </remarks>
    public async Task<APIResponse<CustomerDTO>> CreateCustomer(CreateCustomerCommand model, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Đang xem khách sạn khác (chỉ đọc) → 403, không ghi (R-03-03-5).
            var hotelId = await EnsureWriteHotelAsync(model.HotelId, ct);

            var invalid = CustomerInputValidator.ValidateValues(model)
                ?? await _validator.ValidateReferencesAsync(model, existing: null, requireActive: true, ct);
            if (invalid is { } bad)
                return Invalid(bad.Message, bad.Field);

            var outcome = await _transaction.ExecuteInTransactionAsync<(Customer? Saved, APIResponse<CustomerDTO>? Refused)>(async () =>
            {
                // [Guard] Trùng cả số giấy tờ và quốc tịch: chặn cứng, kể cả lệnh mang cờ xác nhận (R-03-03-26).
                if (await CustomerQueries.FindSameDocumentAsync(_repository, model.IdentificationCard, model.NationalityId, ct) != null)
                    return (null, Invalid(CustomerRules.DuplicateIdAndNationalityMessage, nameof(CreateCustomerCommand.ConfirmWarnings)));

                // [Guard] Trùng mềm chưa được xác nhận → không ghi (R-03-03-25).
                if (model.ConfirmWarnings != true)
                {
                    var similar = await CustomerQueries.FindDuplicatesAsync(_repository, model.IdentificationCard, CustomerRules.NormalizePhone(model.Phone), 0, MaxDuplicates, ct);
                    if (similar.Count > 0)
                        return (null, Invalid(DuplicateWarningMessage(similar.Count), nameof(CreateCustomerCommand.ConfirmWarnings)));
                }

                return (await _registrar.InsertAsync(model, ct), null);
            }, IsolationLevel.Serializable, ct);

            if (outcome.Saved is not { } saved)
                return outcome.Refused!;

            var failed = model.AllowNotification ? await GrantFormConsentsAsync(hotelId, saved.Id, ct) : [];
            var dto = await ToDtoAsync(saved, crossHotelId: null, ct);
            dto.ConsentFailedChannels = failed;
            return failed.Count == 0
                ? APIResponseWith<CustomerDTO>.StatusOk(dto)
                : APIResponseWith<CustomerDTO>.StatusOk(dto, ConsentFailedMessage(failed));
        }
        // [Guard] Hai lệnh Thêm cùng giấy tờ tranh khoá khoảng của Serializable ⇒ SQL Server chọn một nạn nhân 1205 (đã rollback) ⇒ «ghi cùng lúc», không phải lỗi hệ thống (A-140 C3, A-142).
        catch (Exception ex) when (IsDeadlockVictim(ex)) { return DeadlockResponse("thêm"); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerDTO>(ex); }
    }

    /// <summary>Sửa hồ sơ khách.</summary>
    /// <param name="model">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hồ sơ đã lưu; «Dữ liệu không tồn tại»; hồ sơ chỉ đọc; ERR-STATE (<c>Field = ExpectedUpdatedDate</c>); lỗi dưới đúng ô; chặn trùng giấy tờ + quốc tịch; cảnh báo trùng mềm (<c>Field = ConfirmWarnings</c>); hoặc «ghi cùng lúc» (bế tắc).</returns>
    /// <remarks>
    /// [Rule] Thứ tự: khách sạn của lệnh (403) → NOT_FOUND / khách sạn khác (403) → chỉ đọc (R-03-03-35) → mốc <c>ExpectedUpdatedDate</c> so bằng <see cref="CatalogEditStamp.Matches"/> (R-03-03-32) → kiểm (email và «đang Sử dụng» của danh mục chỉ khi đổi; hạng khách LUÔN phải cùng khách sạn — A-97)
    /// → trong giao dịch Serializable: CHẶN trùng giấy tờ + quốc tịch như Thêm khi cặp đó đổi, loại trừ chính hồ sơ (R-03-03-26 — đổi luật, Dev chốt 2026-12-03, A-142) → trùng mềm CHỈ khi giấy tờ / điện thoại đổi (R-03-03-31) → ghi.
    /// [Side-effect] Một dòng nhật ký mỗi trường đổi (R-03-03-58/61); đổi một trong năm trường định danh ⇒ <c>IdDocRevision</c> + 1 và EV-29 trong CÙNG giao dịch (R-03-03-33/34); mốc mới <see cref="CatalogEditStamp.Next(DateTime?, DateTime)"/>; không trường nào đổi ⇒ không ghi.
    /// </remarks>
    public async Task<APIResponse<CustomerDTO>> Edit(EditCustomerCommand model, CancellationToken ct = default)
    {
        try
        {
            await EnsureWriteHotelAsync(model.HotelId, ct);

            var existing = await _repository.GetByIdAsync(model.Id, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
            if (existing == null)
                return Invalid(ResponseMessages.NotFound, null);
            // [Guard] Hồ sơ đã ẩn danh hoá / đã gộp chỉ đọc.
            if (CustomerRules.IsReadOnly(existing))
                return Invalid(CustomerRules.ReadOnlyMessage, null);
            // [Guard] Thiếu mốc (gọi thẳng API bỏ trường) → từ chối, không mặc định (chốt thứ hai sau [Required] của lệnh).
            if (model.ExpectedUpdatedDate is not { } expected)
                return Invalid(CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field);
            // [Guard] Người khác đã sửa từ lúc mở hộp → ERR-STATE, không ghi (so Ticks của UpdatedDate ?? CreatedDate — CatalogEditStamp).
            if (!CatalogEditStamp.Matches(existing.UpdatedDate, existing.CreatedDate, expected))
                return Invalid(CustomerRules.StateChangedMessage, CatalogEditStamp.Field);

            var invalid = CustomerInputValidator.ValidateValues(model, existing.Email ?? string.Empty)
                ?? await _validator.ValidateReferencesAsync(model, existing, requireActive: true, ct);
            if (invalid is { } bad)
                return Invalid(bad.Message, bad.Field);

            // Chụp thay đổi TRƯỚC khi gán lệnh đè lên entity.
            var changeLines = await BuildEditLinesAsync(existing, model, ct);
            // [Guard] Không trường nào đổi → không ghi CSDL / nhật ký / sự kiện.
            if (changeLines.Count == 0)
                return APIResponseWith<CustomerDTO>.StatusOk(await ToDtoAsync(existing, crossHotelId: null, ct));
            var identityFields = CustomerChangeLog.IdentityFields(existing, model);
            var checkBlocking = SameDocumentKeyChanged(existing, model.IdentificationCard, model.NationalityId);
            var checkSimilar = model.ConfirmWarnings != true && DuplicateKeysChanged(existing, model.IdentificationCard, model.Phone);

            var refused = await _transaction.ExecuteInTransactionAsync<APIResponse<CustomerDTO>?>(async () =>
            {
                // [Guard] Trùng cả số giấy tờ và quốc tịch với hồ sơ KHÁC: chặn cứng như Thêm, kể cả lệnh mang cờ xác nhận (R-03-03-26; đổi luật — A-142). Kiểm TRONG giao dịch Serializable để hai lệnh song song không cùng lọt.
                if (checkBlocking && await CustomerQueries.FindSameDocumentAsync(_repository, model.IdentificationCard, model.NationalityId, ct, excludeId: existing.Id) != null)
                    return Invalid(CustomerRules.DuplicateIdAndNationalityMessage, nameof(EditCustomerCommand.ConfirmWarnings));

                // [Guard] Trùng mềm chỉ kiểm khi số giấy tờ hoặc điện thoại đổi, loại trừ chính hồ sơ (R-03-03-31).
                if (checkSimilar)
                {
                    var similar = await CustomerQueries.FindDuplicatesAsync(_repository, model.IdentificationCard, CustomerRules.NormalizePhone(model.Phone), existing.Id, MaxDuplicates, ct);
                    if (similar.Count > 0)
                        return Invalid(DuplicateWarningMessage(similar.Count), nameof(EditCustomerCommand.ConfirmWarnings));
                }

                CustomerRegistrar.Apply(model, existing);
                existing.UpdatedDate = CatalogEditStamp.Next(existing.UpdatedDate, existing.CreatedDate);   // mốc luôn TĂNG dù đồng hồ lùi (khoá lạc quan)
                existing.UpdatedUser = _currentUser.UserId;
                if (identityFields.Count > 0)
                    existing.IdDocRevision++;

                _repository.Update(existing);
                foreach (var line in changeLines)
                    await _logService.AddLogAsync(existing.Id, line);
                await _repository.SaveChangesAsync(ct);

                if (identityFields.Count > 0)
                    await _events.PublishAsync(new CustomerIdentityChangedEvent(existing.Id, existing.HotelId, existing.IdDocRevision, identityFields), ct);
                return null;
            }, IsolationLevel.Serializable, ct);

            return refused ?? APIResponseWith<CustomerDTO>.StatusOk(await ToDtoAsync(existing, crossHotelId: null, ct));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Khách {CustomerId} đã đổi hoặc không còn khi lưu.", model.Id);
            return await StaleAsync(model.Id, ct, CatalogEditStamp.Field);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex)) { return DeadlockResponse("sửa"); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerDTO>(ex); }
    }

    /// <summary>Xoá THẬT một hồ sơ tạo nhầm chưa được tham chiếu (key K70).</summary>
    /// <param name="id">Id khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hồ sơ vừa xoá; «Dữ liệu không tồn tại»; hồ sơ chỉ đọc; «Không thể xoá vì đã có N bản ghi khác sử dụng»; hoặc ERR-STATE.</returns>
    /// <remarks>
    /// [Rule] Chỉ <c>KH.BinhThuong</c> (R-03-03-39). Đếm trước (IN_USE); trong giao dịch Serializable: XOÁ TRƯỚC để giữ khoá độc quyền hàng khách rồi ĐẾM LẠI — có tham chiếu mới ⇒ huỷ giao dịch, ERR-STATE (R-03-03-38); bế tắc 1205 ⇒ «ghi cùng lúc» (A-142).
    /// [Side-effect] Xoá <c>Customer</c> + mọi dòng đồng ý + một dòng nhật ký không chứa dữ liệu cá nhân (R-03-03-37/61).
    /// </remarks>
    public async Task<APIResponse<CustomerDTO>> Delete(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
            if (entity == null)
                return Invalid(ResponseMessages.NotFound, null);
            if (CustomerRules.IsReadOnly(entity))
                return Invalid(CustomerRules.ReadOnlyMessage, null);

            var referenced = (await _references.CountAsync(id, ct)).Sum(x => x.Count);
            if (referenced > 0)
                return Invalid(CustomerRules.InUseMessage(referenced), null);

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                foreach (var consent in await _consents.GetAllAsync(x => x.CustomerId == id, ct))
                    _consents.Delete(consent);
                _repository.Delete(entity);
                await _logService.AddLogAsync(entity.Id, DeleteLogLine);
                await _repository.SaveChangesAsync(ct);

                // [Guard] Đếm lại SAU khi đã giữ khoá hàng: tham chiếu mới (vd MOD-06 vừa gán khách) → rollback.
                if ((await _references.CountAsync(id, ct)).Count > 0)
                    throw new CustomerWriteAbortedException();
            }, IsolationLevel.Serializable, ct);

            return APIResponseWith<CustomerDTO>.StatusOk(_mapper.Map<CustomerDTO>(entity));
        }
        catch (CustomerWriteAbortedException)
        {
            return Invalid(CustomerRules.StateChangedMessage, null);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Khách {CustomerId} đã đổi hoặc không còn khi xoá.", id);
            return await StaleAsync(id, ct);
        }
        catch (Exception ex) when (IsDeadlockVictim(ex)) { return DeadlockResponse("xoá"); }
        catch (Exception ex) { return _logger.LogErrorAndReturn<CustomerDTO>(ex); }
    }

    /// <summary>Tạo đối tác từ hồ sơ khách (khách bỏ đi còn nợ).</summary>
    /// <param name="model">Bảy ô của hộp thoại + khách nguồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đối tác đã tạo, hoặc lỗi dưới đúng ô / cảnh báo trùng đối tác của module Partner.</returns>
    /// <remarks>
    /// [Rule] Kiểm khách: khách sạn của vai trò, chưa ẩn danh / gộp (R-03-03-55, kể cả gọi thẳng API) → mã KHACH_LE bị từ chối (R-03-03-56) → lưu bằng đúng đường Thêm đối tác, <c>Status</c> Sử dụng.
    /// [Side-effect] Một <c>Partner</c> + nhật ký của module Partner (đối tượng Partner, chỉ «Tên trường: đã đổi») + MỘT dòng <c>CreateCustomer</c> ở khách, cùng giao dịch (R-03-03-58); KHÔNG đụng hồ sơ khách (R-03-03-57).
    /// </remarks>
    public async Task<APIResponse<PartnerDTO>> CreatePartner(CreatePartnerFromCustomerCommand model, CancellationToken ct = default)
    {
        try
        {
            var hotelId = await EnsureWriteHotelAsync(model.HotelId, ct);

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // Đọc khách TRONG giao dịch ghi để không tạo đối tác từ hồ sơ vừa bị ẩn danh hoá / gộp.
                var customer = await _repository.GetByIdAsync(model.CustomerId, asNoTracking: false, cancellationToken: ct);   // khách sạn khác ⇒ 403
                if (customer == null)
                    return APIResponseWith<PartnerDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(CreatePartnerFromCustomerCommand.CustomerId));
                if (CustomerRules.IsReadOnly(customer))
                    return APIResponseWith<PartnerDTO>.WithMessage(false, CustomerRules.ReadOnlyMessage, nameof(CreatePartnerFromCustomerCommand.CustomerId));
                if (PartnerRules.IsDefaultCode(model.Code))
                    return APIResponseWith<PartnerDTO>.WithMessage(false, PartnerDefaultCodeMessage, nameof(CreatePartnerFromCustomerCommand.Code));

                var result = await _partners.CreateAsync(new CreatePartnerCommand
                {
                    HotelId = hotelId,
                    PartnerGroupId = model.PartnerGroupId,
                    Code = model.Code,
                    Name = model.Name,
                    TaxCode = model.TaxCode,
                    Phone = model.Phone,
                    Email = model.Email,
                    Address = model.Address,
                    Status = true,
                    ConfirmWarnings = model.ConfirmWarnings,
                }, ct);
                // [Guard] Module Partner từ chối ⇒ huỷ giao dịch (không để lại bản ghi / nhật ký dở).
                if (!result.Status || result.Data == null)
                    throw new CustomerWriteAbortedException(result);

                await _logService.AddLogAsync(customer.Id, $"CreateCustomer: tạo đối tác từ khách (đối tác #{result.Data.Id})");
                return result;
            }, cancellationToken: ct);
        }
        catch (CustomerWriteAbortedException ex) when (ex.Response is APIResponse<PartnerDTO> refused)
        {
            return refused;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<PartnerDTO>(ex); }
    }
}
