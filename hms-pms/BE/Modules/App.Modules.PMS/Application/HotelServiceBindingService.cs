using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của GÁN DỊCH VỤ CẤU HÌNH (MOD-02 · F-02-12) — MỖI khách sạn gán tối đa MỘT dịch vụ cho từng mã trong bảy mã cố định (DEPOSIT thêm cuối 2026-12-03, luật dịch vụ riêng R-02-12-20); MỖI dịch vụ gán tối đa một mã (R-02-12-3). Mọi thao tác trong khách sạn của vai trò nhờ repository có phạm vi (H1);
/// <c>hotelId</c> client gửi chỉ là LỰA CHỌN — máy chủ kiểm thuộc tập được phép (hiện = khách sạn của vai trò, Q-75 mở), khác ⇒ <see cref="HotelAccessDeniedException"/> ghi vào <see cref="IHotelContext.Violation"/> ⇒ 403 (A-88, A-84).
/// Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c>, KHÔNG <c>UpdateWhereAsync</c> / <c>ExecuteUpdate</c> (A-85). Khoá tổ hợp (HotelId, BindingCode) — không có Id nên nhật ký ghi Id đối tượng 0 và nêu mã gán trong chữ (R69).
/// </summary>
public class HotelServiceBindingService : IHotelServiceBindingService
{
    /// <summary>Số mục tối đa của ô chọn dịch vụ.</summary>
    private const int MaxLookupItems = 500;   // hộp Gán / Đổi lọc theo tên + loại NGAY TRÊN danh sách trả về ⇒ phải đủ cả danh mục

    private const string MSG_SERVICE_REQUIRED = "Dịch vụ không được để trống";
    private const string MSG_CODE_INVALID = "Mã cấu hình không hợp lệ";
    private const string MSG_NOT_ELIGIBLE = "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng";
    private const string MSG_NOT_ELIGIBLE_DEPOSIT = "Dịch vụ phải thuộc khách sạn này, đang sử dụng và thuộc loại dịch vụ Payment có loại thanh toán Đặt cọc";
    private const string MSG_ISNET_REQUIRED = "Dịch vụ gán cho CANCEL_FEE hoặc COMPENSATION phải bật IsNET để số tiền nhập bằng tổng tiền";
    private const string MSG_DUPLICATE = "Dịch vụ đang được gán cho một cấu hình khác";
    private const string MSG_HOTEL_DENIED = "Khách sạn không thuộc phạm vi được phép của vai trò";

    private readonly ILogger _logger;
    private readonly IHotelServiceBindingRepository _repository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IServiceTypeRepository _serviceTypeRepository;
    private readonly IHotelRepository _hotelRepository;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ với các phụ thuộc chung (log kỹ thuật, repository dòng gán + dịch vụ + loại có phạm vi, khách sạn, ngữ cảnh khách sạn, nhật ký thao tác, người dùng hiện tại, giao dịch).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật của dịch vụ.</param>
    /// <param name="repository">Repository dòng gán (có phạm vi khách sạn, khoá tổ hợp).</param>
    /// <param name="serviceRepository">Repository dịch vụ — kiểm điều kiện gán (cùng khách sạn).</param>
    /// <param name="serviceTypeRepository">Repository loại dịch vụ — kiểm Revenue + RequireRoom.</param>
    /// <param name="hotelRepository">Repository khách sạn — tên cho danh sách khách sạn được phép.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký thao tác (adm.Log).</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch của database Operational.</param>
    public HotelServiceBindingService(
        ILogger<HotelServiceBindingService> logger,
        IHotelServiceBindingRepository repository,
        IServiceRepository serviceRepository,
        IServiceTypeRepository serviceTypeRepository,
        IHotelRepository hotelRepository,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _serviceRepository = serviceRepository;
        _serviceTypeRepository = serviceTypeRepository;
        _hotelRepository = hotelRepository;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
    }

    // ──────────────────────────────────────────
    // ── READ
    // ──────────────────────────────────────────

    /// <summary>Bảng SÁU dòng cố định của khách sạn đã chọn.</summary>
    /// <param name="command">Khách sạn đã chọn (tuỳ chọn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sáu dòng theo thứ tự danh mục; dòng chưa gán có <c>ServiceId</c> null.</returns>
    /// <remarks>[Rule] <c>hotelId</c> ngoài tập được phép ⇒ 403 (A-88). Chỉ dòng gán của khách sạn của vai trò (repository có phạm vi). [Side-effect] Hai truy vấn đọc (dòng gán + dịch vụ theo lô); không ghi.</remarks>
    public async Task<APIResponse<List<HotelServiceBindingDTO>>> GetBindings(HotelServiceBindingBoardCommand command, CancellationToken ct = default)
    {
        try
        {
            await ResolveHotelAsync(command.HotelId, ct);
            return APIResponseWith<List<HotelServiceBindingDTO>>.StatusOk(await BuildBoardAsync(ct));
        }
        catch (HotelAccessDeniedException)
        {
            // hotelId ngoài tập được phép: vi phạm đã ghi ⇒ 403 do HotelScopeViolationFilter; KHÔNG ghi Error.
            return APIResponseWith<List<HotelServiceBindingDTO>>.WithMessage(false, MSG_HOTEL_DENIED);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelServiceBindingDTO>>(ex); }
    }

    /// <summary>Danh sách khách sạn được phép (A-88).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hiện CHỈ khách sạn của vai trò (Q-75 mở); <c>IsCurrent</c> = true.</returns>
    /// <remarks>[Rule] Tập được phép do MÁY CHỦ quyết định từ vai trò, không từ client. Khách sạn không còn bản ghi ⇒ danh sách rỗng. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<HotelServiceBindingHotelOptionDTO>>> SearchHotels(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotelRepository.GetByIdAsync(hotelId, cancellationToken: ct);
            List<HotelServiceBindingHotelOptionDTO> options = hotel == null
                ? []
                : [new HotelServiceBindingHotelOptionDTO { Id = hotel.Id, Code = hotel.Code, Name = hotel.Name, DisplayName = $"{hotel.Code} - {hotel.Name}", IsCurrent = true }];
            return APIResponseWith<List<HotelServiceBindingHotelOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelServiceBindingHotelOptionDTO>>(ex); }
    }

    /// <summary>Ô chọn dịch vụ ở hộp Gán / Đổi (R-02-12-10).</summary>
    /// <param name="command">Mã cấu hình + khách sạn + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 500 dịch vụ theo Mã tăng dần.</returns>
    /// <remarks>
    /// [Rule] Dịch vụ thoả R-02-12-4 (cùng khách sạn, loại Revenue + RequireRoom, Status true), <c>IsDiscountTrans</c> false, <c>BillType</c> 0, chưa gán cho mã KHÁC (dịch vụ đang gán cho chính mã này vẫn hiện); <c>CANCEL_FEE</c> / <c>COMPENSATION</c> chỉ hiện thêm dịch vụ IsNET true. <c>DEPOSIT</c> thay R-02-12-4 bằng R-02-12-20 (loại Payment + PaymentKind Deposit, loại đang Sử dụng).
    /// Máy chủ vẫn kiểm lại mọi điều kiện ở <see cref="SaveBinding"/> (R-02-12-9). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<HotelServiceBindingServiceOptionDTO>>> SearchEligibleServices(HotelServiceBindingServiceLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            if (!HotelServiceBindingCodes.IsValid(command.BindingCode))
                return APIResponseWith<List<HotelServiceBindingServiceOptionDTO>>.WithMessage(false, MSG_CODE_INVALID, nameof(HotelServiceBindingServiceLookupCommand.BindingCode));
            await ResolveHotelAsync(command.HotelId, ct);

            var code = command.BindingCode;
            var needNet = HotelServiceBindingCodes.RequiresNet(code);
            var key = (command.Key ?? string.Empty).Trim().ToLower();

            // R-02-12-20: DEPOSIT có luật RIÊNG (loại Payment + PaymentKind Deposit, loại đang Sử dụng); sáu mã cũ giữ R-02-12-4 (Revenue + RequireRoom).
            var eligibleTypes = HotelServiceBindingCodes.IsPaymentCode(code)
                ? await _serviceTypeRepository.GetAllAsync(t => t.Nature == EServiceTypeNature.Payment && t.PaymentKind == EServiceTypePaymentKind.Deposit && t.Status, ct)
                : await _serviceTypeRepository.GetAllAsync(t => t.Nature == EServiceTypeNature.Revenue && t.RequireRoom, ct);
            var typeNames = eligibleTypes.ToDictionary(t => t.Id, t => t.Name);
            var typeIds = typeNames.Keys.ToList();
            var boundElsewhere = (await _repository.GetAllAsync(b => b.BindingCode != code, ct)).Select(b => b.ServiceId).ToList();

            List<Service> services = typeIds.Count == 0
                ? []
                : await _serviceRepository.SearchTopAsync(
                    MaxLookupItems,
                    x => typeIds.Contains(x.ServiceTypeId) && x.Status && !x.IsDiscountTrans && x.BillType == EBillType.Default
                         && (!needNet || x.IsNET) && !boundElsewhere.Contains(x.Id)
                         && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                    q => q.OrderBy(x => x.Code),
                    cancellationToken: ct);

            var options = services
                .Select(x => new HotelServiceBindingServiceOptionDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    DisplayName = $"{x.Code} - {x.Name}",
                    ServiceTypeName = typeNames.GetValueOrDefault(x.ServiceTypeId) ?? string.Empty,
                    Price = x.Price,
                    TaxRate = x.TaxRate,
                    ServiceCharge = x.ServiceCharge,
                    IsNET = x.IsNET,
                })
                .ToList();
            return APIResponseWith<List<HotelServiceBindingServiceOptionDTO>>.StatusOk(options);
        }
        catch (HotelAccessDeniedException)
        {
            // hotelId ngoài tập được phép: vi phạm đã ghi ⇒ 403 do HotelScopeViolationFilter; KHÔNG ghi Error.
            return APIResponseWith<List<HotelServiceBindingServiceOptionDTO>>.WithMessage(false, MSG_HOTEL_DENIED);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HotelServiceBindingServiceOptionDTO>>(ex); }
    }

    // ──────────────────────────────────────────
    // ── WRITE
    // ──────────────────────────────────────────

    /// <summary>Gán hoặc Đổi dịch vụ cho một mã cấu hình.</summary>
    /// <param name="command">Khách sạn (lựa chọn) + mã + dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng sau khi lưu; hoặc lỗi dưới ô Dịch vụ.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm [AI-PROPOSED]: <c>hotelId</c> thuộc tập được phép (403) → mã thuộc bảy mã (BINDING_CODE_INVALID, R-02-12-2) → Dịch vụ bắt buộc (REQUIRED) → dịch vụ cùng khách sạn (<c>RequireSameHotelAsync</c> ⇒ khách sạn khác 403; không tồn tại ⇒ SERVICE_NOT_ELIGIBLE) →
    /// loại Revenue + RequireRoom + Status true (SERVICE_NOT_ELIGIBLE — R-02-12-4) → BillType 0 (SERVICE_BILL_ITEMS — R-02-12-5) → IsDiscountTrans false (SERVICE_DISCOUNT — R-02-12-6) → IsNET với CANCEL_FEE / COMPENSATION (SERVICE_ISNET_REQUIRED — R-02-12-7) →
    /// chưa gán cho mã khác (SERVICE_ALREADY_BOUND «Dịch vụ đang được gán cho cấu hình [BindingCode]» — R-02-12-8). Chọn lại CHÍNH dịch vụ đang gán ⇒ không đổi gì, không nhật ký (F-02-12 luồng Đổi bước 2; R-02-12-8 chỉ giải phóng dịch vụ cũ khi đổi sang dịch vụ KHÁC). Điều kiện được kiểm lại TRONG giao dịch ghi SERIALIZABLE, ĐẦU TIÊN là trạng thái đang thấy: dịch vụ đang gán ≠ <c>ExpectedServiceId</c> (null = «Chưa gán») ⇒ ERR-STATE dưới khoá <c>ExpectedServiceId</c> (A-142, decisions #5); nạn nhân deadlock ⇒ <c>ConcurrentWrite</c>.
    /// [Side-effect] Thêm hoặc đổi <c>ServiceId</c> (giải phóng dịch vụ cũ trong cùng giao dịch); điền CreatedDate / CreatedUser hoặc UpdatedDate / UpdatedUser (R-02-12-17); MỘT dòng <c>adm.Log</c> (R-02-12-18), dòng nhật ký TRƯỚC lần lưu.
    /// </remarks>
    public async Task<APIResponse<HotelServiceBindingDTO>> SaveBinding(SaveHotelServiceBindingCommand command, CancellationToken ct = default)
    {
        try
        {
            await ResolveHotelAsync(command.HotelId, ct);
            var code = command.BindingCode ?? string.Empty;
            // [Guard] BindingCode ngoài bảy mã bị từ chối (R-02-12-2).
            if (!HotelServiceBindingCodes.IsValid(code))
                return Fail(MSG_CODE_INVALID, nameof(SaveHotelServiceBindingCommand.BindingCode));
            // [Guard] Chưa chọn dịch vụ ⇒ REQUIRED (che đường gọi trực tiếp dịch vụ — API đã chặn bằng [Required]).
            if (command.ServiceId is not > 0)
                return Fail(MSG_SERVICE_REQUIRED, nameof(SaveHotelServiceBindingCommand.ServiceId));
            var serviceId = command.ServiceId.Value;

            try
            {
                await _serviceRepository.RequireSameHotelAsync(serviceId, ct);   // khách sạn KHÁC ⇒ HotelAccessDeniedException (403)
            }
            catch (HotelReferenceNotFoundException)
            {
                return Fail(HotelServiceBindingCodes.IsPaymentCode(code) ? MSG_NOT_ELIGIBLE_DEPOSIT : MSG_NOT_ELIGIBLE, nameof(SaveHotelServiceBindingCommand.ServiceId));
            }

            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<HotelServiceBindingDTO>?>(async () =>
            {
                // [Guard] Trạng thái ĐANG THẤY (A-142, decisions #5): dịch vụ đang gán của dòng (null = «Chưa gán») phải khớp ExpectedServiceId — người khác vừa Gán / Đổi / Bỏ gán ⇒ ERR-STATE, KHÔNG ghi; giao diện nạp lại bảng.
                // Đọc TRONG giao dịch SERIALIZABLE: khoá dòng / khoảng (HotelId, BindingCode) tới khi commit ⇒ hai lượt cùng mốc không cùng qua được (lượt sau chờ rồi thấy lệch, hoặc bị chọn làm nạn nhân deadlock ⇒ ConcurrentWrite).
                var shown = await _repository.FirstOrDefaultAsync(b => b.BindingCode == code, cancellationToken: ct);
                if (shown?.ServiceId != command.ExpectedServiceId)
                    return Fail(CatalogEditStamp.StateChangedMessage, nameof(SaveHotelServiceBindingCommand.ExpectedServiceId));

                // ĐỌC LẠI dịch vụ + loại + các dòng gán TRONG giao dịch ghi (R-02-12-9: máy chủ kiểm lại mọi điều kiện lúc lưu).
                var service = await _serviceRepository.GetByIdAsync(serviceId, cancellationToken: ct);
                if (service == null)
                    return Fail(HotelServiceBindingCodes.IsPaymentCode(code) ? MSG_NOT_ELIGIBLE_DEPOSIT : MSG_NOT_ELIGIBLE, nameof(SaveHotelServiceBindingCommand.ServiceId));
                var type = await _serviceTypeRepository.GetByIdAsync(service.ServiceTypeId, cancellationToken: ct);
                // [Guard] R-02-12-20: DEPOSIT — loại Payment + PaymentKind Deposit + loại đang Sử dụng, dịch vụ Status true (luật RIÊNG theo mã, KHÔNG nới luật sáu mã cũ).
                if (HotelServiceBindingCodes.IsPaymentCode(code))
                {
                    if (!IsDepositEligible(type, service))
                        return Fail(MSG_NOT_ELIGIBLE_DEPOSIT, nameof(SaveHotelServiceBindingCommand.ServiceId));
                }
                // [Guard] R-02-12-4: loại Revenue + RequireRoom, dịch vụ Status true.
                else if (type == null || type.Nature != EServiceTypeNature.Revenue || !type.RequireRoom || !service.Status)
                    return Fail(MSG_NOT_ELIGIBLE, nameof(SaveHotelServiceBindingCommand.ServiceId));
                // [Guard] R-02-12-5: BillType 1 không gán được.
                if (service.BillType != EBillType.Default)
                    return Fail($"Dịch vụ gắn sản phẩm không gán được cho cấu hình {code}", nameof(SaveHotelServiceBindingCommand.ServiceId));
                // [Guard] R-02-12-6: dịch vụ giảm giá toàn đơn không gán được.
                if (service.IsDiscountTrans)
                    return Fail($"Dịch vụ giảm giá toàn đơn không gán được cho cấu hình {code}", nameof(SaveHotelServiceBindingCommand.ServiceId));
                // [Guard] R-02-12-7: CANCEL_FEE / COMPENSATION cần IsNET.
                if (HotelServiceBindingCodes.RequiresNet(code) && !service.IsNET)
                    return Fail(MSG_ISNET_REQUIRED, nameof(SaveHotelServiceBindingCommand.ServiceId));

                var bindings = await _repository.GetAllAsync(ct);   // tối đa bảy dòng của khách sạn
                // [Guard] R-02-12-8: dịch vụ đã gán cho mã KHÁC bị từ chối, nêu mã đang giữ.
                var holder = bindings.FirstOrDefault(b => b.ServiceId == serviceId && b.BindingCode != code);
                if (holder != null)
                    return Fail($"Dịch vụ đang được gán cho cấu hình {holder.BindingCode}", nameof(SaveHotelServiceBindingCommand.ServiceId));

                var existing = await _repository.FirstOrDefaultAsync(b => b.BindingCode == code, asNoTracking: false, cancellationToken: ct);
                if (existing == null)
                {
                    var data = new HotelServiceBinding { BindingCode = code, ServiceId = serviceId, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
                    await _repository.AddAsync(data, ct);
                    await _logService.AddLogAsync(0, $"Gán dịch vụ {code}: {ChangeLogText.Empty} → {ChangeLogText.Quote(service.Code)}");
                }
                else if (existing.ServiceId == serviceId)
                {
                    return null;   // chọn lại chính dịch vụ đang gán ⇒ không đổi gì, không nhật ký
                }
                else
                {
                    var old = await _serviceRepository.GetByIdAsync(existing.ServiceId, cancellationToken: ct);
                    existing.ServiceId = serviceId;
                    existing.UpdatedDate = AppClock.Now;
                    existing.UpdatedUser = _currentUser.UserId;
                    _repository.Update(existing);
                    await _logService.AddLogAsync(0, $"Đổi dịch vụ {code}: {ChangeLogText.Quote(old?.Code)} → {ChangeLogText.Quote(service.Code)}");
                }
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);
            if (blocked != null)
                return blocked;

            var board = await BuildBoardAsync(ct);
            return APIResponseWith<HotelServiceBindingDTO>.StatusOk(board.First(x => x.BindingCode == code));
        }
        catch (HotelAccessDeniedException)
        {
            // Vi phạm đã ghi vào ngữ cảnh (ResolveHotelAsync / RequireSameHotelAsync) ⇒ HotelScopeViolationFilter thay bằng 403 + sự kiện bảo mật; KHÔNG ghi Error (không phải lỗi hệ thống).
            return Fail(MSG_HOTEL_DENIED);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (hai lượt SERIALIZABLE cùng dòng gán): SQL Server ĐÃ rollback, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (A-142).
            _logger.LogInformation("Deadlock khi gán dịch vụ {BindingCode} — giao dịch đã huỷ, báo người dùng thử lại.", command.BindingCode);
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Dòng gán bị bỏ gán giữa lúc nạp và lúc lưu (nhánh Đổi) ⇒ UPDATE chạm 0 dòng ⇒ EF ném lỗi đồng thời — nghĩa là «không còn» (như DeleteBinding).
            _logger.LogInformation("Dòng gán {BindingCode} không còn khi đổi gán (đã bị bỏ gán bởi người khác) — trả 'Dữ liệu không tồn tại'.", command.BindingCode);
            return Fail(ResponseMessages.NotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Fail(MSG_DUPLICATE, nameof(SaveHotelServiceBindingCommand.ServiceId));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelServiceBindingDTO>(ex); }
    }

    /// <summary>Bỏ gán một mã cấu hình.</summary>
    /// <param name="bindingCode">Mã cấu hình.</param>
    /// <param name="command">Khách sạn (lựa chọn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa bỏ gán (đã trở về «Chưa gán»); "Dữ liệu không tồn tại" khi mã chưa gán / không còn.</returns>
    /// <remarks>[Rule] Bỏ gán luôn qua hộp xác nhận nêu hậu quả của mã (giao diện — R-02-12-16); máy chủ xoá DÒNG gán, KHÔNG đụng dịch vụ; dịch vụ đang gán ≠ <c>ExpectedServiceId</c> ⇒ ERR-STATE (A-142, decisions #5); giao dịch SERIALIZABLE, nạn nhân deadlock ⇒ <c>ConcurrentWrite</c>. Giao dịch đã ghi giữ nguyên dịch vụ cũ (R-02-12-15). [Side-effect] Xoá dòng + MỘT dòng <c>adm.Log</c> cùng giao dịch (dòng nhật ký TRƯỚC lần lưu).</remarks>
    public async Task<APIResponse<HotelServiceBindingDTO>> DeleteBinding(string bindingCode, DeleteHotelServiceBindingCommand command, CancellationToken ct = default)
    {
        try
        {
            await ResolveHotelAsync(command.HotelId, ct);
            if (!HotelServiceBindingCodes.IsValid(bindingCode))
                return Fail(MSG_CODE_INVALID, nameof(SaveHotelServiceBindingCommand.BindingCode));

            var blocked = await _transaction.ExecuteInTransactionAsync<APIResponse<HotelServiceBindingDTO>?>(async () =>
            {
                var existing = await _repository.FirstOrDefaultAsync(b => b.BindingCode == bindingCode, asNoTracking: false, cancellationToken: ct);
                // [Guard] Dòng không còn (đã bỏ gán bởi người khác) → "Dữ liệu không tồn tại".
                if (existing == null)
                    return Fail(ResponseMessages.NotFound);
                // [Guard] Dịch vụ đang gán phải là dịch vụ người dùng ĐANG THẤY (A-142, decisions #5): người khác vừa Đổi ⇒ ERR-STATE, KHÔNG xoá dòng mới của họ. Thiếu ExpectedServiceId (gọi thẳng dịch vụ) cũng là lệch.
                if (existing.ServiceId != command.ExpectedServiceId)
                    return Fail(CatalogEditStamp.StateChangedMessage, nameof(DeleteHotelServiceBindingCommand.ExpectedServiceId));
                var service = await _serviceRepository.GetByIdAsync(existing.ServiceId, cancellationToken: ct);
                _repository.Delete(existing);
                await _logService.AddLogAsync(0, $"Bỏ gán dịch vụ {bindingCode}: {ChangeLogText.Quote(service?.Code)} → {ChangeLogText.Empty}");
                await _repository.SaveChangesAsync(ct);
                return null;
            }, System.Data.IsolationLevel.Serializable, ct);   // SERIALIZABLE: bản đọc dòng gán giữ khoá tới khi commit (Đổi chen giữa phải chờ / deadlock ⇒ ConcurrentWrite)
            if (blocked != null)
                return blocked;

            var board = await BuildBoardAsync(ct);
            return APIResponseWith<HotelServiceBindingDTO>.StatusOk(board.First(x => x.BindingCode == bindingCode));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Dòng gán {BindingCode} không còn khi bỏ gán (đã bị bỏ gán bởi người khác) — trả 'Dữ liệu không tồn tại'.", bindingCode);
            return Fail(ResponseMessages.NotFound);
        }
        catch (HotelAccessDeniedException)
        {
            // Vi phạm đã ghi vào ngữ cảnh ⇒ 403 do HotelScopeViolationFilter; KHÔNG ghi Error.
            return Fail(MSG_HOTEL_DENIED);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogInformation("Deadlock khi bỏ gán {BindingCode} — giao dịch đã huỷ, báo người dùng thử lại.", bindingCode);
            return Fail(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HotelServiceBindingDTO>(ex); }
    }

    // ──────────────────────────────────────────
    // ── HELPERS
    // ──────────────────────────────────────────

    private static APIResponse<HotelServiceBindingDTO> Fail(string message, string? field = null)
        => APIResponseWith<HotelServiceBindingDTO>.WithMessage(false, message, field);

    /// <summary>
    /// Hàm làm gì: kiểm <c>hotelId</c> client gửi (LỰA CHỌN — A-88) thuộc tập khách sạn được phép. Hiện tập = {khách sạn của vai trò} (H1 / A-83; việc nới là quyết định riêng — Q-75).
    /// Tham số: <paramref name="requested"/> — khách sạn client chọn (null = khách sạn của vai trò). Trả về: Id khách sạn sẽ dùng. Tác dụng phụ: khác tập được phép ⇒ ghi <see cref="IHotelContext.Violation"/> rồi ném <see cref="HotelAccessDeniedException"/> (⇒ 403).
    /// </summary>
    private async Task<int> ResolveHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Khách sạn #{hotelId} không thuộc tập khách sạn được phép của vai trò (hotelId chỉ là lựa chọn — A-88).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
        return current;
    }

    /// <summary>Hàm làm gì: dựng bảng bảy dòng — dòng gán của khách sạn + dịch vụ theo lô (MỘT truy vấn). Tác dụng phụ: hai truy vấn đọc.</summary>
    private async Task<List<HotelServiceBindingDTO>> BuildBoardAsync(CancellationToken ct)
    {
        var bindings = (await _repository.GetAllAsync(ct)).ToDictionary(b => b.BindingCode);
        var serviceIds = bindings.Values.Select(b => b.ServiceId).Distinct().ToList();
        Dictionary<int, Service> services = serviceIds.Count == 0 ? [] : (await _serviceRepository.GetByIdsAsync(serviceIds, ct)).ToDictionary(s => s.Id);

        var rows = new List<HotelServiceBindingDTO>(HotelServiceBindingCodes.All.Count);
        foreach (var code in HotelServiceBindingCodes.All)
        {
            var row = new HotelServiceBindingDTO { BindingCode = code };
            if (bindings.TryGetValue(code, out var binding))
            {
                row.ServiceId = binding.ServiceId;
                row.IsAssigned = true;
                row.CreatedDate = binding.CreatedDate;
                row.UpdatedDate = binding.UpdatedDate;
                if (services.TryGetValue(binding.ServiceId, out var service))
                {
                    row.ServiceCode = service.Code;
                    row.ServiceName = service.Name;
                    row.Price = service.Price;
                    row.TaxRate = service.TaxRate;
                    row.ServiceCharge = service.ServiceCharge;
                    row.IsNET = service.IsNET;
                }
            }
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>
    /// Hàm làm gì: dịch vụ có hợp lệ cho mã <c>DEPOSIT</c> không (R-02-12-20): loại dịch vụ <c>Nature</c> Payment, <c>PaymentKind</c> Deposit, loại đang Sử dụng; dịch vụ đang Sử dụng.
    /// Tham số: <paramref name="type"/> loại của dịch vụ (null ⇒ không hợp lệ); <paramref name="service"/> dịch vụ. Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại dịch vụ.</param>
    /// <param name="service">Dịch vụ.</param>
    /// <returns>true nếu gán được cho DEPOSIT.</returns>
    internal static bool IsDepositEligible(ServiceType? type, Service service)
        => type is { Nature: EServiceTypeNature.Payment, PaymentKind: EServiceTypePaymentKind.Deposit, Status: true } && service.Status;
}
